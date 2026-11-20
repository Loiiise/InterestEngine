namespace InterestEngine.Tax;

/// <summary>The income a <see cref="TaxCredit"/> builds up and phases out with.</summary>
public enum TaxCreditBasis
{
    /// <summary>
    /// The taxable income: own income plus additions, minus deductions, plus the income from the own home. A deduction
    /// changes it, as with the Dutch algemene heffingskorting.
    /// </summary>
    TaxableIncome,

    /// <summary>
    /// The taxpayer's own income alone, before any addition or deduction, as with the Dutch arbeidskorting on income from
    /// work. A deduction leaves it as it is.
    /// </summary>
    OwnIncome,
}
