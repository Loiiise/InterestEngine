using System.Diagnostics.CodeAnalysis;
using InterestEngine.CompoundInterest;
using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// The outcome of one month of a <see cref="PlanCalculator"/>: the household's net worth, with cash, every account and the
/// homes.
/// </summary>
/// <remarks>
/// <para>
/// The figures are those of the household's net worth (vermogen): cash, every pot and pension and the value of the homes,
/// minus what the loans and mortgages owe. <see cref="PeriodResult.Adjustment"/> is the money that came in from outside,
/// net: <see cref="Income"/> minus <see cref="Expenses"/> minus <see cref="Taxes"/>, plus the adjustments passed in. Money
/// moved between cash and the accounts doesn't change it, and neither does buying a home, apart from its costs. <see cref="PeriodResult.Interest"/>
/// is the return of everything together: the interest of cash and the pots, the return of the pensions and the change in
/// the value of the homes, minus the interest charged on loans, mortgages and cash below zero.
/// </para>
/// <para>
/// <see cref="PeriodResult.InterestRate"/> is that return divided by the net worth it was earned on: the opening net worth
/// plus what came in at the start of the month. It is 0 when that is 0 or less, as a return on nothing, or on a debt, has
/// no rate. Every account shares the inflation, so the inflation and the price index are those of every account. In a
/// summary of several months these monthly returns are compounded over its months, so a month with a rate of 0 counts as
/// a month without growth.
/// </para>
/// </remarks>
public sealed record PlanPeriodResult : PeriodResult
{
    /// <summary>Creates the result of a month from its figures, the result of cash and those of the accounts.</summary>
    /// <param name="figures">The figures of the household's net worth in the month.</param>
    /// <param name="cash">The result of the cash account in the month.</param>
    /// <param name="accounts">The results of the accounts in the month, in the order of the plan.</param>
    [SetsRequiredMembers]
    public PlanPeriodResult(PeriodResult figures, CompoundInterestPeriodResult cash, PlanAccountResults accounts)
        : base(figures)
    {
        Cash = cash;
        Accounts = accounts;
    }

    /// <summary>The income of the month: every income that applies. It comes in at the start of the month.</summary>
    public Amount Income { get; init; }

    /// <summary>
    /// The spending of the month, as a positive amount: the rent, the living costs and the other expenses that apply, what
    /// the homes cost to own, and the costs of buying a home. It goes out at the start of the month. Repayments, mortgage
    /// payments and contributions aren't spending, as they move money into an account.
    /// </summary>
    public Amount Expenses { get; init; }

    /// <summary>The result of the cash account.</summary>
    public CompoundInterestPeriodResult Cash { get; init; }

    /// <summary>
    /// The result of every account: those of <see cref="PlanOptions.Accounts"/> in their order, then the mortgages of the
    /// homes owned from the start and those of the homes bought, in the order of the homes and the milestones.
    /// </summary>
    public PlanAccountResults Accounts { get; init; }

    /// <summary>
    /// The value of every home the household owns at the end of the month together. Deflated at the end of the month.
    /// </summary>
    public Amount HomeValue { get; init; }

    /// <summary>The milestones reached this month, in the order of <see cref="PlanOptions.Milestones"/>.</summary>
    public ReachedMilestones Milestones { get; init; } = ReachedMilestones.None;

    /// <summary>
    /// The taxes paid this month, as a positive amount, and below zero for a refund: in the last month of a year, what
    /// the plan's items change in the income tax (<see cref="PlanIncomeTax.Settlement"/>, the fiscal partner's
    /// included), the household's taxes on capital (<see cref="PlanCapitalTax.Tax"/>), and the taxes on the gains the pots'
    /// withdrawals realized. All of it is paid from cash. 0 in every other month and in an untaxed plan. Deflated at the
    /// end of the month.
    /// </summary>
    public Amount Taxes { get; init; }

    /// <summary>
    /// The income tax of the year of the person of <see cref="PlanOptions.Taxation"/>, in its last month: the one
    /// calculation of their own income with everything the plan adds to it and deducts from it; with a fiscal partner,
    /// the items that are theirs. <see langword="null"/> in every other month and in an untaxed plan.
    /// </summary>
    public PlanIncomeTax? IncomeTax { get; init; }

    /// <summary>
    /// The income tax of the fiscal partner (<see cref="PlanOptions.FiscalPartner"/>) for the year, in its last month: the
    /// partner's own income with the items of the plan that are theirs. <see langword="null"/> in every other month and in
    /// a plan without a partner.
    /// </summary>
    public PlanIncomeTax? PartnerIncomeTax { get; init; }

