using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Tax;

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
    /// The accounts besides cash, each with a name of its own: pots of savings, investments and loans, loans with a term
    /// or a fixed payment of their own, and pensions. The mortgages belong to their homes instead. None unless set.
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

    /// <summary>
    /// How the household is taxed, settled at the end of every year of the plan. <see langword="null"/> (the default)
    /// leaves the plan untaxed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The income tax (box 1) is one calculation a year, so everything in it shares the brackets: the own income of
    /// <see cref="Taxation.Income"/>, minus the deductible part of the year's contributions to every pension, plus the
    /// part of their payouts that doesn't pay back contributions that weren't deducted (saldomethode), with the own
    /// home's imputed rent for the months it was owned and the deductible interest of its mortgages. What that changes
    /// in the income tax on the own income alone is paid from cash, or refunded into it, at the end of the year. The
    /// pensions share one deduction limit, used in the order the contributions are made, and a pension's starting
    /// balance counts as deducted. With a <see cref="FiscalPartner"/> there are two such calculations, one for each
    /// partner, each with their own pensions and deduction limit, and the own home goes to one of them.
    /// </para>
    /// <para>
    /// The taxes on capital (box 3) are one calculation a year for the household, with one allowance and one tariff
    /// (<see cref="TaxSystem.CapitalTaxOn"/>), paid from cash at the end of the year. It counts what the holdings held on
    /// 1 January and their return during the year: every pot with an asset class
    /// (<see cref="CompoundInterestOptions.AssetClass"/>), cash with <see cref="CashOptions.AssetClass"/>, and every home
    /// that isn't the own home, from the first 1 January it is owned. Against them count the debts: the loans
    /// (<see cref="LoanAccount"/>), the pots without an asset class that start the year below zero, and the mortgages of
    /// the homes that aren't the own home, with what they owe on 1 January and the interest charged during the year, as far
    /// as the system's <see cref="TaxSystem.Debts"/> say. The taxes on the gains a pot's withdrawals realized stay with the
    /// pot, and are paid from cash too. A pot without an asset class that isn't below zero is untaxed, and so is cash
    /// without one. The system's rules on holdings that apply in the same year must agree across the asset classes, as
    /// they share the allowance and the tariff: only their deemed return may differ.
    /// </para>
    /// <para>
    /// The pensions and the mortgages run untaxed, so the tax figures of their engines' results stay 0; the plan reports
    /// the income tax of a year in <see cref="PlanPeriodResult.IncomeTax"/>, the taxes on capital in
    /// <see cref="PlanPeriodResult.CapitalTax"/>, and every tax in <see cref="PlanPeriodResult.Taxes"/>.
    /// </para>
    /// <para>
    /// Left out: the parts of the own home's mortgages that aren't deductible, which box 3 counts as debts; cash below zero
    /// as a debt; the gains realized on real estate under the bill sharing the allowance of the actual return; and the taxes
    /// are settled at the end of the year, not month by month through a provisional assessment.
    /// </para>
    /// </remarks>
    public Taxation? Taxation { get; init; }

    /// <summary>
    /// How the household's fiscal partner is taxed, next to <see cref="Taxation"/>: their own incomes, state pension year
    /// and pension accrual, under the same system and start year. <see langword="null"/> (the default) means there is no
    /// partner. A partner needs a <see cref="Taxation"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// In the income tax (box 1) each partner is taxed on their own income, in their own brackets, with the contributions
    /// to and the payouts of their own pensions (<see cref="PensionAccount.HeldByPartner"/>); each partner has a deduction
    /// limit of their own. The own home's imputed rent and the deductible interest of its mortgages go to one partner every
    /// year: the one with whom the partners' income tax together is lowest, and the person of <see cref="Taxation"/> when it
    /// is the same. The partner's income tax is reported in <see cref="PlanPeriodResult.PartnerIncomeTax"/>, and with
    /// <see cref="CashFlow.NetIncomeFromTaxation"/> the partner's net own income comes in too.
    /// </para>
    /// <para>
    /// The taxes on capital (box 3) are those of the household's capital and debts split equally between the partners,
    /// each with their own allowance and brackets, which is the split that leaves the least tax when the rates rise with
    /// the amount. So every amount of the capital taxes counts twice: the allowance, the brackets, the loss threshold and
    /// the debt threshold.
    /// </para>
    /// <para>
    /// The money stays the household's: everything comes into and goes out of the same cash, and the rules and milestones
    /// don't change. Left out: splitting the own home between the partners, and credits one partner passes on to the other.
    /// </para>
    /// </remarks>
    public Taxation? FiscalPartner { get; init; }

    /// <summary>The currency of every amount the engine takes and returns. <see cref="Currency.EUR"/> unless set.</summary>
    public Currency Currency { get; init; } = Currency.EUR;
}
