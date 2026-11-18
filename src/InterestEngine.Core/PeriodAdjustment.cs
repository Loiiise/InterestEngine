namespace InterestEngine.Core;

/// <summary>
/// Deposits (positive) or withdrawals (negative) at the start and the end of a period: the ones a specialised engine
/// schedules, or the ones passed in.
/// </summary>
/// <param name="AtStart">Applied at the start of the period, before interest.</param>
/// <param name="AtEnd">Applied at the end of the period, after interest.</param>
public readonly record struct PeriodAdjustment(decimal AtStart, decimal AtEnd)
{
    /// <summary>No adjustments.</summary>
    public static PeriodAdjustment None => default;
}
