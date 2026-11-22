using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Pension;
using InterestEngine.Tax;

namespace InterestEngine.Plan;

/// <summary>
/// Calculates a household's money month by month: what comes in and goes out, a cash account, accounts such as savings,
/// investments, loans and pensions, and homes with their mortgages, with milestones and rules that decide where the money
/// goes. It follows one scenario; use <see cref="ScenarioPlanCalculator"/> when a rate is a range.
/// </summary>
/// <remarks>
/// <para>
/// Every account runs on the engine of its kind, and so does cash: a <see cref="PotAccount"/> on a
/// <see cref="CompoundInterestCalculator"/>, a <see cref="LoanAccount"/> on a <see cref="LoanCalculator"/>, a
/// <see cref="MortgageAccount"/> on a <see cref="MortgageCalculator"/> and a <see cref="PensionAccount"/> on a
/// <see cref="PensionCalculator"/>. The engines keep their own schedules, such as the payments of a loan or a mortgage and
/// the payouts of a pension; every other deposit and withdrawal is the plan's. Every month the
/// plan picks the rates once, from one rate path: the inflation, which every account shares, and a position from 0 to 1 at
/// which it places the annual rate range of every account, so their rates move together. Each account gets its rate and
/// the inflation as fixed annual rates, and turns them into rates for its own periods in its own way.
/// </para>
/// <para>A month goes in this order:</para>
/// <list type="number">
/// <item>At the start of every year after the first, every amount follows its indexation with the inflation of the year
/// before: the items of the cash flow, the reserve, the amounts of the rules and the goals, and the values of the
/// homes. In a taxed plan the tax year moves on with them.</item>
/// <item>The milestones are checked, in order. A <see cref="HomePurchase"/> that is reached pays its own funds from its
/// pots, takes out the mortgages of its home, and adds the home.</item>
/// <item>Every mortgage and every loan works out its payment of the month, due at its end.</item>
/// <item>The income comes in, with the net own income of the taxations when the cash flow asks for it, and the spending
/// goes out of cash, and so do the repayments of every <see cref="Repay"/>;
/// the payments of the mortgages and the loans are set aside. What cash can't pay, the
/// <see cref="PlanOptions.Withdrawals"/> refill, in order; anything still missing takes cash below zero.</item>
/// <item>Every <see cref="Save"/>, and in the first month of a year every <see cref="ContributeToPension"/>, takes its
/// turn, in order, from what cash holds above its reserve and from its pots to pay from.</item>
/// <item>Cash, every pot, every mortgage and every loan calculate the month, and in the last month of a year every
/// pension its year. The plan's money moves at the start of the month, so it earns, or misses, the month's interest; the
/// payments of the mortgages and the loans and the payouts of the pensions move at its end.</item>
/// <item>In a taxed plan, at the end of the last month of a year, cash pays, or gets back, what the plan's items change
/// in the year's income tax of each partner, the household's taxes on capital of its holdings minus its debts, and the
/// taxes on the gains the pots' withdrawals realized.</item>
/// </list>
/// <para>
/// The starting amount of a calculation is what cash holds at the start; every account starts with its own balance. The
/// adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a <see cref="PeriodInput"/> go to
/// cash: those at the start of a month come in before the rules, those at its end after them.
/// <see cref="PeriodInput.InterestRate"/> replaces the annual rate of cash for that month, and
/// <see cref="PeriodInput.InflationRate"/> the inflation; both are annual.
/// </para>
/// </remarks>
public sealed partial class PlanCalculator : IInterestEngine<PlanPeriodResult>
{
    private const string OptionsName = "options";

    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioPlanCalculator to calculate "
        + "all four.";

    /// <summary>
    /// The taxpayer of <see cref="PlanOptions.Taxation"/>, who holds a pension unless the partner does.
    /// </summary>
    private const int First = 0;

    /// <summary>The taxpayer of <see cref="PlanOptions.FiscalPartner"/>.</summary>
    private const int Partner = 1;

