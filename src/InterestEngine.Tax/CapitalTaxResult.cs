namespace InterestEngine.Tax;

/// <summary>
/// The capital tax of one pot in one tax year, or of a taxpayer's holdings together (see
/// <see cref="TaxSystem.CapitalTaxOn"/>), in money of that year.
/// </summary>
/// <param name="TaxableAmount">What the tariff applied to, after the allowance and the losses used.</param>
/// <param name="Tax">The tax due.</param>
/// <param name="LossesCarriedForward">The losses carried forward to next year, after this year's.</param>
public readonly record struct CapitalTaxResult(decimal TaxableAmount, decimal Tax, decimal LossesCarriedForward);
