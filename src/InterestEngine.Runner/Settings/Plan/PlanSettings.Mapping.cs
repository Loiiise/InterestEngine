using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Pension;
using InterestEngine.Plan;
using InterestEngine.Tax;

namespace InterestEngine.Runner;

public sealed partial class PlanSettings
{
    /// <summary>
    /// The engine's options, with the engine object of every account and milestone by id. A debt becomes a pot below zero
    /// and a repayment rule, which comes before the choices. Every account calculates monthly in the plan's currency and
    /// leaves inflation, taxes and deposits to the plan; a moment's calendar year and month become a plan month.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// An id doesn't resolve, or a setting breaks a rule; <see cref="Check"/> reports both first.
    /// </exception>
    public PlanMapping Map() => new Mapper(this).Map();

    /// <summary>The engine's options: <see cref="Map"/>'s.</summary>
    /// <exception cref="ArgumentException">
    /// An id doesn't resolve, or a setting breaks a rule; <see cref="Check"/> reports both first.
    /// </exception>
    public PlanOptions ToOptions() => Map().Options;

    /// <summary>
    /// Builds the engine's objects in the order they can refer to each other: the accounts, the homes, the milestones (each
    /// may wait for one before it), and then the cash flow, the rules and the withdrawals, which refer to all of them.
    /// </summary>
    private sealed class Mapper(PlanSettings plan)
    {
        // One system for both taxpayers: the plan checks that a fiscal partner is taxed under the first taxpayer's.
        private TaxSystem? _taxSystem;

        private readonly Dictionary<string, PlanAccount> _accounts = new(StringComparer.Ordinal);
        private readonly Dictionary<string, PotAccount> _pots = new(StringComparer.Ordinal);
        private readonly Dictionary<string, PensionAccount> _pensions = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Milestone> _milestones = new(StringComparer.Ordinal);

        public PlanMapping Map()
        {
            var accounts = new List<PlanAccount>();
            var repayments = new List<AllocationRule>();
            foreach (var account in plan.Accounts)
            {
                var mapped = MapAccount(account);
                if (!_accounts.TryAdd(account.Id, mapped))
                {
                    throw new ArgumentException($"Two accounts have the id \"{account.Id}\".");
                }

                accounts.Add(mapped);
                switch (account)
                {
                    case PotSetting:
                        _pots.Add(account.Id, (PotAccount)mapped);
                        break;
                    case PensionAccountSetting:
                        _pensions.Add(account.Id, (PensionAccount)mapped);
                        break;
                    case DebtSetting debt:
                        // A debt has no payment of its own: its repayment is a commitment, paid with the spending.
                        repayments.Add(new Repay
                        {
                            Account = (PotAccount)mapped,
                            MonthlyAmount = debt.MonthlyRepayment,
                            Indexation = debt.RepaymentGrowth.ToIndexation(),
                        });
                        break;
                }
            }

            var homes = plan.Homes.Select(MapHome).ToArray();
            var milestones = new List<Milestone>();
            foreach (var milestone in plan.Milestones)
            {
                // Only the milestones before it are known yet, so it can only wait for one of them.
                var mapped = MapMilestone(milestone);
                if (!_milestones.TryAdd(milestone.Id, mapped))
                {
                    throw new ArgumentException($"Two milestones have the id \"{milestone.Id}\".");
                }

                milestones.Add(mapped);
            }

            var options = new PlanOptions
            {
                AnnualInflationRate = plan.Inflation.ToRate(),
                Cash = new CashOptions
                {
                    AnnualInterestRate = plan.Cash.InterestRate.ToRate(),
                    Reserve = plan.Cash.Reserve,
                    ReserveIndexation = plan.Cash.ReserveGrowth.ToIndexation(),
                    AssetClass = plan.Cash.AssetClass,
                },
                CashFlow = new CashFlow
                {
                    Income = [.. plan.Incomes.Select(MapItem)],
                    Rent = plan.Rent is { } rent ? MapItem(rent) : null,
                    LivingCosts = plan.LivingCosts is { } livingCosts ? MapItem(livingCosts) : null,
                    OtherExpenses = [.. plan.OtherExpenses.Select(MapItem)],
                    NetIncomeFromTaxation = plan.NetIncomeFromTaxation,
                },
                Accounts = accounts,
                Homes = homes,
                Milestones = milestones,
                Allocation = [.. repayments, .. plan.Rules.Select(MapRule)],
                Withdrawals = [.. plan.Withdrawals.Select(PotById)],
                Taxation = MapTaxpayer(plan.You),
                FiscalPartner = MapTaxpayer(plan.Partner),
                Currency = plan.Currency,
            };

            return new PlanMapping { Options = options, Accounts = _accounts, Milestones = _milestones };
        }

