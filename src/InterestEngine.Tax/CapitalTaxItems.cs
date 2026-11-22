namespace InterestEngine.Tax;

/// <summary>
/// A taxpayer's capital in one tax year, for <see cref="TaxSystem.CapitalTaxOn"/>: the holdings with their figures, the
/// debts and their interest, and the losses carried forward from earlier years. Every amount is in money of the year.
/// </summary>
public sealed record CapitalTaxItems
{
    /// <summary>The holdings, such as savings, investments and real estate that isn't the own home. None unless set.</summary>
    public IReadOnlyList<CapitalHolding> Holdings { get; init; } = [];

    /// <summary>
    /// The debts owed at the start of the year. The part above the threshold of the year's <see cref="DebtDeduction"/>
    /// counts against the capital. It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal Debts { get; init; }

    /// <summary>
    /// The interest paid on the debts during the year, which lowers an actual return; below zero for interest received
    /// on a debt at a negative rate. 0 unless set.
    /// </summary>
    public decimal DebtInterest { get; init; }

    /// <summary>
    /// The losses carried forward from earlier years, which a tax on the actual return offsets after its allowance. It
    /// must be 0 or more; 0 unless set.
    /// </summary>
    public decimal LossesCarriedForward { get; init; }
}
