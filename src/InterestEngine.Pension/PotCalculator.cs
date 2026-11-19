using InterestEngine.Core;

namespace InterestEngine.Pension;

/// <summary>
/// The engine of one route of a pension calculation, the pension pot or the alternative: what the pot holds, its
/// return, a contribution at the start of every accumulation year and a payout at the end of every payout year.
/// </summary>
/// <remarks>
/// The <see cref="PensionCalculator"/> passes in every year's return and inflation, as fixed rates in a
/// <see cref="PeriodInput"/>, so both routes share the rates the calculator picked once. The engine keeps no state of a
/// calculation, so one engine runs the simulations of both routes.
/// </remarks>
internal sealed class PotCalculator : InterestEngineBase<PotPeriodResult>
{
    public PotCalculator(PensionOptions options)
        : base(new InterestEngineOptions { Period = Period.Year, InterestRate = default })
    {
        Options = options;
    }

    /// <summary>The plan of contributions and payouts, as the calculator checked it.</summary>
    public PensionOptions Options { get; }

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    protected override PotPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled) =>
        throw new NotImplementedException();
}
