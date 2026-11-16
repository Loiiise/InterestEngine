namespace InterestEngine.Core;

/// <summary>The outcome of one period in one scenario.</summary>
/// <remarks>
/// Not sealed, so specialised engines can extend it with their own figures.
/// A real value is the nominal value divided by the price index at the moment it occurs: adjustments at the start of
/// a period use the index at the start, everything else the index at the end. Real values therefore don't add up;
/// the difference is the purchasing power lost to inflation.
/// </remarks>
public record PeriodResult
{
    /// <summary>The number of the period, starting at 1.</summary>
    public required int PeriodNumber { get; init; }

    /// <summary>The interest rate applied in this period.</summary>
    public required decimal InterestRate { get; init; }

    /// <summary>The inflation applied in this period; 0 when none was given.</summary>
    public required decimal InflationRate { get; init; }

    /// <summary>The real interest rate by the Fisher equation: (1 + interest) / (1 + inflation) - 1.</summary>
    public required decimal RealInterestRate { get; init; }

    /// <summary>
    /// The price index at the end of this period: the product of (1 + inflation) over all periods so far.
    /// It is 1 at the start of the calculation.
    /// </summary>
    public required decimal PriceIndex { get; init; }

    /// <summary>The balance at the start of the period, before adjustments: the previous closing balance.</summary>
    public required Amount OpeningBalance { get; init; }

    /// <summary>The net deposits and withdrawals of this period, at its start and its end.</summary>
    public required Amount Adjustment { get; init; }

    /// <summary>The interest earned (or charged) in this period.</summary>
    public required Amount Interest { get; init; }

    /// <summary>The balance at the end of the period: opening balance + adjustment + interest.</summary>
    public required Amount ClosingBalance { get; init; }

    /// <summary>The sum of all adjustments up to and including this period.</summary>
    public required Amount TotalAdjustments { get; init; }

    /// <summary>The sum of all interest up to and including this period.</summary>
    public required Amount TotalInterest { get; init; }
}
