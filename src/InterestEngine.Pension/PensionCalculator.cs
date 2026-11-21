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
/// adjustment at the end of a year counts from the next year. Under a taxation the pension neither deducts nor taxes
/// them, as <see cref="PensionOptions.Taxation"/> describes.
/// </para>
/// </remarks>
public sealed class PensionCalculator : IInterestEngine<PensionPeriodResult>
{
    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioPensionCalculator to "
        + "calculate all four.";

    private readonly AnnualRateSelector _rateSelector;
    private readonly PotCalculator _pot;
    private readonly PensionTax? _tax;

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
        _tax = options.Taxation is { } taxation ? new PensionTax(taxation) : null;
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

    /// <summary>
    /// Starts a step-by-step calculation whose contributions come from the caller, such as a plan that decides them year by
    /// year: every accumulation year contributes what <paramref name="contributions"/> gives for it, instead of the
    /// contribution the options plan. A contribution from the caller is taxed like a planned one, and the alternative
    /// takes it minus its refund.
    /// </summary>
    /// <param name="startingAmount">The capital both routes start with.</param>
    /// <param name="contributions">
    /// The contribution of an accumulation year, by the number of the year, starting at 1. It is asked once, when the
    /// year is calculated, before anything else, and isn't asked in the payout years. It must be 0 or more.
    /// </param>
    /// <remarks>
    /// The options' <see cref="PensionOptions.Contribution"/>, <see cref="PensionOptions.AnnualContributionIncrease"/>
    /// and <see cref="PensionOptions.ContributionInflationLinkage"/> are ignored. A contribution below 0 makes
    /// <see cref="IInterestSimulation{TResult}.Next"/> throw an <see cref="ArgumentOutOfRangeException"/> and leaves the
    /// simulation as it was.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="contributions"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public IInterestSimulation<PensionPeriodResult> StartSimulation(
        decimal startingAmount,
        Func<int, decimal> contributions)
    {
        ArgumentNullException.ThrowIfNull(contributions);
        if (startingAmount < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(startingAmount),
                startingAmount,
                "The starting amount is negative.");
        }

        return new Simulation(this, startingAmount, contributions);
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

        if (!Enum.IsDefined(options.AlternativeAssetClass))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.AlternativeAssetClass,
                "The alternative asset class is not a defined value.");
        }

        options.Taxation?.Validate(nameof(options));

        // The path would reject a range too, but only in the first year.
        if (rateSelector is null && (options.AnnualInterestRate.IsRange || options.AnnualInflationRate is { IsRange: true }))
        {
            throw new ArgumentException(RangeMessage, nameof(options));
        }
    }

    /// <summary>The result of a year from the results of both routes and the income tax of the year.</summary>
    /// <param name="pension">The result of the pension pot.</param>
    /// <param name="alternative">The result of the alternative.</param>
    /// <param name="previous">The result of the year before, if any.</param>
    /// <param name="tax">The income tax of the year, in money of the year.</param>
    private static PensionPeriodResult Combine(
        PotPeriodResult pension,
        PotPeriodResult alternative,
        PensionPeriodResult? previous,
        YearTax tax)
    {
        // What comes with the contribution is counted at the start of the year, like the contribution; the tax on the
        // payout at the end, like the payout.
        var atStart = previous?.PriceIndex ?? 1m;
        var refund = Deflate(tax.Refund, atStart);
        var payoutTax = Deflate(tax.PayoutTax, pension.PriceIndex);
        var totalPayoutTax = previous is null ? payoutTax : Add(previous.TotalPayoutTax, payoutTax);
        var totalNetPayouts = Subtract(pension.TotalPayouts, totalPayoutTax);
        return new PensionPeriodResult(pension, alternative)
        {
            Contribution = pension.Contribution,
            Payout = pension.Payout,
            TotalContributions = pension.TotalContributions,
            TotalPayouts = pension.TotalPayouts,
            DeductedContribution = Deflate(tax.Deducted, atStart),
            TaxRefund = refund,
            NetContribution = Subtract(pension.Contribution, refund),
            PayoutTax = payoutTax,
            NetPayout = Subtract(pension.Payout, payoutTax),
            TotalTaxRefunds = previous is null ? refund : Add(previous.TotalTaxRefunds, refund),
            TotalPayoutTax = totalPayoutTax,
            TotalNetPayouts = totalNetPayouts,
            Advantage = Subtract(totalNetPayouts, alternative.TotalNetPayouts),
        };
    }

    private static Amount Deflate(decimal nominal, decimal priceIndex) => new(nominal, nominal / priceIndex);

    private static Amount Add(Amount first, Amount second) =>
        new(first.Nominal + second.Nominal, first.Real + second.Real);

    private static Amount Subtract(Amount first, Amount second) =>
        new(first.Nominal - second.Nominal, first.Real - second.Real);

    /// <summary>The income tax of one year of a calculation, in money of the year.</summary>
    /// <param name="Deducted">The part of the contribution deducted from the income.</param>
    /// <param name="Refund">What deducting it saves in income tax.</param>
    /// <param name="PayoutTax">The income tax on the payout.</param>
    private readonly record struct YearTax(decimal Deducted, decimal Refund, decimal PayoutTax);

    /// <summary>
    /// Holds the state of one step-by-step calculation: one rate path for both routes, a simulation of each route, the
    /// contributions from the caller, the contribution the alternative takes every year, and the tax year of a taxed
    /// pension. The calculator itself stays stateless.
    /// </summary>
    private sealed class Simulation : IInterestSimulation<PensionPeriodResult>
    {
        private readonly PensionCalculator _calculator;
        private readonly IRatePath _ratePath;
        private readonly Func<int, decimal>? _contributions;
        private readonly IInterestSimulation<PotPeriodResult> _pension;
        private readonly IInterestSimulation<PotPeriodResult> _alternative;
        private readonly List<decimal> _givenContributions = [];
        private readonly List<decimal> _alternativeContributions = [];
        private readonly List<PensionPeriodResult> _results = [];
        private decimal _pendingAdjustment;
        private PensionTax.TaxYear? _taxYear;

        /// <summary>Starts a calculation.</summary>
        /// <param name="calculator">The calculator.</param>
        /// <param name="startingAmount">The capital both routes start with.</param>
        /// <param name="contributions">
        /// The contributions from the caller, by the number of the year; <see langword="null"/> for the planned ones.
        /// </param>
        public Simulation(PensionCalculator calculator, decimal startingAmount, Func<int, decimal>? contributions = null)
        {
            _calculator = calculator;
            _ratePath = calculator._rateSelector.StartPath(Period.Year);
            _contributions = contributions;

            // Contributions from the caller are kept as they are given, so the pension pot has an engine of its own.
            _pension = contributions is null
                ? calculator._pot.StartSimulation(startingAmount)
                : PotCalculator.PensionPotOf(calculator.Options, year => _givenContributions[year - 1])
                    .StartSimulation(startingAmount);

            // The alternative takes the contribution worked out for it every year, so it has an engine of its own.
            _alternative = new PotCalculator(calculator.Options, year => _alternativeContributions[year - 1])
                .StartSimulation(startingAmount);
            _taxYear = calculator._tax?.FirstYear;
        }

        public int PeriodsCompleted => _results.Count;

        public IReadOnlyList<PensionPeriodResult> Results => _results;

        public void Adjust(decimal amount) => _pendingAdjustment += amount;

        public PensionPeriodResult Next(PeriodInput? input = null)
        {
            // A contribution from the caller is asked for first, so one it gives wrong leaves the simulation as it was.
            var options = _calculator.Options;
            var year = _results.Count + 1;
            decimal? given = null;
            if (_contributions is { } contributions && year <= options.AccumulationYears)
            {
                var contribution = contributions(year);
                if (contribution < 0m)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(input),
                        contribution,
                        $"The contribution the caller gave for year {year} is negative.");
                }

                given = contribution;
            }

            // The path picks first, so a rate it rejects leaves the simulation as it was.
            var (interestRate, inflationRate) = _ratePath.Next(
                input?.InterestRate ?? options.AnnualInterestRate,
                input?.InflationRate ?? options.AnnualInflationRate ?? default);
            if (given is { } yearContribution)
            {
                _givenContributions.Add(yearContribution);
            }

            // Both routes take the rates of the year and the adjustments passed in, in full.
            var routeInput = new PeriodInput
            {
                InterestRate = Rate.Fixed(interestRate),
                InflationRate = Rate.Fixed(inflationRate),
                AdjustmentAtStart = _pendingAdjustment + (input?.AdjustmentAtStart ?? 0m),
                AdjustmentAtEnd = input?.AdjustmentAtEnd ?? 0m,
            };
            var pension = _pension.Next(routeInput);

            // The alternative takes the pension's contribution minus what deducting it saves, so both routes cost the
            // same.
            var (taxYear, tax) = Tax(pension);
            _alternativeContributions.Add(pension.Contribution.Nominal - tax.Refund);
            var alternative = _alternative.Next(routeInput);

            var result = Combine(pension, alternative, _results.Count > 0 ? _results[^1] : null, tax);
            _results.Add(result);
            _taxYear = taxYear;
            _pendingAdjustment = 0m;
            return result;
        }

        /// <summary>
        /// The income tax of a year: the deducted part of the pension's contribution, what deducting it saves, and the tax
        /// on the pension's payout, with the tax year after the year. Nothing for an untaxed pension.
        /// </summary>
        /// <param name="pension">The result of the pension pot in the year.</param>
        private (PensionTax.TaxYear? Year, YearTax Tax) Tax(PotPeriodResult pension)
        {
            if (_calculator._tax is not { } tax || _taxYear is not { } year)
            {
                return (null, default);
            }

            // A tax year after the first follows the inflation of the year before.
            if (_results.Count > 0)
            {
                year = tax.NextYear(year, _results.PreviousYearInflationRate(Period.Year));
            }

            var (deducted, refund, contributed) = tax.Contribute(year, pension.Contribution.Nominal);
            var (payoutTax, paidOut) = tax.PayOut(contributed, pension.Payout.Nominal);
            return (paidOut, new YearTax(deducted, refund, payoutTax));
        }
    }
}
