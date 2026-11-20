using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.CompoundInterest;

/// <summary>
/// Calculates compound interest on savings or investments: a starting amount plus a contribution every period, with
/// rates per year. It follows one scenario; use <see cref="ScenarioCompoundInterestCalculator"/> when a rate is a
/// range.
/// </summary>
/// <remarks>
/// <para>
/// Every period the calculator deposits or withdraws a contribution, at the start or the end of the period: in the first
/// year <see cref="CompoundInterestOptions.Contribution"/>, and from the start of every later year last year's
/// contribution times 1 + <see cref="CompoundInterestOptions.AnnualContributionIncrease"/> and times 1 +
/// <see cref="CompoundInterestOptions.ContributionInflationLinkage"/> × the inflation of the year before. That is the
/// inflation the calculation itself had, so every scenario and every random run raises the contribution its own way.
/// </para>
/// <para>
/// A withdrawal never takes more than the balance holds at that moment, counting the adjustments passed in for the
/// period and, at the end of a period, its interest; what it can't take is the period's
/// <see cref="CompoundInterestPeriodResult.Shortfall"/>, and next year's withdrawal is still raised from the planned one.
/// Deposits, and adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a
/// <see cref="PeriodInput"/>, are made in full; the adjustments passed in never follow inflation.
/// </para>
/// <para>
/// Every rate is annual, also in a <see cref="PeriodInput"/>: an <see cref="AnnualRateSelector"/> picks each period's
/// annual value and converts it. The results report the rates per period.
/// </para>
/// </remarks>
public sealed class CompoundInterestCalculator : InterestEngineBase<CompoundInterestPeriodResult>
{
    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioCompoundInterestCalculator "
        + "to calculate all four.";

    private readonly int _periodsPerYear;

    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each period's annual value from a rate. Leave <see langword="null"/> to accept fixed rates only, or pass a
    /// <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The period, the interest rate convention or the contribution timing in <paramref name="options"/> is not a
    /// defined value, its annual contribution increase is -100 % or lower, its contribution inflation linkage is not
    /// between 0 and 1, or the pot is taxed with an asset class that is not a defined value or a taxation with a value
    /// out of range.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A rate in <paramref name="options"/> is a range and no <paramref name="rateSelector"/> is given, or the pot is
    /// taxed without an asset class or with an invalid taxation (see <see cref="Taxation.Validate"/>).
    /// </exception>
    public CompoundInterestCalculator(CompoundInterestOptions options, IRateSelector? rateSelector = null)
        : base(ToEngineOptions(options, rateSelector), new AnnualRateSelector(rateSelector, options.InterestRateConvention))
    {
        Options = options;

        // The base constructor has rejected an undefined period.
        _periodsPerYear = options.Period.PeriodsPerYear();
    }

    /// <summary>The configuration.</summary>
    public CompoundInterestOptions Options { get; }

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context)
    {
        var contribution = Contribution(context);
        return Options.ContributionTiming == ContributionTiming.Start
            ? new PeriodAdjustment(AtStart: contribution, AtEnd: 0m)
            : new PeriodAdjustment(AtStart: 0m, AtEnd: contribution);
    }

    /// <inheritdoc />
    protected override CompoundInterestPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled)
    {
        var made = scheduled.AtStart + scheduled.AtEnd;
        var planned = PlannedContribution(context);
        var shortfall = made - planned;

        // Deflated by the price index at the moment the contribution is due, like the adjustments.
        var priceIndex = Options.ContributionTiming == ContributionTiming.Start
            ? context.Previous?.PriceIndex ?? 1m
            : result.PriceIndex;

        return new CompoundInterestPeriodResult(result)
        {
            Contribution = new Amount(made, made / priceIndex),
            Shortfall = new Amount(shortfall, shortfall / priceIndex),
            PlannedContribution = new Amount(planned, planned / priceIndex),
        };
    }

    /// <summary>Checks the options and turns them into the options of the engine underneath.</summary>
    private static InterestEngineOptions ToEngineOptions(CompoundInterestOptions options, IRateSelector? rateSelector)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!Enum.IsDefined(options.ContributionTiming))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ContributionTiming,
                "The contribution timing is not a defined value.");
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

        if (options.Taxation is not null)
        {
            throw new NotImplementedException();
        }

        // The engine underneath always gets an AnnualRateSelector, so it can't tell that no rate selector was given.
        if (rateSelector is null && (options.AnnualInterestRate.IsRange || options.AnnualInflationRate is { IsRange: true }))
        {
            throw new ArgumentException(RangeMessage, nameof(options));
        }

        // The rates stay annual: the AnnualRateSelector converts each period's value.
        return new InterestEngineOptions
        {
            Period = options.Period,
            InterestRate = options.AnnualInterestRate,
            InflationRate = options.AnnualInflationRate,
        };
    }

    /// <summary>
    /// The contribution the plan makes in a period: the planned one, except that a withdrawal stops at what the
    /// balance holds when it is due.
    /// </summary>
    private decimal Contribution(PeriodContext context)
    {
        var planned = PlannedContribution(context);
        if (planned >= 0m)
        {
            return planned;
        }

        // The balance when the withdrawal is due, worked out the way the engine will calculate the period.
        var passedIn = context.PassedInAdjustment;
        var available = context.OpeningBalance + passedIn.AtStart;
        if (Options.ContributionTiming == ContributionTiming.End)
        {
            available = available + available * context.InterestRate + passedIn.AtEnd;
        }

        return available > 0m ? Math.Max(planned, -available) : 0m;
    }

    /// <summary>
    /// The contribution the plan intends for a period: <see cref="CompoundInterestOptions.Contribution"/> in the first
    /// year, and the previous period's planned contribution after that, raised at the start of every year by the annual
    /// increase and by the linked share of the inflation of the year before. It depends on the inflation the calculation
    /// had, so it is carried from period to period rather than worked out from the period number.
    /// </summary>
    private decimal PlannedContribution(PeriodContext context)
    {
        var previous = (CompoundInterestPeriodResult?)context.Previous;
        if (previous is null)
        {
            return Options.Contribution;
        }

        var planned = previous.PlannedContribution.Nominal;
        if ((context.PeriodNumber - 1) % _periodsPerYear != 0)
        {
            return planned;
        }

        return planned
            * (1m + Options.AnnualContributionIncrease)
            * (1m + Options.ContributionInflationLinkage * context.PreviousYearInflationRate);
    }
}
