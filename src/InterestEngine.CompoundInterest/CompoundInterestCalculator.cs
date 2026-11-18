using InterestEngine.Core;

namespace InterestEngine.CompoundInterest;

/// <summary>
/// Calculates compound interest on savings or investments: a starting amount plus a contribution every period, with
/// rates per year. It follows one scenario; use <see cref="ScenarioCompoundInterestCalculator"/> when a rate is a
/// range.
/// </summary>
/// <remarks>
/// <para>
/// Every period the calculator deposits or withdraws <see cref="CompoundInterestOptions.Contribution"/>, raised by
/// <see cref="CompoundInterestOptions.AnnualContributionIncrease"/> every year, at the start or the end of the period.
/// A withdrawal never takes more than the balance holds at that moment, counting the adjustments passed in for the
/// period and, at the end of a period, its interest; what it can't take is the period's
/// <see cref="CompoundInterestPeriodResult.Shortfall"/>. Deposits, and adjustments passed in through
/// <see cref="IInterestSimulation{TResult}.Adjust"/> or a <see cref="PeriodInput"/>, are made in full.
/// </para>
/// <para>
/// Every rate is annual, also in a <see cref="PeriodInput"/>: an <see cref="AnnualRateSelector"/> picks each period's
/// annual value and converts it. The results report the rates per period.
/// </para>
/// </remarks>
public sealed class CompoundInterestCalculator : InterestEngineBase<CompoundInterestPeriodResult>
{
    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each period's annual value from a rate. Leave <see langword="null"/> to accept fixed rates only, or pass a
    /// <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The period, the interest rate convention or the contribution timing in <paramref name="options"/> is not a
    /// defined value, or its annual contribution increase is -100 % or lower.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A rate in <paramref name="options"/> is a range and no <paramref name="rateSelector"/> is given.
    /// </exception>
    public CompoundInterestCalculator(CompoundInterestOptions options, IRateSelector? rateSelector = null)
        : base(ToEngineOptions(options, rateSelector), new AnnualRateSelector(rateSelector, options.InterestRateConvention))
    {
        Options = options;
    }

    /// <summary>The configuration.</summary>
    public CompoundInterestOptions Options { get; }

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    protected override CompoundInterestPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled) =>
        throw new NotImplementedException();

    /// <summary>Checks the options and turns them into the options of the engine underneath.</summary>
    private static InterestEngineOptions ToEngineOptions(CompoundInterestOptions options, IRateSelector? rateSelector) =>
        throw new NotImplementedException();
}