        private PlanAccount MapAccount(AccountSetting account) => account switch
        {
            PotSetting pot => MapPot(pot.Name, pot.Return, pot.AssetClass, pot.StartingBalance),

            // Without an asset class, a pot below zero counts as a debt in box 3.
            DebtSetting debt => MapPot(debt.Name, debt.InterestRate, assetClass: null, -debt.Owed),
            LoanAccountSetting loan => MapLoan(loan),
            PensionAccountSetting pension => MapPension(pension),
            _ => throw new ArgumentException($"The account \"{account.Name}\" is of a kind the plan doesn't know."),
        };

        private PotAccount MapPot(string name, RateSetting rate, AssetClass? assetClass, decimal startingBalance) => new()
        {
            Name = name,
            Options = new CompoundInterestOptions
            {
                Period = Period.Month,
                AnnualInterestRate = rate.ToRate(),
                AssetClass = assetClass,
                Currency = plan.Currency,
            },
            StartingBalance = startingBalance,
        };

        private LoanAccount MapLoan(LoanAccountSetting loan)
        {
            var fixedPayment = loan.RepaymentType == LoanRepaymentType.FixedPayment;
            return new LoanAccount
            {
                Name = loan.Name,
                Principal = loan.Principal,
                Options = new LoanOptions
                {
                    Period = Period.Month,
                    AnnualInterestRate = loan.InterestRate.ToRate(),
                    InterestRateConvention = loan.RateConvention,
                    RepaymentType = loan.RepaymentType,
                    TermInPeriods = fixedPayment ? null : loan.TermInMonths,
                    Payment = fixedPayment ? loan.Payment : null,
                    Currency = plan.Currency,
                },
            };
        }

        private PensionAccount MapPension(PensionAccountSetting pension) => new()
        {
            Name = pension.Name,
            StartingBalance = pension.StartingBalance,

            // Only the taxes tell the partners apart, so an untaxed plan has no partner to hold it.
            HeldByPartner = pension.HeldByPartner && plan.Taxed,
            Options = new PensionOptions
            {
                AnnualInterestRate = pension.Return.ToRate(),
                AccumulationYears = pension.AccumulationYears,
                PayoutYears = pension.PayoutYears,
                Currency = plan.Currency,
            },
        };

        private Home MapHome(HomeSetting home) => new()
        {
            Name = home.Name,
            Value = home.Value,
            ValueIndexation = home.ValueGrowth.ToIndexation(),
            IsOwnHome = home.IsOwnHome,
            YearlyCostShare = home.YearlyCostShare,
            Mortgages = [.. home.Mortgages.Select(MapMortgage)],
        };

        private MortgageAccount MapMortgage(MortgageSetting mortgage) => new()
        {
            Name = mortgage.Name,
            Principal = mortgage.Principal,
            Options = new MortgageOptions
            {
                RepaymentType = mortgage.RepaymentType,
                AnnualInterestRate = mortgage.InterestRate,
                TermInMonths = mortgage.TermYears * 12,
                FixedRatePeriodInMonths = mortgage.FixedRateMonths,
                FollowUpAnnualInterestRate = mortgage.FollowUpRate?.ToRate(),
                InterestDeductionMonths = mortgage.InterestDeductionMonths,
                AdditionalParts = [.. mortgage.AdditionalParts.Select(part => part.ToPart())],
                InterestRateConvention = mortgage.RateConvention,
                Currency = plan.Currency,
            },
        };

