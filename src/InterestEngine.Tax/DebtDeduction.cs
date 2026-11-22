namespace InterestEngine.Tax;

/// <summary>
/// How debts lower the taxes on capital over a range of calendar years (schulden in box 3): the debts above a threshold
/// count against the capital, with a deemed return of their own, and the interest paid on every debt lowers an actual
/// return.
/// </summary>
/// <remarks>
/// <para>
/// Debts count where <see cref="TaxSystem.CapitalTaxOn"/> taxes a taxpayer's holdings together. Box 3 from 2023 to 2028
/// subtracts the debts above the schuldendrempel from the capital and a deemed return on them from the deemed return of
/// the holdings; with counter-evidence the interest on all debts lowers the actual return. The Wet werkelijk rendement
/// box 3 lowers the actual return by the interest, without a threshold: a rule with neither a threshold nor a deemed
/// return.
/// </para>
/// <para>
/// The threshold is in money of the first year of a calculation and follows <see cref="TaxSystem.AmountsIndexation"/>;
/// the deemed return stays as it is.
/// </para>
/// </remarks>
public sealed record DebtDeduction : IYearRange
{
    /// <inheritdoc />
    public int? FromYear { get; init; }

    /// <inheritdoc />
    public int? UntilYear { get; init; }

    /// <summary>
    /// The part of the debts that doesn't count against the capital (schuldendrempel), for
    /// <see cref="CapitalTaxBase.Wealth"/> and <see cref="CapitalTaxBase.DeemedReturn"/>. It doesn't limit the interest
    /// that lowers an actual return. It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal Threshold { get; init; }

    /// <summary>
    /// For <see cref="CapitalTaxBase.DeemedReturn"/> only: the deemed return on the debts above the threshold (forfaitair
    /// rendement op schulden), subtracted from the deemed return of the holdings. It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal DeemedReturn { get; init; }
}
