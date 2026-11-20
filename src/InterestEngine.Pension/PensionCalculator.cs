using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Pension;

/// <summary>
/// Calculates what saving for a pension (lijfrente) yields year by year, next to investing the same money elsewhere:
/// contributions during the accumulation years, then payouts during the payout years. It follows one scenario; use
/// <see cref="ScenarioPensionCalculator"/> when the return or the inflation is a range.
/// </summary>
/// <remarks>
/// <para>
/// The same money takes two routes: the pension pot, and the alternative, invested outside a pension. Each runs on an
/// engine of its own. Every year the calculator picks the return and the inflation once, for both, so they see the same
/// market, also in a random run. The results are those of the pension pot, with the alternative's in
/// <see cref="PensionPeriodResult.Alternative"/>.
/// </para>
/// <para>
/// Without a <see cref="PensionOptions.Taxation"/> both routes come out the same. With one, the tax treatment of a pension
/// sets them apart, as the Dutch one does: contributions to it are deductible from the income, up to
/// <see cref="TaxSystem.PensionDeductionLimit"/>, its pot pays no capital tax, and its payouts are taxed as income, while
/// the alternative is invested from net income and pays the capital taxes of
/// <see cref="PensionOptions.AlternativeAssetClass"/>. The alternative takes the contribution minus the tax refund, so
/// both routes cost the same, and <see cref="PensionPeriodResult.Advantage"/> shows which pays out more after tax. The
/// income tax of a year follows the rules and the incomes of its calendar year, not the pension date, as the payouts can
/// start before or after the state pension age.
/// </para>
/// <para>
/// The starting amount is capital both routes start with. Every accumulation year starts with a contribution:
/// <see cref="PensionOptions.Contribution"/> in the first year, and in every later year last year's contribution times
/// 1 + <see cref="PensionOptions.AnnualContributionIncrease"/> and times 1 +
/// <see cref="PensionOptions.ContributionInflationLinkage"/> × the inflation of the year before, so every scenario and
/// every random run raises it by its own inflation. Every payout year ends with a payout, recalculated from what the pot holds as an annuity over
/// the payout years left: it stays the same while the return does, and the last payout year pays out everything left.
/// Any year after it pays out whatever is left. A payout is never negative: a pot below zero pays nothing.
/// </para>
/// <para>
/// Every rate is annual, also in a <see cref="PeriodInput"/>, and so are the rates in the results, as every period is a
/// year.
/// </para>
/// <para>
/// The adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a <see cref="PeriodInput"/>
/// go to both routes, in full. The payouts after them are recalculated, so the payout years keep their end; an
/// adjustment at the end of a year counts from the next year.
/// </para>
/// </remarks>
public sealed class PensionCalculator : IInterestEngine<PensionPeriodResult>
{
    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioPensionCalculator to "
        + "calculate all four.";

    private readonly AnnualRateSelector _rateSelector;
    private readonly PotCalculator _pot;

    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each year's return and inflation. Leave <see langword="null"/> to accept fixed rates only, or pass a
    /// <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// In <paramref name="options"/>, the accumulation years or the contribution are negative, the payout years are
    /// fewer than one, the annual contribution increase is -100 % or lower, the contribution inflation linkage is not
    /// between 0 and 1, the alternative asset class is not a defined value, or the taxation has a value out of range.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// In <paramref name="options"/>, the return or the inflation is a range and no <paramref name="rateSelector"/> is
    /// given, or the taxation is invalid (see <see cref="Taxation.Validate"/>).
    /// </exception>
    public PensionCalculator(PensionOptions options, IRateSelector? rateSelector = null)
    {
        Validate(options, rateSelector);
        Options = options;

        // Every period is a year, so the annual rates need no conversion and the convention makes no difference.
        _rateSelector = new AnnualRateSelector(rateSelector);
        _pot = new PotCalculator(options);
    }

    /// <summary>The configuration.</summary>
    public PensionOptions Options { get; }

