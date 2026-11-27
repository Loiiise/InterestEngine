using InterestEngine.Tax;

namespace InterestEngine.Data.TaxSystems;

/// <summary>
/// How much of a pension contribution can be deducted from the income in a year, as a formula of plain values, so a file
/// can hold it and a page can edit it: <see cref="TaxSystem.PensionDeductionLimit"/> is built from it.
/// </summary>
/// <remarks>
/// <para>
/// The limit is <see cref="Amount"/> + <see cref="Rate"/> × (the income up to <see cref="IncomeCap"/> above
/// <see cref="Franchise"/>) − <see cref="AccrualFactor"/> × the pension built up elsewhere, kept between
/// <see cref="Minimum"/> and <see cref="Maximum"/>. Every amount is in money of the first year of a calculation, as the
/// engine indexes the limit with the tax amounts.
/// </para>
/// <para>
/// The Dutch jaarruimte of 2026 is 30 % of last year's income up to €137,800 above the AOW-franchise of €19,172, minus
/// 6.27 times the pension accrual (factor A): <see cref="Basis"/> <see cref="PensionDeductionBasis.PreviousYearIncome"/>,
/// <see cref="Rate"/> 0.30, <see cref="IncomeCap"/> 137,800, <see cref="Franchise"/> 19,172 and
/// <see cref="AccrualFactor"/> 6.27. A fixed limit, such as Spain's €1,500, is an <see cref="Amount"/> alone; no deduction
/// at all is a formula that gives 0.
/// </para>
/// </remarks>
public sealed class PensionDeductionData
{
    /// <summary>Which income counts: last year's, as for the jaarruimte, unless set.</summary>
    public PensionDeductionBasis Basis { get; set; } = PensionDeductionBasis.PreviousYearIncome;

    /// <summary>A fixed part of the limit, such as a fixed amount that can be deducted; 0 or more, 0 unless set.</summary>
    public decimal Amount { get; set; }

    /// <summary>The share of the income that counts which can be deducted, from 0 to 1; 0 unless set.</summary>
    public decimal Rate { get; set; }

    /// <summary>
    /// The most income that counts (aftoppingsgrens); <see langword="null"/> (the default) counts all of it. 0 or more.
    /// </summary>
    public decimal? IncomeCap { get; set; }

    /// <summary>The part of the income that doesn't count (AOW-franchise); 0 or more, 0 unless set.</summary>
    public decimal Franchise { get; set; }

    /// <summary>
    /// What every euro of pension built up elsewhere each year (factor A) takes off the limit; 0 or more, 0 unless set.
    /// </summary>
    public decimal AccrualFactor { get; set; }

    /// <summary>The lowest limit; 0 or more, 0 unless set, so the limit is never negative.</summary>
    public decimal Minimum { get; set; }

    /// <summary>The highest limit; <see langword="null"/> (the default) for none, and otherwise at least <see cref="Minimum"/>.</summary>
    public decimal? Maximum { get; set; }

    /// <summary>The limit of one year, as <see cref="TaxSystem.PensionDeductionLimit"/> asks it.</summary>
    /// <param name="context">The incomes and the pension accrual, in money of the first year of the calculation.</param>
    /// <returns>The limit in money of the first year of the calculation, from <see cref="Minimum"/> to <see cref="Maximum"/>.</returns>
    public decimal Calculate(DeductionLimitContext context) => throw new NotImplementedException();
}

/// <summary>Which income a <see cref="PensionDeductionData"/> formula counts.</summary>
public enum PensionDeductionBasis
{
    /// <summary>The income of the year of the contribution.</summary>
    Income,

    /// <summary>The income of the year before, as the Dutch jaarruimte counts it.</summary>
    PreviousYearIncome,
}