    /// <summary>What the path is asked for when a rate is a range: a position anywhere from 0 to 1.</summary>
    private static readonly Rate Positions = Rate.Range(0m, 1m);

    private readonly IRateSelector _rateSelector;
    private readonly Currency _currency;
    private readonly CompoundInterestCalculator _cash;
    private readonly PotAccount[] _pots;
    private readonly CompoundInterestCalculator[] _potEngines;
    private readonly PensionAccount[] _pensions;
    private readonly PensionCalculator[] _pensionEngines;
    private readonly int[] _pensionHolders;
    private readonly LoanAccount[] _loans;
    private readonly LoanCalculator[] _loanEngines;
    private readonly HomeSlot[] _homes;
    private readonly MortgageAccount[] _mortgages;
    private readonly MortgageCalculator[] _mortgageEngines;
    private readonly Milestone[] _milestones;
    private readonly Dictionary<Milestone, int> _milestoneIndexes;
    private readonly int[] _milestoneHomes;
    private readonly int[][] _milestonePots;
    private readonly AccountSlot[] _accounts;
    private readonly bool _rateIsRange;
    private readonly TaxSystem? _capitalTaxes;
    private readonly AssetClass? _cashClass;
    private readonly AssetClass?[] _potClasses;
    private readonly int _ownHome;
    private readonly bool[] _ownHomeMortgages;
    private readonly Item[] _items;
    private readonly Repayment[] _repayments;
    private readonly Saving[] _savings;
    private readonly Contributing[] _contributions;
    private readonly Turn[] _turns;
    private readonly int[] _withdrawals;

    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The plan.</param>
    /// <param name="rateSelector">
    /// Picks each month's inflation and the position of the rates. Leave <see langword="null"/> to accept fixed rates
    /// only, or pass a <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// In <paramref name="options"/>, the reserve, an amount of the cash flow, an amount or target of a
    /// <see cref="Save"/>, the yearly amount of a <see cref="ContributeToPension"/>, the amount of a <see cref="Goal"/>, the
    /// value or yearly cost share of a home, the costs share of a purchase, or the starting balance of a pension is
    /// negative; a real target, or the amount of its item, is not positive, or it takes fewer than one year; a share is not
    /// above 0 and at most 1; a down payment share is not from 0 to 1; a repayment or the principal of a mortgage or a loan
    /// is not positive; the options of a pot, a loan, a mortgage or a pension have a value out of range; a value of the
    /// taxation or of the partner's is out of range; or a taxed plan gives cash or a pot an asset class that isn't a
    /// defined value.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// In <paramref name="options"/>: the cash options, the cash flow, a list or an item in it is <see langword="null"/>;
    /// an item of the cash flow has no name, start or end, or has a real target and another indexation than inflation; an
    /// account, a home or a milestone has no name, or shares it with another of its kind; a pot, a loan, a mortgage or a
    /// pension has no options, makes contributions of its own, or has an inflation or a taxation of its own, a pot or a
    /// loan isn't monthly, the options of a loan are invalid (see <see cref="LoanCalculator"/>), or a mortgage has a home
    /// value of its own; a mortgage is one of the accounts, belongs to no home or to two, or a mortgage of a home owned
    /// from the start has no principal; the mortgages of a purchase don't leave exactly one to borrow the rest, borrow
    /// more than the price leaves, or a purchase without mortgages doesn't pay the whole price; there are two own homes,
    /// or a home is both owned and bought; a rule, a milestone, <see cref="Save.PaidFrom"/> or
    /// <see cref="PlanOptions.Withdrawals"/> names an account that isn't one of the accounts, or names one twice; a
    /// <see cref="Save"/> pays from the pot it saves into, or from pots without an amount or a target; a purchase with own
    /// funds has no pots to pay them from; a window or milestone waits for a milestone that isn't one of the milestones,
    /// or a milestone for one that isn't before it; the taxation is invalid (see <see cref="Taxation.Validate"/>), or two
    /// of its taxes on what an asset class holds apply in the same year, or two classes' differ in more than their deemed
    /// return in a year they both apply in; the plan has a fiscal partner but no taxation, the partner's taxation is invalid, or it has another system or start
    /// year than the plan's; a pension is held by a fiscal partner the plan doesn't have; the cash flow takes the net
    /// income of a taxation the plan doesn't have; a <see cref="ContributeToPension"/> without an
    /// amount has no taxation whose system has a deduction limit; or a rate is a range and no
    /// <paramref name="rateSelector"/> is given.
    /// </exception>
    public PlanCalculator(PlanOptions options, IRateSelector? rateSelector = null)
    {
        Validate(options, rateSelector);
        Options = options;
        _rateSelector = rateSelector ?? FixedRateSelector.Instance;

        // The engines take the rates the plan picks, always fixed, so they never draw rates of their own. In a taxed plan the
        // household's taxes on capital are one calculation a year, of every pot and cash with an asset class and every home
        // that isn't the own home, minus the debts; with a fiscal partner, of half of it for each partner. So a pot's
        // engine pays only the taxes on the gains its withdrawals realize, and cash's engine none, as moving money out of
        // cash isn't a sale.
        var capitalTaxation = options.Taxation is { } planTaxation && options.FiscalPartner is not null
            ? ForPartners(planTaxation)
            : options.Taxation;
        _capitalTaxes = capitalTaxation?.System;
        _cashClass = capitalTaxation is null ? null : options.Cash.AssetClass;
        _currency = options.Currency;
        _cash = new CompoundInterestCalculator(
            new CompoundInterestOptions
            {
                Period = Period.Month,
                AnnualInterestRate = options.Cash.AnnualInterestRate,
                Currency = options.Currency,
            },
            FixedRateSelector.Instance);
        _pots = [.. options.Accounts.OfType<PotAccount>()];
        _potClasses = Array.ConvertAll<PotAccount, AssetClass?>(
            _pots,
            pot => capitalTaxation is null ? null : pot.Options.AssetClass);
        _potEngines = Array.ConvertAll(_pots, pot => new CompoundInterestCalculator(
            capitalTaxation is not null && pot.Options.AssetClass is { } assetClass
                ? pot.Options with { Taxation = GainsTaxation(capitalTaxation, assetClass) }
                : pot.Options,
            FixedRateSelector.Instance));
        _pensions = [.. options.Accounts.OfType<PensionAccount>()];
        _pensionEngines = Array.ConvertAll(
            _pensions,
            pension => new PensionCalculator(pension.Options, FixedRateSelector.Instance));
        _pensionHolders = Array.ConvertAll(_pensions, pension => pension.HeldByPartner ? Partner : First);

        // A loan's engine checks the rest of its options; a range is placed by the plan, so the engine gets fixed rates.
        _loans = [.. options.Accounts.OfType<LoanAccount>()];
        _loanEngines = Array.ConvertAll(_loans, loan => new LoanCalculator(loan.Options, FixedRateSelector.Instance));

        // The homes owned from the start come first, then those bought, in the order of the milestones; their mortgages
        // follow in the same order.
        _milestones = [.. options.Milestones];
        _milestoneIndexes = new Dictionary<Milestone, int>();
        _milestoneHomes = new int[_milestones.Length];
        _milestonePots = new int[_milestones.Length][];
        List<HomeSlot> homes = [];
        List<MortgageAccount> mortgages = [];
        foreach (var home in options.Homes)
        {
            homes.Add(HomeSlot.Of(home, isBought: false, mortgages));
        }

        for (var index = 0; index < _milestones.Length; index++)
        {
            _milestoneIndexes[_milestones[index]] = index;
            _milestoneHomes[index] = -1;
            if (_milestones[index] is HomePurchase purchase)
            {
                _milestoneHomes[index] = homes.Count;
                homes.Add(HomeSlot.Of(purchase.Home, isBought: true, mortgages));
                _milestonePots[index] = [.. purchase.PaidFrom.Select(IndexOf)];
            }
            else
            {
                _milestonePots[index] = [.. ((Goal)_milestones[index]).Accounts.Select(IndexOf)];
            }
        }

        _homes = [.. homes];
        _mortgages = [.. mortgages];
        _mortgageEngines = Array.ConvertAll(
            _mortgages,
            mortgage => new MortgageCalculator(mortgage.Options, FixedRateSelector.Instance));

        // The own home, if there is one, and its mortgages count in the income tax.
        _ownHome = Array.FindIndex(_homes, slot => slot.Home.IsOwnHome);
        _ownHomeMortgages = new bool[_mortgages.Length];
        if (_ownHome >= 0)
        {
            foreach (var mortgage in _homes[_ownHome].Mortgages)
            {
                _ownHomeMortgages[mortgage] = true;
            }
        }

        // The results follow the order of the accounts, with the mortgages after them.
        _accounts =
        [
            .. options.Accounts.Select(account => account switch
            {
                PensionAccount pension => new AccountSlot(AccountKind.Pension, Array.IndexOf(_pensions, pension)),
                LoanAccount loan => new AccountSlot(AccountKind.Loan, Array.IndexOf(_loans, loan)),
                _ => new AccountSlot(AccountKind.Pot, IndexOf((PotAccount)account)),
            }),
            .. Enumerable.Range(0, _mortgages.Length).Select(index => new AccountSlot(AccountKind.Mortgage, index)),
        ];
        _rateIsRange = Array.Exists(_pots, pot => pot.Options.AnnualInterestRate.IsRange)
            || Array.Exists(_pensions, pension => pension.Options.AnnualInterestRate.IsRange)
            || Array.Exists(_loans, loan => loan.Options.AnnualInterestRate.IsRange)
            || Array.Exists(_mortgages, mortgage => mortgage.Options.FollowUpAnnualInterestRate is { IsRange: true });

        var cashFlow = options.CashFlow;
        List<Item> items = [.. cashFlow.Income.Select(item => Item.Of(item, ItemKind.Income))];
        if (cashFlow.Rent is { } rent)
        {
            items.Add(Item.Of(rent, ItemKind.Rent));
        }

        if (cashFlow.LivingCosts is { } livingCosts)
        {
            items.Add(Item.Of(livingCosts, ItemKind.Expense));
        }

        items.AddRange(cashFlow.OtherExpenses.Select(item => Item.Of(item, ItemKind.Expense)));
        _items = [.. items];

        // The repayments are paid with the spending; the savings and the contributions take their turns in order.
        _repayments = [.. options.Allocation.OfType<Repay>().Select(rule => new Repayment(rule, IndexOf(rule.Account)))];
        List<Saving> savings = [];
        List<Contributing> contributions = [];
        List<Turn> turns = [];
        foreach (var rule in options.Allocation)
        {
            if (rule is Save save)
            {
                var saving = new Saving(save, IndexOf(save.Account), [.. save.PaidFrom.Select(IndexOf)], savings.Count);
                savings.Add(saving);
                turns.Add(saving);
            }
            else if (rule is ContributeToPension contribute)
            {
                var contributing = new Contributing(
                    contribute,
                    Array.IndexOf(_pensions, contribute.Account),
                    [.. contribute.PaidFrom.Select(IndexOf)],
                    contributions.Count);
                contributions.Add(contributing);
                turns.Add(contributing);
            }
        }

        _savings = [.. savings];
        _contributions = [.. contributions];
        _turns = [.. turns];
        _withdrawals = [.. options.Withdrawals.Select(IndexOf)];
    }

