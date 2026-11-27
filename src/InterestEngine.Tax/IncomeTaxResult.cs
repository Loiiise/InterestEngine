namespace InterestEngine.Tax;

/// <summary>The income tax of one year and how it came about, in money of that year.</summary>
public readonly record struct IncomeTaxResult
{
    /// <summary>The imputed rent on the home value (eigenwoningforfait); 0 without own-home rules.</summary>
    public decimal ImputedRent { get; init; }

    /// <summary>
    /// What is deducted because the imputed rent exceeds the deductible interest (Wet Hillen): the share
    /// <see cref="OwnHomeTax.ExcessImputedRentDeduction"/> of the difference. 0 when the interest is higher.
    /// </summary>
    public decimal ExcessImputedRentDeduction { get; init; }

    /// <summary>
    /// The income from the own home: <see cref="ImputedRent"/> minus the deductible interest minus
    /// <see cref="ExcessImputedRentDeduction"/>. Negative when the interest is higher: a deduction.
    /// </summary>
    public decimal OwnHomeIncome { get; init; }

    /// <summary>
    /// The social contributions on the own income (<see cref="IncomeTax.Contributions"/>), all of them, also the share
    /// that isn't deductible; 0 without contributions.
    /// </summary>
    public decimal Contributions { get; init; }

    /// <summary>The deductions that follow from the own income (<see cref="IncomeTax.IncomeDeductions"/>); 0 without them.</summary>
    public decimal IncomeDeductions { get; init; }

    /// <summary>
    /// The income the brackets apply to: own income plus additions, minus deductions, minus the deductible share of
    /// <see cref="Contributions"/> and minus <see cref="IncomeDeductions"/>, plus <see cref="OwnHomeIncome"/>.
    /// </summary>
    public decimal TaxableIncome { get; init; }

    /// <summary>
    /// What is added back because a deduction for the own home saves at most
    /// <see cref="OwnHomeTax.MaximumDeductionRate"/> (tariefsaanpassing); 0 without a maximum.
    /// </summary>
    public decimal DeductionCapSurcharge { get; init; }

    /// <summary>The brackets applied to <see cref="TaxableIncome"/>, plus <see cref="DeductionCapSurcharge"/>.</summary>
    public decimal TaxBeforeCredits { get; init; }

    /// <summary>
    /// The tax credits subtracted: their sum, but never more than <see cref="TaxBeforeCredits"/>.
    /// </summary>
    public decimal Credits { get; init; }

    /// <summary>
    /// The tax due, contributions included: <see cref="TaxBeforeCredits"/> minus <see cref="Credits"/>, plus
    /// <see cref="Contributions"/>; 0 or more.
    /// </summary>
    public decimal Tax { get; init; }
}