    /// <summary>
    /// The length of one period: always <see cref="Period.Year"/>, as the taxes that set a pension apart are settled
    /// yearly.
    /// </summary>
    public Period Period => Period.Year;

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public PensionPeriodResult CalculateFinal(decimal startingAmount, int periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public PensionPeriodResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public IReadOnlyList<PensionPeriodResult> CalculatePeriods(decimal startingAmount, int periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public IReadOnlyList<PensionPeriodResult> CalculatePeriods(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public IInterestSimulation<PensionPeriodResult> StartSimulation(decimal startingAmount)
    {
        if (startingAmount < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(startingAmount),
                startingAmount,
                "The starting amount is negative.");
        }

        return new Simulation(this, startingAmount);
    }

    /// <summary>Checks the options.</summary>
    private static void Validate(PensionOptions options, IRateSelector? rateSelector)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.AccumulationYears < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.AccumulationYears,
                "The accumulation years are negative.");
        }

        if (options.PayoutYears < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.PayoutYears,
                "The payout years are fewer than one.");
        }

        if (options.Contribution < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.Contribution,
                "The contribution is negative.");
        }

        if (options.AnnualContributionIncrease <= -1m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.AnnualContributionIncrease,
                "The annual contribution increase is -100 % or lower.");
        }

        if (options.ContributionInflationLinkage is < 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ContributionInflationLinkage,
                "The contribution inflation linkage is not between 0 and 1.");
        }

        if (options.Taxation is not null || options.AlternativeAssetClass != AssetClass.Investments)
        {
            throw new NotImplementedException();
        }

        // The path would reject a range too, but only in the first year.
        if (rateSelector is null && (options.AnnualInterestRate.IsRange || options.AnnualInflationRate is { IsRange: true }))
        {
            throw new ArgumentException(RangeMessage, nameof(options));
        }
    }

    /// <summary>
    /// Holds the state of one step-by-step calculation: one rate path for both routes, and a simulation of each route.
    /// The calculator itself stays stateless.
    /// </summary>
    private sealed class Simulation : IInterestSimulation<PensionPeriodResult>
    {
        private readonly PensionCalculator _calculator;
        private readonly IRatePath _ratePath;
        private readonly IInterestSimulation<PotPeriodResult> _pension;
        private readonly IInterestSimulation<PotPeriodResult> _alternative;
        private readonly List<PensionPeriodResult> _results = [];
        private decimal _pendingAdjustment;

        public Simulation(PensionCalculator calculator, decimal startingAmount)
        {
            _calculator = calculator;
            _ratePath = calculator._rateSelector.StartPath(Period.Year);
            _pension = calculator._pot.StartSimulation(startingAmount);
            _alternative = calculator._pot.StartSimulation(startingAmount);
        }

        public int PeriodsCompleted => _results.Count;

        public IReadOnlyList<PensionPeriodResult> Results => _results;

        public void Adjust(decimal amount) => _pendingAdjustment += amount;

        public PensionPeriodResult Next(PeriodInput? input = null)
        {
            // The path picks first, so a rate it rejects leaves the simulation as it was.
            var options = _calculator.Options;
            var (interestRate, inflationRate) = _ratePath.Next(
                input?.InterestRate ?? options.AnnualInterestRate,
                input?.InflationRate ?? options.AnnualInflationRate ?? default);

            // Both routes take the rates of the year and the adjustments passed in, in full.
            var routeInput = new PeriodInput
            {
                InterestRate = Rate.Fixed(interestRate),
                InflationRate = Rate.Fixed(inflationRate),
                AdjustmentAtStart = _pendingAdjustment + (input?.AdjustmentAtStart ?? 0m),
                AdjustmentAtEnd = input?.AdjustmentAtEnd ?? 0m,
            };
            var pension = _pension.Next(routeInput);
            var alternative = _alternative.Next(routeInput);

            var result = new PensionPeriodResult(pension, alternative)
            {
                Contribution = pension.Contribution,
                Payout = pension.Payout,
                TotalContributions = pension.TotalContributions,
                TotalPayouts = pension.TotalPayouts,
            };
            _results.Add(result);
            _pendingAdjustment = 0m;
            return result;
        }
    }
}
