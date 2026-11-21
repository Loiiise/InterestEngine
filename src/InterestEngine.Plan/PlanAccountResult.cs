using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>One month of one account of a plan, as the plan sees it.</summary>
/// <remarks>
/// The balances are what the account adds to the household's net worth: what a pot holds, below zero for a loan. The
/// deposits and withdrawals are those the plan made, at the start of the month. Every real value uses the plan's price
/// index: the deposits and withdrawals the one at the start of the month, the interest and the closing balance the one at
/// its end.
/// </remarks>
public sealed record PlanAccountResult
{
    /// <summary>The account.</summary>
    public required PlanAccount Account { get; init; }

    /// <summary>The balance at the start of the month: the closing balance of the month before.</summary>
    public required Amount OpeningBalance { get; init; }

    /// <summary>What the plan put into the account this month: savings and repayments.</summary>
    public required Amount Deposits { get; init; }

    /// <summary>
    /// What the plan took out of the account this month, as a positive amount: to refill cash, or for a
    /// <see cref="Save.PaidFrom"/>.
    /// </summary>
    public required Amount Withdrawals { get; init; }

    /// <summary>The interest the account earned this month, or was charged when below zero.</summary>
    public required Amount Interest { get; init; }

    /// <summary>
    /// The balance at the end of the month: the opening balance, plus the deposits, minus the withdrawals, plus the
    /// interest.
    /// </summary>
    public required Amount ClosingBalance { get; init; }

    /// <summary>The result the account's engine reported this month, or <see langword="null"/> when it didn't run.</summary>
    public PeriodResult? EngineResult { get; init; }
}
