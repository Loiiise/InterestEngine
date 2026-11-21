using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// The configuration of a <see cref="PlanCalculator"/>: the inflation every account shares, the cash account, the money
/// that comes in and goes out every month, the accounts and homes, the milestones, and the rules that decide where the
/// money goes.
/// </summary>
/// <remarks>
/// Every amount in a plan is in money of its first year and follows an indexation after that, as each one describes. Every
/// account a rule, a milestone or <see cref="Withdrawals"/> names must be one of <see cref="Accounts"/>, and every
/// milestone a <see cref="Moment.At"/> names one of <see cref="Milestones"/>.
/// </remarks>
public sealed record PlanOptions
{
    /// <summary>
    /// The inflation per year, fixed or a range, always as an effective rate. Every account shares it, and so does every
    /// amount that follows inflation. <see langword="null"/> means 0 %.
    /// </summary>
    public Rate? AnnualInflationRate { get; init; }

    /// <summary>The cash account, where the money comes in and goes out: 0 % and no reserve unless set.</summary>
    public CashOptions Cash { get; init; } = new();

    /// <summary>The money that comes in and goes out every month. None unless set.</summary>
    public CashFlow CashFlow { get; init; } = new();

    /// <summary>
    /// The accounts besides cash, each with a name of its own: pots of savings, investments and loans, and pensions. The
    /// mortgages belong to their homes instead. None unless set.
    /// </summary>
    public IReadOnlyList<PlanAccount> Accounts { get; init; } = [];

    /// <summary>
    /// The homes the household owns at the start, each with its mortgages and the debt they still owe. Homes bought later
    /// come with a <see cref="HomePurchase"/>. None unless set.
    /// </summary>
    public IReadOnlyList<Home> Homes { get; init; } = [];

    /// <summary>
    /// The milestones, goals and home purchases, in the order they are checked every month: a milestone can only wait for
    /// one before it. None unless set.
    /// </summary>
    public IReadOnlyList<Milestone> Milestones { get; init; } = [];

    /// <summary>
    /// The rules that move money from cash into the accounts, in order of priority. Every <see cref="Repay"/> is paid with
    /// the spending, wherever it is listed; the <see cref="Save"/> and <see cref="ContributeToPension"/> rules then take
    /// their turns in this order. None unless set.
    /// </summary>
    public IReadOnlyList<AllocationRule> Allocation { get; init; } = [];

    /// <summary>
    /// The pots that refill cash when the spending, the repayments and the mortgage payments of a month take it below zero,
    /// in order: each gives what it holds until cash is back at zero. A pot that holds nothing, or less, such as a loan,
    /// gives nothing. None unless set, so a shortfall takes cash below zero.
    /// </summary>
    public IReadOnlyList<PotAccount> Withdrawals { get; init; } = [];
}
