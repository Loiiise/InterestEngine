namespace InterestEngine.Core;

/// <summary>Deposits (positive) or withdrawals (negative) that a specialised engine schedules for a period.</summary>
/// <param name="AtStart">Applied at the start of the period, before interest.</param>
/// <param name="AtEnd">Applied at the end of the period, after interest.</param>
public readonly record struct PeriodAdjustment(decimal AtStart, decimal AtEnd)
{
    /// <summary>No adjustments.</summary>
    public static PeriodAdjustment None => default;
}
