using InterestEngine.Core;
using InterestEngine.Loan;

namespace InterestEngine.Plan;

/// <summary>
/// A loan of a plan with a term or a fixed payment of its own, run on a <see cref="LoanCalculator"/>: a debt owed from
/// the first month of the plan, such as a personal loan, a car loan or a revolving credit.
/// </summary>
/// <remarks>
/// <para>
/// The loan keeps its own schedule: it pays at the end of every month, as its options describe, and the plan pays that
/// from cash like the spending, before any <see cref="Save"/>; what cash can't pay the
/// <see cref="PlanOptions.Withdrawals"/> refill. Its term counts from the first month of the plan, so a loan that is
/// already running goes in with the term it has left. It shares the plan's inflation, and its rate, fixed or a range, is
/// placed at the plan's position like every rate.
/// </para>
/// <para>
/// In the plan a loan is a debt: its balances count below zero, its payments are deposits that pay it off, and its
/// interest counts against the return. It is untaxed, as box 3 doesn't count debts yet. A loan without a payment of its
/// own, which a <see cref="Repay"/> pays off, is a <see cref="PotAccount"/> below zero instead.
/// </para>
/// </remarks>
public sealed record LoanAccount : PlanAccount<LoanPeriodResult>
{
    /// <summary>
    /// The loan's settings: its rate, fixed or a range, how it is paid off, and its term or payment. It must be monthly
    /// (<see cref="Period.Month"/>) and leave its inflation unset.
    /// </summary>
    public required LoanOptions Options { get; init; }

    /// <summary>The debt still owed at the start of the plan. It must be positive.</summary>
    public required decimal Principal { get; init; }
}
