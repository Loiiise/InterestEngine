namespace InterestEngine.Tax;

/// <summary>
/// A contribution an employee pays on the own income beside the income tax (sociale premie), such as for a state pension,
/// health or unemployment insurance: rates on the own income up to a ceiling, of which a share may lower the taxable income.
/// </summary>
/// <remarks>
/// <para>
/// In the Netherlands the national insurance contributions (premies volksverzekeringen) are part of the rates of box 1, so
/// the Dutch rules have none. Elsewhere they're usually separate, and in most countries they're deducted before the income
/// tax, which lowers it a lot. <see cref="IncomeTax.Calculate"/> counts them in the tax it returns, so the value of a
/// deduction and the income left after taxes come out right.
/// </para>
/// <para>
/// They're charged on the own income only: contributions on pension payouts and benefits are left out. The amounts of the
/// brackets are in money of the first year of a calculation and follow <see cref="TaxSystem.AmountsIndexation"/>; the
/// rates stay as they are.
/// </para>
/// </remarks>
public sealed record SocialContribution
{
    /// <summary>
    /// The rates on the own income, each from 0 to 1. A ceiling is a bracket at 0 %:
    /// <c>[new(0m, 0.093m), new(96_600m, 0m)]</c> charges 9.3 % of the income up to €96,600.
    /// </summary>
    public required Brackets Brackets { get; init; }

    /// <summary>
    /// The share of the contribution that is deducted from the taxable income, from 0 to 1. 0 unless set: the contribution
    /// doesn't lower the income tax.
    /// </summary>
    public decimal DeductibleShare { get; init; }

    /// <summary>The contribution on an own income: <see cref="Brackets"/> applied to it.</summary>
    /// <param name="ownIncome">The own income, in money of the year.</param>
    /// <param name="index">
    /// How much the tax amounts have grown since the first year of the calculation: every bracket starts at its
    /// <see cref="Bracket.From"/> times this. 1 in the first year.
    /// </param>
    public decimal Calculate(decimal ownIncome, decimal index = 1m) => throw new NotImplementedException();
}
