using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>One month of one account of a plan, as the plan sees it.</summary>
/// <remarks>
/// <para>
/// The balances are what the account adds to the household's net worth: what a pot or a pension holds, and below zero
/// what a loan or a mortgage owes. Between the year ends of a pension they are what it held plus the return of the months
/// so far.
/// </para>
/// <para>
/// The deposits and withdrawals are the money that went in and came out: the plan's at the start of the month, and the
/// payments of a mortgage and the payout of a pension at its end. Every real value uses the plan's price index at the
/// moment the money moved; the interest and the closing balance use the one at the end of the month.
/// </para>
/// </remarks>
public sealed record PlanAccountResult
{
    /// <summary>The account.</summary>
    public required PlanAccount Account { get; init; }

    /// <summary>The balance at the start of the month: the closing balance of the month before.</summary>
    public required Amount OpeningBalance { get; init; }

    /// <summary>
    /// What went into the account this month: savings, repayments, contributions, and the payments of a mortgage.
    /// </summary>
    public required Amount Deposits { get; init; }

    /// <summary>
    /// What came out of the account this month, as a positive amount: to refill cash, for a <see cref="Save.PaidFrom"/>
    /// or a purchase's own funds, the payout of a pension, and what a mortgage borrowed when its home was bought.
    /// </summary>
    public required Amount Withdrawals { get; init; }

    /// <summary>The interest or return the account earned this month; below zero for the interest charged on a debt.</summary>
    public required Amount Interest { get; init; }

    /// <summary>
    /// The balance at the end of the month: the opening balance, plus the deposits, minus the withdrawals, plus the
    /// interest, minus the tax.
    /// </summary>
    public required Amount ClosingBalance { get; init; }

    /// <summary>
    /// The tax paid from the account this month, at the end of a year: the taxes on what a taxed pot holds. A tax on the
    /// gains a pot's withdrawals realized is paid from cash instead. 0 for every other account and month. Deflated at the
    /// end of the month.
    /// </summary>
    public Amount Tax { get; init; }

    /// <summary>
    /// The result the account's engine reported this month, or <see langword="null"/> when it didn't run: for a mortgage
    /// before its home is bought, and for a pension outside the last month of a year.
    /// </summary>
    public PeriodResult? EngineResult { get; init; }

    /// <summary>
    /// Combines this result with the account's result of the month right after it, for a summary of several months: the
    /// opening balance is this one's, the closing balance the next one's, the money that moved is summed, and the engine
    /// results are summarized, leaving out the months the engine didn't run.
    /// </summary>
    /// <param name="next">The account's result of the month right after the ones this result covers.</param>
    /// <returns>A result of the account that covers the months of both.</returns>
    internal PlanAccountResult Combine(PlanAccountResult next) => new()
    {
        Account = Account,
        OpeningBalance = OpeningBalance,
        Deposits = Deposits + next.Deposits,
        Withdrawals = Withdrawals + next.Withdrawals,
        Interest = Interest + next.Interest,
        ClosingBalance = next.ClosingBalance,
        Tax = Tax + next.Tax,
        EngineResult = (EngineResult, next.EngineResult) switch
        {
            ({ } earlier, { } later) => new[] { earlier, later }.Summarize(),
            (null, var later) => later,
            (var earlier, null) => earlier,
        },
    };
}
