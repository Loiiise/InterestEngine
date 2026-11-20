namespace InterestEngine.Core;

/// <summary>
/// Base class for engines that follow a single scenario. It runs the periods, picks each period's rates with an
/// <see cref="IRateSelector"/>, and works out the real values from the inflation.
/// </summary>
/// <typeparam name="TResult">The result of one period.</typeparam>
/// <remarks>
/// Specialised engines (a loan, a mortgage, a pension) derive from this class. They schedule their own deposits and
/// payments with <see cref="GetScheduledAdjustment"/> and shape their results with <see cref="CreateResult"/>.
/// Wrapped in a <see cref="ScenarioInterestEngine{TResult}"/>, such an engine runs once per scenario.
/// </remarks>
public abstract class InterestEngineBase<TResult> : IInterestEngine<TResult>
    where TResult : PeriodResult
{
    private readonly InterestEngineOptions _options;
    private readonly IRateSelector _rateSelector;

    /// <summary>Creates the engine.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each period's value from a rate. Leave <see langword="null"/> to accept fixed rates only.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The period in <paramref name="options"/> is not a defined value.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A rate in <paramref name="options"/> is a range and no <paramref name="rateSelector"/> is given.
    /// </exception>
    protected InterestEngineBase(InterestEngineOptions options, IRateSelector? rateSelector = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!Enum.IsDefined(options.Period))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.Period,
                "The period is not a defined value.");
        }

        if (rateSelector is null && (options.InterestRate.IsRange || options.InflationRate is { IsRange: true }))
        {
            throw new ArgumentException(FixedRateSelector.RangeMessage, nameof(options));
        }

        _options = options;
        _rateSelector = rateSelector ?? FixedRateSelector.Instance;
    }

    /// <inheritdoc />
    public Period Period => _options.Period;

    /// <inheritdoc />
    public TResult CalculateFinal(decimal startingAmount, int periods) => CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    public TResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    public IReadOnlyList<TResult> CalculatePeriods(decimal startingAmount, int periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    public IReadOnlyList<TResult> CalculatePeriods(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    public IInterestSimulation<TResult> StartSimulation(decimal startingAmount) => new Simulation(this, startingAmount);

    /// <summary>
    /// Schedules deposits or payments for a period, on top of the ones passed in. Called once per period, after the
    /// period's rates are picked and before anything is calculated. The default schedules nothing.
    /// </summary>
    /// <param name="context">What is known about the period.</param>
    protected virtual PeriodAdjustment GetScheduledAdjustment(PeriodContext context) => PeriodAdjustment.None;

    /// <summary>Turns the calculated figures of a period into this engine's result.</summary>
    /// <param name="result">The figures of the period.</param>
    /// <param name="context">
    /// What was known before the period was calculated: the context <see cref="GetScheduledAdjustment"/> was given.
    /// </param>
    /// <param name="scheduled">What <see cref="GetScheduledAdjustment"/> scheduled for the period.</param>
    protected abstract TResult CreateResult(PeriodResult result, PeriodContext context, PeriodAdjustment scheduled);

    private TResult CalculatePeriod(
        IRatePath ratePath,
        decimal startingAmount,
        TResult? previous,
        decimal previousYearInflationRate,
        decimal pendingAdjustment,
        PeriodInput? input)
    {
        var periodNumber = (previous?.PeriodNumber ?? 0) + 1;
        var openingBalance = previous?.ClosingBalance ?? new Amount(startingAmount, startingAmount);
        var (interestRate, inflationRate) = ratePath.Next(
            input?.InterestRate ?? _options.InterestRate,
            input?.InflationRate ?? _options.InflationRate ?? default);

        var passedIn = new PeriodAdjustment(
            AtStart: pendingAdjustment + (input?.AdjustmentAtStart ?? 0m),
            AtEnd: input?.AdjustmentAtEnd ?? 0m);
        var context = new PeriodContext
        {
            PeriodNumber = periodNumber,
            OpeningBalance = openingBalance.Nominal,
            InterestRate = interestRate,
            InflationRate = inflationRate,
            PreviousYearInflationRate = previousYearInflationRate,
            PassedInAdjustment = passedIn,
            Previous = previous,
        };
        var scheduled = GetScheduledAdjustment(context);

        var adjustmentAtStart = passedIn.AtStart + scheduled.AtStart;
        var adjustmentAtEnd = passedIn.AtEnd + scheduled.AtEnd;
        var balanceBeforeInterest = openingBalance.Nominal + adjustmentAtStart;
        var interest = balanceBeforeInterest * interestRate;
        var closingBalance = balanceBeforeInterest + interest + adjustmentAtEnd;

        // Adjustments at the start are deflated by the price index at the start, everything else by the one at the end.
        var openingIndex = previous?.PriceIndex ?? 1m;
        var closingIndex = openingIndex * (1m + inflationRate);
        var adjustment = new Amount(
            adjustmentAtStart + adjustmentAtEnd,
            adjustmentAtStart / openingIndex + adjustmentAtEnd / closingIndex);
        var interestAmount = new Amount(interest, interest / closingIndex);

        return CreateResult(new PeriodResult
        {
            PeriodNumber = periodNumber,
            InterestRate = interestRate,
            InflationRate = inflationRate,
            RealInterestRate = (1m + interestRate) / (1m + inflationRate) - 1m,
            PriceIndex = closingIndex,
            OpeningBalance = openingBalance,
            Adjustment = adjustment,
            Interest = interestAmount,
            ClosingBalance = new Amount(closingBalance, closingBalance / closingIndex),
            TotalAdjustments = Add(previous?.TotalAdjustments, adjustment),
            TotalInterest = Add(previous?.TotalInterest, interestAmount),
        }, context, scheduled);
    }

    private static Amount Add(Amount? total, Amount amount) =>
        total is { } sum ? new Amount(sum.Nominal + amount.Nominal, sum.Real + amount.Real) : amount;

    /// <summary>Holds the state of one step-by-step calculation; the engine itself stays stateless.</summary>
    private sealed class Simulation(InterestEngineBase<TResult> engine, decimal startingAmount)
        : IInterestSimulation<TResult>
    {
        private readonly IRatePath _ratePath = engine._rateSelector.StartPath(engine.Period);
        private readonly int _periodsPerYear = engine.Period.PeriodsPerYear();
        private readonly List<TResult> _results = [];
        private decimal _pendingAdjustment;

        public int PeriodsCompleted => _results.Count;

        public IReadOnlyList<TResult> Results => _results;

        public void Adjust(decimal amount) => _pendingAdjustment += amount;

        public TResult Next(PeriodInput? input = null)
        {
            // Nothing changes until the period is calculated, so a rejected input leaves the simulation as it was.
            var result = engine.CalculatePeriod(
                _ratePath,
                startingAmount,
                _results.LastOrDefault(),
                PreviousYearInflationRate(),
                _pendingAdjustment,
                input);
            _results.Add(result);
            _pendingAdjustment = 0m;
            return result;
        }

        /// <summary>
        /// The inflation over the year before the one the next period falls in: the price index at the start of that
        /// year divided by the one at the start of the year before, minus 1. 0 in the first year.
        /// </summary>
        private decimal PreviousYearInflationRate()
        {
            var yearsCompleted = _results.Count / _periodsPerYear;
            return yearsCompleted == 0
                ? 0m
                : PriceIndexAfter(yearsCompleted) / PriceIndexAfter(yearsCompleted - 1) - 1m;
        }

        /// <summary>The price index after a number of whole years: 1 at the start of the calculation.</summary>
        private decimal PriceIndexAfter(int years) => years == 0 ? 1m : _results[years * _periodsPerYear - 1].PriceIndex;
    }
}