    /// <summary>
    /// The household's taxes on capital (box 3) for the year, in its last month: one calculation of everything it holds,
    /// minus its debts, settled from cash. <see langword="null"/> in every other month and in an untaxed plan.
    /// </summary>
    public PlanCapitalTax? CapitalTax { get; init; }

    /// <summary>The result the engine of an account reported this month.</summary>
    /// <typeparam name="TResult">The result of one period of the account's engine.</typeparam>
    /// <param name="account">The account.</param>
    /// <returns>
    /// The engine's result, or <see langword="null"/> in a month the engine didn't run. A pot's engine runs every month, a
    /// mortgage's from the month its home is the plan's, and a pension's in the last month of every year.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="account"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="account"/> isn't one of the plan's accounts.</exception>
    public TResult? Of<TResult>(PlanAccount<TResult> account)
        where TResult : PeriodResult
    {
        ArgumentNullException.ThrowIfNull(account);
        return (TResult?)Accounts[account].EngineResult;
    }

    /// <summary>
    /// Combines this result with the result of the month right after it, as
    /// <see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/> does: the household's figures
    /// combine as <see cref="PeriodResult"/> describes, with the return on net worth compounded over both months, not per
    /// year.
    /// </summary>
    /// <remarks>
    /// <para>Of the plan's own figures:</para>
    /// <list type="bullet">
    /// <item><see cref="Income"/>, <see cref="Expenses"/> and <see cref="Taxes"/> are summed; <see cref="HomeValue"/> is
    /// <paramref name="next"/>'s.</item>
    /// <item><see cref="Cash"/> is combined as a pot.</item>
    /// <item>The <see cref="Accounts"/> are combined account by account: the opening balance is this result's, the
    /// closing balance <paramref name="next"/>'s, and the deposits, withdrawals and interest are summed. The engine
    /// result is the combination of the engine results the account reported in the months covered, and
    /// <see langword="null"/> when it reported none, so <see cref="Of{TResult}"/> works on a summary too. A pension's
    /// covers the plan years whose last month is among them, and a mortgage's starts at its purchase.</item>
    /// <item><see cref="Milestones"/> holds every milestone reached in the months covered, in the order they were
    /// reached.</item>
    /// <item><see cref="IncomeTax"/> and <see cref="PartnerIncomeTax"/> are summed figure by figure over the years whose
    /// last month is among them, and stay <see langword="null"/> when there is none.</item>
    /// <item><see cref="CapitalTax"/> combines over the same years: the capital and the debts are those of the first year's
    /// 1 January, the losses carried forward the last year's, and the other figures are summed. It stays
    /// <see langword="null"/> when there is no year end among them.</item>
    /// </list>
    /// </remarks>
    /// <param name="next">The result of the month right after the ones this result covers.</param>
    /// <returns>A result that covers the months of both.</returns>
    /// <exception cref="ArgumentException"><paramref name="next"/> has other accounts, or its accounts in another order.</exception>
    protected override PlanPeriodResult Combine(PeriodResult next)
    {
        var later = (PlanPeriodResult)next;
        if (!Accounts.Select(account => account.Account).SequenceEqual(later.Accounts.Select(account => account.Account)))
        {
            throw new ArgumentException(
                "The months have other accounts, or their accounts in another order, so they aren't months of one plan.",
                nameof(next));
        }

        var cash = new[] { Cash, later.Cash }.Summarize();
        var accounts = new PlanAccountResults(Accounts.Select((account, index) => account.Combine(later.Accounts[index])));

        return new PlanPeriodResult(base.Combine(next), cash, accounts)
        {
            Income = Income + later.Income,
            Expenses = Expenses + later.Expenses,
            HomeValue = later.HomeValue,
            Milestones = later.Milestones.Count == 0
                ? Milestones
                : Milestones.Count == 0 ? later.Milestones : new ReachedMilestones(Milestones.Concat(later.Milestones)),
            Taxes = Taxes + later.Taxes,
            IncomeTax = PlanIncomeTax.Combine(IncomeTax, later.IncomeTax),
            PartnerIncomeTax = PlanIncomeTax.Combine(PartnerIncomeTax, later.PartnerIncomeTax),
            CapitalTax = PlanCapitalTax.Combine(CapitalTax, later.CapitalTax),
        };
    }
}