        private Milestone MapMilestone(MilestoneSetting milestone) => milestone switch
        {
            GoalSetting goal => new Goal
            {
                Name = goal.Name,
                NotBefore = MapMoment(goal.NotBefore),
                Accounts = [.. goal.AccountIds.Select(PotById)],
                Amount = goal.Amount,
                AmountIndexation = goal.AmountGrowth.ToIndexation(),
            },
            PurchaseSetting purchase => new HomePurchase
            {
                Name = purchase.Name,
                NotBefore = MapMoment(purchase.NotBefore),
                Home = MapHome(purchase.Home),
                DownPaymentShare = purchase.DownPaymentShare,
                CostsShare = purchase.CostsShare,
                PaidFrom = [.. purchase.PaidFromIds.Select(PotById)],
            },
            _ => throw new ArgumentException($"The milestone \"{milestone.Name}\" is of a kind the plan doesn't know."),
        };

        private CashFlowItem MapItem(CashFlowSetting item) => new()
        {
            Name = item.Name,
            MonthlyAmount = item.MonthlyAmount,
            Indexation = item.Growth.ToIndexation(),
            RealTarget = item.RealTarget is { } target
                ? new RealTarget { MonthlyAmount = target.MonthlyAmount, Years = target.Years }
                : null,
            From = MapMoment(item.From),
            Until = MapMoment(item.Until),
        };

        private AllocationRule MapRule(RuleSetting rule) => rule switch
        {
            SaveSetting save => new Save
            {
                Account = PotById(save.AccountId),
                Share = save.Share,
                MonthlyAmount = save.MonthlyAmount,
                Target = save.Target,
                AmountsIndexation = save.AmountsGrowth.ToIndexation(),
                PaidFrom = [.. save.PaidFromIds.Select(PotById)],
                From = MapMoment(save.From),
                Until = MapMoment(save.Until),
            },
            ContributeSetting contribution => new ContributeToPension
            {
                Account = PensionById(contribution.PensionId),
                YearlyAmount = contribution.YearlyAmount,
                AmountIndexation = contribution.AmountGrowth.ToIndexation(),
                PaidFrom = [.. contribution.PaidFromIds.Select(PotById)],
                From = MapMoment(contribution.From),
                Until = MapMoment(contribution.Until),
            },
            _ => throw new ArgumentException("A rule is of a kind the plan doesn't know."),
        };

        /// <summary>The engine's moment: a calendar year and month become a month of the plan, counted from month 1.</summary>
        private Moment MapMoment(MomentSetting moment) => moment.Kind switch
        {
            MomentKind.Start => Moment.Start,
            MomentKind.Month => Moment.Month(((moment.Year - plan.StartYear) * 12) + moment.Month),
            MomentKind.Year => Moment.Year(moment.Year - plan.StartYear + 1),
            MomentKind.Milestone => Moment.At(MilestoneById(moment.MilestoneId)),
            MomentKind.Never => Moment.Never,
            _ => throw new ArgumentOutOfRangeException(nameof(moment), moment.Kind, "The moment is not a defined value."),
        };

        /// <summary>A taxpayer's taxation, under the plan's system and from its start year; none in an untaxed plan.</summary>
        private Taxation? MapTaxpayer(TaxpayerSetting? taxpayer) =>
            plan.Taxed && taxpayer is not null
                ? new Taxation
                {
                    System = _taxSystem ??= plan.TaxRules.ToTaxSystem(),
                    StartYear = plan.StartYear,
                    Income = [.. taxpayer.Incomes.Select(income => income.ToIncome(plan.Currency))],
                    StatePensionYear = taxpayer.StatePensionYear,
                    PensionAccrual = taxpayer.PensionAccrual,
                }
                : null;

        private PotAccount PotById(string id) =>
            _pots.TryGetValue(id, out var pot) ? pot : throw new ArgumentException($"No pot has the id \"{id}\".");

        private PensionAccount PensionById(string id) =>
            _pensions.TryGetValue(id, out var pension)
                ? pension
                : throw new ArgumentException($"No pension has the id \"{id}\".");

        private Milestone MilestoneById(string? id) =>
            id is not null && _milestones.TryGetValue(id, out var milestone)
                ? milestone
                : throw new ArgumentException($"No milestone it may wait for has the id \"{id}\".");
    }
}
