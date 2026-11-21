using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// Pays off a loan, a pot below zero, in every month of its window until it is paid off. A repayment is required: it is
/// paid with the spending, before any <see cref="Save"/> and also from below the reserve, and what cash can't pay the
/// <see cref="PlanOptions.Withdrawals"/> refill.
/// </summary>
/// <remarks>
/// Every month the rule deposits <see cref="MonthlyAmount"/> into the pot at the start of the month, but never more than
/// the pot owes then, so the last repayment pays off what is left. A pot that owes nothing gets nothing.
/// </remarks>
public sealed record Repay : AllocationRule
{
    /// <summary>The loan to pay off. It must be one of the plan's accounts.</summary>
    public required PotAccount Account { get; init; }

    /// <summary>The repayment every month, in money of the first year. It must be positive.</summary>
    public required decimal MonthlyAmount { get; init; }

    /// <summary>
    /// How <see cref="MonthlyAmount"/> changes from year to year. <see cref="Indexation.None"/> unless set, as the
    /// repayment of a loan usually stays the same.
    /// </summary>
    public Indexation Indexation { get; init; } = Indexation.None;
}