    /// <summary>The plan.</summary>
    public PlanOptions Options { get; }

    /// <summary>The length of one period: always <see cref="Period.Month"/>, as incomes and spending are monthly.</summary>
    public Period Period => Period.Month;

    /// <inheritdoc />
    public PlanPeriodResult CalculateFinal(decimal startingAmount, int periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    public PlanPeriodResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    public IReadOnlyList<PlanPeriodResult> CalculatePeriods(decimal startingAmount, int periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    public IReadOnlyList<PlanPeriodResult> CalculatePeriods(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    public IInterestSimulation<PlanPeriodResult> StartSimulation(decimal startingAmount) =>
        new Simulation(this, startingAmount);

    /// <summary>The value at a position in a rate's range: the rate itself when it is fixed.</summary>
    private static decimal Place(Rate rate, decimal position) =>
        rate.IsRange ? rate.Minimum + (rate.Maximum - rate.Minimum) * position : rate.Minimum;

    private static Amount Deflate(decimal nominal, decimal priceIndex) => new(nominal, nominal / priceIndex);

    private static Amount Add(Amount first, Amount second) =>
        new(first.Nominal + second.Nominal, first.Real + second.Real);

    private static Amount Subtract(Amount first, Amount second) =>
        new(first.Nominal - second.Nominal, first.Real - second.Real);

    /// <summary>
    /// The taxation a pot's engine pays its taxes under: the household's, with only the taxes on the gains realized of its
    /// asset class, as the plan taxes what the household holds in one calculation.
    /// </summary>
    private static Taxation GainsTaxation(Taxation taxation, AssetClass assetClass)
    {
        static IReadOnlyList<CapitalTax> OnGains(IReadOnlyList<CapitalTax> rules) =>
            [.. rules.Where(rule => rule.Base == CapitalTaxBase.RealizedGain)];

        var system = taxation.System;
        return taxation with
        {
            System = assetClass switch
            {
                AssetClass.Savings => system with { Savings = OnGains(system.Savings) },
                AssetClass.Investments => system with { Investments = OnGains(system.Investments) },
                _ => system with { RealEstate = OnGains(system.RealEstate) },
            },
        };
    }

    /// <summary>
    /// The taxation the capital of fiscal partners is taxed under: the plan's, with every amount of the taxes on
    /// capital twice as high, the debt threshold too. That is the tax of half the capital and half the debts for each
    /// partner, with their own allowance and brackets, as every amount and every figure of a year scales with the capital;
    /// and as the rates rise with the amount, an equal split is the one that leaves the least tax.
    /// </summary>
    private static Taxation ForPartners(Taxation taxation)
    {
        static decimal Twice(decimal amount) => amount > decimal.MaxValue / 2m ? decimal.MaxValue : amount * 2m;

        static Brackets Wider(Brackets brackets) =>
            new(brackets.Select(bracket => bracket with { From = Twice(bracket.From) }));

        static IReadOnlyList<CapitalTax> Doubled(IReadOnlyList<CapitalTax> rules) =>
        [
            .. rules.Select(rule => rule with
            {
                Allowance = Twice(rule.Allowance),
                LossThreshold = Twice(rule.LossThreshold),
                DeemedReturn = Wider(rule.DeemedReturn),
                Brackets = Wider(rule.Brackets),
            }),
        ];

        var system = taxation.System;
        return taxation with
        {
            System = system with
            {
                Savings = Doubled(system.Savings),
                Investments = Doubled(system.Investments),
                RealEstate = Doubled(system.RealEstate),
                Debts = [.. system.Debts.Select(rule => rule with { Threshold = Twice(rule.Threshold) })],
            },
        };
    }

    /// <summary>The positive root of a positive value, by Newton's method in decimal.</summary>
    private static decimal Root(decimal value, int degree)
    {
        // Newton's method doubles the number of correct digits every step, so from a double's 15 digits it reaches
        // decimal's precision in two or three steps.
        var root = (decimal)Math.Pow((double)value, 1.0 / degree);
        for (var step = 0; step < 10; step++)
        {
            var next = ((degree - 1) * root + value / Power(root, degree - 1)) / degree;
            if (next == root)
            {
                break;
            }

            root = next;
        }

        return root;
    }

    /// <summary>Raises a value to a whole power of 0 or more by repeated squaring.</summary>
    private static decimal Power(decimal value, int exponent)
    {
        var result = 1m;
        for (var factor = value; exponent > 0; exponent >>= 1)
        {
            if ((exponent & 1) == 1)
            {
                result *= factor;
            }

            if (exponent > 1)
            {
                factor *= factor;
            }
        }

        return result;
    }

    /// <summary>The index of a pot among the plan's accounts; an equal copy of a pot finds it too.</summary>
    private int IndexOf(PotAccount pot) => Array.IndexOf(_pots, pot);

    /// <summary>The kind of an account, which says where its engine and its figures are.</summary>
    private enum AccountKind
    {
        Pot,
        Pension,
        Loan,
        Mortgage,
    }

    /// <summary>What an item of the cash flow is.</summary>
    private enum ItemKind
    {
        Income,
        Rent,
        Expense,
    }

    /// <summary>An account in the order of the results: its kind, and its index among the accounts of that kind.</summary>
    /// <param name="Kind">The kind of the account.</param>
    /// <param name="Index">Its index among the accounts of its kind.</param>
    private readonly record struct AccountSlot(AccountKind Kind, int Index);

    /// <summary>An item of the cash flow as the calculator runs it.</summary>
    /// <param name="Source">The item.</param>
    /// <param name="Kind">Whether it is income, rent or another expense.</param>
    /// <param name="Growth">The real rise at every raise towards a real target; 0 without one.</param>
    private sealed record Item(CashFlowItem Source, ItemKind Kind, decimal Growth)
    {
        public static Item Of(CashFlowItem source, ItemKind kind) =>
            new(
                source,
                kind,
                source.RealTarget is { } target ? Root(target.MonthlyAmount / source.MonthlyAmount, target.Years) - 1m : 0m);
    }

    /// <summary>A home as the calculator runs it.</summary>
    /// <param name="Home">The home.</param>
    /// <param name="IsBought">Whether a purchase buys it, rather than the household owning it from the start.</param>
    /// <param name="Mortgages">The indexes of its mortgages among the plan's mortgages.</param>
    private sealed record HomeSlot(Home Home, bool IsBought, int[] Mortgages)
    {
        /// <summary>The home, with its mortgages added to the plan's.</summary>
        public static HomeSlot Of(Home home, bool isBought, List<MortgageAccount> mortgages)
        {
            var indexes = new int[home.Mortgages.Count];
            for (var index = 0; index < indexes.Length; index++)
            {
                indexes[index] = mortgages.Count;
                mortgages.Add(home.Mortgages[index]);
            }

            return new HomeSlot(home, isBought, indexes);
        }
    }

    /// <summary>A <see cref="Repay"/> as the calculator runs it.</summary>
    /// <param name="Rule">The rule.</param>
    /// <param name="Pot">The index of the loan among the pots.</param>
    private sealed record Repayment(Repay Rule, int Pot);

    /// <summary>A rule that takes its turn among the others, in their order: a saving or a contribution.</summary>
    private abstract record Turn;

    /// <summary>A <see cref="Save"/> as the calculator runs it.</summary>
    /// <param name="Rule">The rule.</param>
    /// <param name="Pot">The index of the pot it saves into.</param>
    /// <param name="PaidFrom">The indexes of the pots it pays from, in order.</param>
    /// <param name="Index">Its index among the savings.</param>
    private sealed record Saving(Save Rule, int Pot, int[] PaidFrom, int Index) : Turn;

    /// <summary>A <see cref="ContributeToPension"/> as the calculator runs it.</summary>
    /// <param name="Rule">The rule.</param>
    /// <param name="Pension">The index of the pension it contributes to.</param>
    /// <param name="PaidFrom">The indexes of the pots it pays from, in order.</param>
    /// <param name="Index">Its index among the contributions.</param>
    private sealed record Contributing(ContributeToPension Rule, int Pension, int[] PaidFrom, int Index) : Turn;
}
