namespace InterestEngine.Core;

/// <summary>Optional changes for a single period.</summary>
public sealed record PeriodInput
{
    /// <summary>Overrides <see cref="InterestEngineOptions.InterestRate"/> for this period.</summary>
    public Rate? InterestRate { get; init; }

    /// <summary>Overrides <see cref="InterestEngineOptions.InflationRate"/> for this period.</summary>
    public Rate? InflationRate { get; init; }

    /// <summary>A deposit (positive) or withdrawal (negative) at the start of the period, before interest.</summary>
    public decimal AdjustmentAtStart { get; init; }

    /// <summary>
    /// A deposit (positive) or withdrawal (negative) at the end of the period, after interest, such as a loan payment.
    /// </summary>
    public decimal AdjustmentAtEnd { get; init; }
}
