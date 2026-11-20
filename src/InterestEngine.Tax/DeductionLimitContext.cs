namespace InterestEngine.Tax;

/// <summary>
/// What <see cref="TaxSystem.PensionDeductionLimit"/> can base the deductible part of a pension contribution on. Every
/// amount is in money of the first year of the calculation, and the limit it returns is too; the engine indexes it with
/// the tax amounts.
/// </summary>
/// <param name="Year">The calendar year of the contribution.</param>
/// <param name="Income">The taxpayer's own income this year: the incomes of <see cref="Taxation.Income"/> together.</param>
/// <param name="PreviousYearIncome">
/// The taxpayer's own income the year before. In the first year of a calculation, which has no year before it, it is
/// this year's own income.
/// </param>
/// <param name="PensionAccrual">
/// The pension the taxpayer builds up elsewhere every year, such as with an employer: <see cref="Taxation.PensionAccrual"/>.
/// </param>
public readonly record struct DeductionLimitContext(
    int Year,
    decimal Income,
    decimal PreviousYearIncome,
    decimal PensionAccrual);
