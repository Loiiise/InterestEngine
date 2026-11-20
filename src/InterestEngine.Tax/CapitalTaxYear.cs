namespace InterestEngine.Tax;

/// <summary>The figures of one pot in one tax year that a <see cref="CapitalTax"/> can tax, in money of that year.</summary>
public readonly record struct CapitalTaxYear
{
    /// <summary>
    /// The balance at the start of the year: what <see cref="CapitalTaxBase.Wealth"/> and
    /// <see cref="CapitalTaxBase.DeemedReturn"/> tax.
    /// </summary>
    public decimal OpeningBalance { get; init; }

    /// <summary>
    /// The actual return of the year: the balance at its end minus the one at its start, minus deposits and plus
    /// withdrawals. <see cref="CapitalTaxBase.ActualReturn"/> taxes it, and <see cref="CapitalTax.CounterEvidence"/>
    /// compares it with a deemed return. Negative for a loss.
    /// </summary>
    public decimal Return { get; init; }

    /// <summary>
    /// The gains realized by the withdrawals of the year, minus the losses realized: what
    /// <see cref="CapitalTaxBase.RealizedGain"/> taxes. Negative for a loss.
    /// </summary>
    public decimal RealizedGain { get; init; }
}
