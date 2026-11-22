using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Plan;

/// <summary>
/// The income tax of one taxpayer for one year of a plan: one calculation of their own income with everything of the
/// plan that is theirs added to it and deducted from it, so they share the brackets. With a fiscal partner each partner
/// has one: <see cref="PlanPeriodResult.IncomeTax"/> and <see cref="PlanPeriodResult.PartnerIncomeTax"/>.
/// </summary>
/// <remarks>
/// The plan settles it at the end of the year's last month: <see cref="Settlement"/>, the tax with the plan's items minus
/// the tax on the own income alone, is paid from cash, or refunded into it. Every amount is deflated at the end of that
/// month.
/// </remarks>
public sealed record PlanIncomeTax
{
    /// <summary>
    /// The own income of the year: the incomes of the taxpayer's <see cref="Taxation.Income"/> that apply in it.
    /// </summary>
    public Amount OwnIncome { get; init; }

    /// <summary>
    /// The part of the year's contributions to the taxpayer's pensions that is deducted from the income: all of them,
    /// up to the deduction limit they share.
    /// </summary>
    public Amount DeductedContributions { get; init; }

    /// <summary>
    /// The part of the year's payouts of the taxpayer's pensions that is taxed as income: what doesn't pay back
    /// contributions that weren't deducted (saldomethode).
    /// </summary>
    public Amount TaxablePayouts { get; init; }

    /// <summary>
    /// The imputed rent on the own home (eigenwoningforfait), for the months of the year it was owned; 0 without own-home
    /// rules or an own home, and for the fiscal partner who doesn't take the own home that year.
    /// </summary>
    public Amount ImputedRent { get; init; }

    /// <summary>The interest of the year on the mortgages of the own home that is deductible.</summary>
    public Amount DeductibleInterest { get; init; }

    /// <summary>
    /// What is deducted because the imputed rent exceeds the deductible interest (Wet Hillen); 0 when the interest is
    /// higher.
    /// </summary>
    public Amount ExcessImputedRentDeduction { get; init; }

    /// <summary>The income the brackets apply to, with every item of the plan.</summary>
    public Amount TaxableIncome { get; init; }

    /// <summary>The income tax of the year with every item of the plan.</summary>
    public Amount Tax { get; init; }

    /// <summary>The income tax of the year on the own income alone.</summary>
    public Amount TaxOnOwnIncome { get; init; }

    /// <summary>
    /// What the plan pays at the end of the year, below zero for a refund: <see cref="Tax"/> minus
    /// <see cref="TaxOnOwnIncome"/>.
    /// </summary>
    public Amount Settlement { get; init; }

    /// <summary>
    /// The income taxes of two consecutive stretches of a plan together, for a summary of several months: every figure
    /// summed, or the one that is there when the other stretch has no year end.
    /// </summary>
    /// <param name="earlier">The income tax of the first stretch, or <see langword="null"/> when it has none.</param>
    /// <param name="later">The income tax of the stretch right after it, or <see langword="null"/> when it has none.</param>
    /// <returns>The figures of both summed, or <see langword="null"/> when neither has any.</returns>
    internal static PlanIncomeTax? Combine(PlanIncomeTax? earlier, PlanIncomeTax? later) => (earlier, later) switch
    {
        ({ } first, { } second) => new PlanIncomeTax
        {
            OwnIncome = first.OwnIncome + second.OwnIncome,
            DeductedContributions = first.DeductedContributions + second.DeductedContributions,
            TaxablePayouts = first.TaxablePayouts + second.TaxablePayouts,
            ImputedRent = first.ImputedRent + second.ImputedRent,
            DeductibleInterest = first.DeductibleInterest + second.DeductibleInterest,
            ExcessImputedRentDeduction = first.ExcessImputedRentDeduction + second.ExcessImputedRentDeduction,
            TaxableIncome = first.TaxableIncome + second.TaxableIncome,
            Tax = first.Tax + second.Tax,
            TaxOnOwnIncome = first.TaxOnOwnIncome + second.TaxOnOwnIncome,
            Settlement = first.Settlement + second.Settlement,
        },
        (null, _) => later,
        _ => earlier,
    };
}
