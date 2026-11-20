namespace InterestEngine.Tax;

/// <summary>What a <see cref="CapitalTax"/> taxes in a year.</summary>
public enum CapitalTaxBase
{
    /// <summary>
    /// The wealth itself (vermogensbelasting): the balance at the start of the year, minus the allowance.
    /// </summary>
    Wealth,

    /// <summary>
    /// A deemed return (forfaitair rendement): <see cref="CapitalTax.DeemedReturn"/> applied to the balance at the start
    /// of the year minus the allowance, as box 3 has done since 2001.
    /// </summary>
    DeemedReturn,

    /// <summary>
    /// The actual return of the year (vermogensaanwas), including value changes that were not cashed in, minus the
    /// allowance and the losses carried forward.
    /// </summary>
    ActualReturn,

    /// <summary>
    /// The gains realized by withdrawals during the year (vermogenswinst), at average cost, minus the allowance and the
    /// losses carried forward. It is paid out of what was withdrawn, not from the pot.
    /// </summary>
    RealizedGain,
}
