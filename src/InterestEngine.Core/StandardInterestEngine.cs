namespace InterestEngine.Core;

/// <summary>
/// The general-purpose engine: it follows one scenario, schedules nothing itself and returns
/// <see cref="PeriodResult"/>. Use <see cref="ScenarioInterestEngine"/> when a rate is a range.
/// </summary>
/// <param name="options">The configuration.</param>
/// <param name="rateSelector">
/// Picks each period's value from a rate. Leave <see langword="null"/> to accept fixed rates only, or pass a
/// <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
/// </param>
public sealed class StandardInterestEngine(InterestEngineOptions options, IRateSelector? rateSelector = null)
    : InterestEngineBase<PeriodResult>(options, rateSelector)
{
    /// <inheritdoc />
    protected override PeriodResult CreateResult(PeriodResult result, PeriodContext context, PeriodAdjustment scheduled) =>
        result;
}
