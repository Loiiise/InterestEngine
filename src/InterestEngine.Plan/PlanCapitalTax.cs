using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Plan;

/// <summary>
/// The household's taxes on capital (box 3) for one year of a plan: one calculation of everything it holds, minus its
/// debts, with one allowance and one tariff (<see cref="TaxSystem.CapitalTaxOn"/>).
/// </summary>
/// <remarks>
/// <para>
/// The holdings are the pots and cash with an asset class, and the homes that aren't the own home. The debts are the
/// loans (<see cref="LoanAccount"/>), the pots without an asset class that start the year below zero, and the mortgages of
/// the homes that aren't the own home; the system's <see cref="TaxSystem.Debts"/> decide how much of them counts. With a
/// fiscal partner the capital and the debts are split equally between the partners, so every amount of the taxes counts
/// twice, the debt threshold too.
/// </para>
/// <para>
/// The plan settles it at the end of the year's last month, from cash. The taxes on the gains that a pot's withdrawals
/// realized aren't part of it: each pot pays its own, from cash too. Every amount is deflated at the end of that month.
/// </para>
/// </remarks>
public sealed record PlanCapitalTax
{
    /// <summary>
    /// What the holdings held at the start of the year: the pots and cash with an asset class, and the homes that aren't
    /// the own home owned on 1 January.
    /// </summary>
    public Amount Capital { get; init; }

    /// <summary>What the debts owed at the start of the year: all of them, before the threshold of the system's debt rule.</summary>
    public Amount Debts { get; init; }

    /// <summary>The interest charged on the debts during the year.</summary>
    public Amount DebtInterest { get; init; }

    /// <summary>
    /// The return of the holdings during the year: the interest of the pots and cash, and the change in value of the homes
    /// since 1 January or since they were bought. The money the plan moved in and out isn't a return.
    /// </summary>
    public Amount Return { get; init; }

    /// <summary>What the tariff applied to, after the allowance, the debts and the losses used.</summary>
    public Amount TaxableAmount { get; init; }

    /// <summary>The tax of the year, paid from cash.</summary>
    public Amount Tax { get; init; }

    /// <summary>The losses carried forward to the next year, which a tax on the actual return offsets after its allowance.</summary>
    public Amount LossesCarriedForward { get; init; }

    /// <summary>
    /// Combines the capital taxes of two consecutive spans of months, for a summary: the capital and the debts are the
    /// earlier one's, as they are positions on its first 1 January, the losses carried forward the later one's, and the
    /// interest, the return, the taxable amount and the tax are summed.
    /// </summary>
    /// <param name="earlier">The capital tax of the earlier span, or <see langword="null"/> when it has no year end.</param>
    /// <param name="later">The capital tax of the later span, or <see langword="null"/> when it has no year end.</param>
    /// <returns>The capital tax of both spans, or <see langword="null"/> when neither has one.</returns>
    internal static PlanCapitalTax? Combine(PlanCapitalTax? earlier, PlanCapitalTax? later) => (earlier, later) switch
    {
        ({ } first, { } second) => new PlanCapitalTax
        {
            Capital = first.Capital,
            Debts = first.Debts,
            DebtInterest = first.DebtInterest + second.DebtInterest,
            Return = first.Return + second.Return,
            TaxableAmount = first.TaxableAmount + second.TaxableAmount,
            Tax = first.Tax + second.Tax,
            LossesCarriedForward = second.LossesCarriedForward,
        },
        (null, _) => later,
        _ => earlier,
    };
}
