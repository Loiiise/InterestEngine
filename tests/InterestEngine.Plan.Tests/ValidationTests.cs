namespace InterestEngine.Plan.Tests;

// The plan is checked when the calculator is created. Every test changes one thing in a plan that has every part.
public class ValidationTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen", 0.01m, 1_000m);
    private static readonly PotAccount Investments = Plans.Pot("Beleggen", 0.05m, 2_000m);
    private static readonly PotAccount Loan = Plans.Pot("Autolening", 0.07m, -5_000m);
    private static readonly PotAccount Elsewhere = Plans.Pot("Elders");

    public static TheoryData<string> Places => ["income", "rent", "living costs", "other expense"];

    public static TheoryData<decimal> ZeroOrLess => [0m, -1m];

    public static TheoryData<int> FewerThanOneYear => [0, -1];

    public static TheoryData<decimal> SharesOutOfRange => [0m, -0.5m, 1.5m];

    public static TheoryData<decimal> OwnContributions => [100m, -100m];

    [Fact]
    public void Requires_options() => Should.Throw<ArgumentNullException>(() => new PlanCalculator(null!));

    [Fact]
    public void Accepts_a_plan_with_every_part() => Should.NotThrow(() => new PlanCalculator(Full()));

    [Fact]
    public void Rejects_null_cash_options() => Reject<ArgumentException>(Full() with { Cash = null! });

    [Fact]
    public void Rejects_a_negative_reserve() =>
        Reject<ArgumentOutOfRangeException>(Full() with { Cash = new CashOptions { Reserve = -1m } });

    [Fact]
    public void Rejects_a_null_cash_flow() => Reject<ArgumentException>(Full() with { CashFlow = null! });

    [Fact]
    public void Rejects_null_incomes() =>
        Reject<ArgumentException>(Full() with { CashFlow = Full().CashFlow with { Income = null! } });

    [Fact]
    public void Rejects_a_null_income() =>
        Reject<ArgumentException>(Full() with { CashFlow = Full().CashFlow with { Income = [Item(), null!] } });

    [Fact]
    public void Rejects_null_other_expenses() =>
        Reject<ArgumentException>(Full() with { CashFlow = Full().CashFlow with { OtherExpenses = null! } });

    [Fact]
    public void Rejects_a_null_other_expense() =>
        Reject<ArgumentException>(Full() with { CashFlow = Full().CashFlow with { OtherExpenses = [Item(), null!] } });

    [Fact]
    public void Accepts_a_cash_flow_without_rent_or_living_costs() =>
        Should.NotThrow(() => new PlanCalculator(
            Full() with { CashFlow = Full().CashFlow with { Rent = null, LivingCosts = null } }));

    [Theory]
    [MemberData(nameof(Places))]
    public void Rejects_an_item_without_a_name(string place) =>
        Reject<ArgumentException>(WithItem(place, Item() with { Name = null! }));

    [Theory]
    [MemberData(nameof(Places))]
    public void Rejects_an_item_with_an_empty_name(string place) =>
        Reject<ArgumentException>(WithItem(place, Item() with { Name = "" }));

    [Theory]
    [MemberData(nameof(Places))]
    public void Rejects_an_item_with_a_negative_amount(string place) =>
        Reject<ArgumentOutOfRangeException>(WithItem(place, Item() with { MonthlyAmount = -1m }));

    [Theory]
    [MemberData(nameof(Places))]
    public void Accepts_an_item_of_0(string place) =>
        Should.NotThrow(() => new PlanCalculator(WithItem(place, Item() with { MonthlyAmount = 0m })));

    [Theory]
    [MemberData(nameof(Places))]
    public void Rejects_an_item_without_a_start(string place) =>
        Reject<ArgumentException>(WithItem(place, Item() with { From = null! }));

    [Theory]
    [MemberData(nameof(Places))]
    public void Rejects_an_item_without_an_end(string place) =>
        Reject<ArgumentException>(WithItem(place, Item() with { Until = null! }));

    [Theory]
    [MemberData(nameof(ZeroOrLess))]
    public void Rejects_a_real_target_that_is_not_positive(decimal amount) =>
        Reject<ArgumentOutOfRangeException>(WithItem(
            "income",
            Item() with { RealTarget = new RealTarget { MonthlyAmount = amount, Years = 5 } }));

    [Theory]
    [MemberData(nameof(FewerThanOneYear))]
    public void Rejects_a_real_target_in_fewer_than_one_year(int years) =>
        Reject<ArgumentOutOfRangeException>(WithItem(
            "income",
            Item() with { RealTarget = new RealTarget { MonthlyAmount = 4_000m, Years = years } }));

    [Theory]
    [MemberData(nameof(ZeroOrLess))]
    public void Rejects_a_real_target_for_an_item_that_is_not_positive(decimal amount) =>
        Reject<ArgumentOutOfRangeException>(WithItem(
            "income",
            Item() with { MonthlyAmount = amount, RealTarget = new RealTarget { MonthlyAmount = 4_000m, Years = 5 } }));

    [Fact]
    public void Rejects_a_real_target_with_an_indexation_other_than_inflation() =>
        Reject<ArgumentException>(WithItem(
            "income",
            Item() with
            {
                Indexation = Indexation.None,
                RealTarget = new RealTarget { MonthlyAmount = 4_000m, Years = 5 },
            }));

    [Theory]
    [MemberData(nameof(Places))]
    public void Accepts_a_real_target_for_every_item(string place) =>
        Should.NotThrow(() => new PlanCalculator(WithItem(
            place,
            Item() with { RealTarget = new RealTarget { MonthlyAmount = 500m, Years = 3 } })));

    [Fact]
    public void Rejects_null_accounts() => Reject<ArgumentException>(Full() with { Accounts = null! });

    [Fact]
    public void Rejects_a_null_account() =>
        Reject<ArgumentException>(Full() with { Accounts = [Savings, Investments, Loan, null!] });

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Rejects_an_account_without_a_name(string? name) =>
        Reject<ArgumentException>(Full() with { Accounts = [Savings, Investments, Loan, Elsewhere with { Name = name! }] });

    [Fact]
    public void Rejects_two_accounts_with_the_same_name() =>
        Reject<ArgumentException>(Full() with
        {
            Accounts = [Savings, Investments, Loan, Elsewhere with { Name = Savings.Name }],
        });

    [Fact]
    public void Rejects_a_pot_without_options() => RejectPot<ArgumentException>(Elsewhere with { Options = null! });

    [Fact]
    public void Rejects_a_yearly_pot() =>
        RejectPot<ArgumentException>(Elsewhere with { Options = Elsewhere.Options with { Period = Period.Year } });

    [Theory]
    [MemberData(nameof(OwnContributions))]
    public void Rejects_a_pot_with_a_contribution_of_its_own(decimal contribution) =>
        RejectPot<ArgumentException>(Elsewhere with { Options = Elsewhere.Options with { Contribution = contribution } });

    [Fact]
    public void Rejects_a_pot_with_a_contribution_increase_of_its_own() =>
        RejectPot<ArgumentException>(Elsewhere with
        {
            Options = Elsewhere.Options with { AnnualContributionIncrease = 0.02m },
        });

    [Fact]
    public void Rejects_a_pot_with_a_contribution_inflation_linkage_of_its_own() =>
        RejectPot<ArgumentException>(Elsewhere with
        {
            Options = Elsewhere.Options with { ContributionInflationLinkage = 1m },
        });

    [Fact]
    public void Rejects_a_pot_with_an_inflation_of_its_own() =>
        RejectPot<ArgumentException>(Elsewhere with
        {
            Options = Elsewhere.Options with { AnnualInflationRate = Rate.Fixed(0.02m) },
        });

    [Fact]
    public void Rejects_a_taxed_pot() =>
        RejectPot<ArgumentException>(Elsewhere with
        {
            Options = Elsewhere.Options with
            {
                Taxation = new Taxation { System = new TaxSystem(), StartYear = 2026 },
                AssetClass = AssetClass.Savings,
            },
        });

    [Fact]
    public void Rejects_a_pot_with_an_undefined_interest_rate_convention() =>
        RejectPot<ArgumentOutOfRangeException>(Elsewhere with
        {
            Options = Elsewhere.Options with { InterestRateConvention = (AnnualRateConvention)42 },
        });

    [Fact]
    public void Accepts_a_pot_with_any_contribution_timing() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Accounts =
            [
                Savings,
                Investments,
                Loan,
                Elsewhere with { Options = Elsewhere.Options with { ContributionTiming = ContributionTiming.End } },
            ],
        }));

    [Fact]
    public void Rejects_null_rules() => Reject<ArgumentException>(Full() with { Allocation = null! });

    [Fact]
    public void Rejects_a_null_rule() => Reject<ArgumentException>(WithRule(null!));

    [Fact]
    public void Rejects_a_rule_without_a_start() =>
        Reject<ArgumentException>(WithRule(new Save { Account = Savings, From = null! }));

    [Fact]
    public void Rejects_a_rule_without_an_end() =>
        Reject<ArgumentException>(WithRule(new Repay { Account = Loan, MonthlyAmount = 100m, Until = null! }));

    [Fact]
    public void Rejects_saving_without_a_pot() => Reject<ArgumentException>(WithRule(new Save { Account = null! }));

    [Fact]
    public void Rejects_saving_into_a_pot_that_is_not_in_the_plan() =>
        Reject<ArgumentException>(WithRule(new Save { Account = Elsewhere }));

    [Fact]
    public void Accepts_saving_into_a_copy_of_a_pot_in_the_plan() =>
        Should.NotThrow(() => new PlanCalculator(WithRule(new Save { Account = Savings with { } })));

    [Theory]
    [MemberData(nameof(SharesOutOfRange))]
    public void Rejects_a_share_that_is_not_above_0_and_at_most_1(decimal share) =>
        Reject<ArgumentOutOfRangeException>(WithRule(new Save { Account = Savings, Share = share }));

    [Fact]
    public void Rejects_a_negative_amount_to_save() =>
        Reject<ArgumentOutOfRangeException>(WithRule(new Save { Account = Savings, MonthlyAmount = -1m }));

    [Fact]
    public void Rejects_a_negative_target() =>
        Reject<ArgumentOutOfRangeException>(WithRule(new Save { Account = Savings, Target = -1m }));

    [Fact]
    public void Accepts_a_target_of_0_to_pay_off_a_loan() =>
        Should.NotThrow(() => new PlanCalculator(WithRule(new Save { Account = Loan, Target = 0m })));

    [Fact]
    public void Rejects_null_pots_to_pay_from() =>
        Reject<ArgumentException>(WithRule(new Save { Account = Investments, MonthlyAmount = 100m, PaidFrom = null! }));

    [Fact]
    public void Rejects_a_null_pot_to_pay_from() =>
        Reject<ArgumentException>(WithRule(new Save
        {
            Account = Investments,
            MonthlyAmount = 100m,
            PaidFrom = [Savings, null!],
        }));

    [Fact]
    public void Rejects_paying_from_a_pot_that_is_not_in_the_plan() =>
        Reject<ArgumentException>(WithRule(new Save { Account = Investments, MonthlyAmount = 100m, PaidFrom = [Elsewhere] }));

    [Fact]
    public void Rejects_paying_from_the_pot_saved_into() =>
        Reject<ArgumentException>(WithRule(new Save
        {
            Account = Investments,
            MonthlyAmount = 100m,
            PaidFrom = [Savings, Investments],
        }));

    [Fact]
    public void Rejects_paying_from_a_pot_twice() =>
        Reject<ArgumentException>(WithRule(new Save
        {
            Account = Investments,
            MonthlyAmount = 100m,
            PaidFrom = [Savings, Savings],
        }));

    [Fact]
    public void Rejects_paying_from_pots_without_an_amount_or_a_target() =>
        Reject<ArgumentException>(WithRule(new Save { Account = Investments, PaidFrom = [Savings] }));

    [Fact]
    public void Accepts_paying_from_pots_up_to_a_target() =>
        Should.NotThrow(() => new PlanCalculator(WithRule(new Save
        {
            Account = Investments,
            Target = 10_000m,
            PaidFrom = [Savings],
        })));

    [Fact]
    public void Rejects_repaying_without_a_loan() =>
        Reject<ArgumentException>(WithRule(new Repay { Account = null!, MonthlyAmount = 100m }));

    [Fact]
    public void Rejects_repaying_a_pot_that_is_not_in_the_plan() =>
        Reject<ArgumentException>(WithRule(new Repay { Account = Elsewhere, MonthlyAmount = 100m }));

    [Theory]
    [MemberData(nameof(ZeroOrLess))]
    public void Rejects_a_repayment_that_is_not_positive(decimal amount) =>
        Reject<ArgumentOutOfRangeException>(WithRule(new Repay { Account = Loan, MonthlyAmount = amount }));

    [Fact]
    public void Rejects_null_withdrawals() => Reject<ArgumentException>(Full() with { Withdrawals = null! });

    [Fact]
    public void Rejects_a_null_withdrawal() =>
        Reject<ArgumentException>(Full() with { Withdrawals = [Savings, null!] });

    [Fact]
    public void Rejects_withdrawing_from_a_pot_that_is_not_in_the_plan() =>
        Reject<ArgumentException>(Full() with { Withdrawals = [Savings, Elsewhere] });

    [Fact]
    public void Rejects_withdrawing_from_a_pot_twice() =>
        Reject<ArgumentException>(Full() with { Withdrawals = [Savings, Investments, Savings] });

    [Fact]
    public void Rejects_a_ranged_cash_rate_without_a_rate_selector() =>
        Reject<ArgumentException>(Full() with
        {
            Cash = new CashOptions { AnnualInterestRate = Rate.Range(0m, 0.02m) },
        });

    [Fact]
    public void Rejects_a_ranged_rate_of_a_pot_without_a_rate_selector() =>
        Reject<ArgumentException>(Full() with
        {
            Accounts = [Savings, Investments, Loan, Plans.Pot("Aandelen", Rate.Range(-0.1m, 0.2m))],
        });

    [Fact]
    public void Rejects_a_ranged_inflation_without_a_rate_selector() =>
        Reject<ArgumentException>(Full() with { AnnualInflationRate = Rate.Range(0.01m, 0.03m) });

    [Fact]
    public void Accepts_ranges_with_a_rate_selector() =>
        Should.NotThrow(() => new PlanCalculator(
            Full() with
            {
                AnnualInflationRate = Rate.Range(0.01m, 0.03m),
                Cash = new CashOptions { AnnualInterestRate = Rate.Range(0m, 0.02m) },
                Accounts = [Savings, Investments, Loan, Plans.Pot("Aandelen", Rate.Range(-0.1m, 0.2m))],
            },
            new ScenarioRateSelector(Scenario.Average)));

    [Fact]
    public void Next_rejects_a_ranged_rate_without_a_rate_selector()
    {
        var simulation = new PlanCalculator(Full()).StartSimulation(0m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InterestRate = Rate.Range(0m, 0.02m) }));
    }

    [Fact]
    public void The_scenario_calculator_checks_the_plan_too() =>
        Should.Throw<ArgumentException>(() => new ScenarioPlanCalculator(Full() with { Accounts = null! }));

    /// <summary>A plan with every part, which is valid.</summary>
    private static PlanOptions Full() => new()
    {
        AnnualInflationRate = Rate.Fixed(0.02m),
        Cash = new CashOptions { AnnualInterestRate = Rate.Fixed(0.01m), Reserve = 1_000m },
        CashFlow = new CashFlow
        {
            Income = [Item()],
            Rent = Item(),
            LivingCosts = Item(),
            OtherExpenses = [Item()],
        },
        Accounts = [Savings, Investments, Loan],
        Allocation =
        [
            new Repay { Account = Loan, MonthlyAmount = 100m },
            new Save { Account = Savings, Target = 5_000m },
            new Save { Account = Investments, MonthlyAmount = 200m, PaidFrom = [Savings] },
        ],
        Withdrawals = [Savings, Investments],
    };

    private static CashFlowItem Item() => new() { Name = "Post", MonthlyAmount = 100m };

    /// <summary>The full plan with one item of its cash flow replaced.</summary>
    private static PlanOptions WithItem(string place, CashFlowItem item)
    {
        var options = Full();
        return options with
        {
            CashFlow = place switch
            {
                "income" => options.CashFlow with { Income = [item] },
                "rent" => options.CashFlow with { Rent = item },
                "living costs" => options.CashFlow with { LivingCosts = item },
                _ => options.CashFlow with { OtherExpenses = [item] },
            },
        };
    }

    /// <summary>The full plan with one more rule.</summary>
    private static PlanOptions WithRule(AllocationRule rule) => Full() with { Allocation = [.. Full().Allocation, rule] };

    /// <summary>Checks that the full plan with one more pot is rejected.</summary>
    private static void RejectPot<TException>(PotAccount pot)
        where TException : Exception =>
        Reject<TException>(Full() with { Accounts = [Savings, Investments, Loan, pot] });

    private static void Reject<TException>(PlanOptions options)
        where TException : Exception =>
        Should.Throw<TException>(() => new PlanCalculator(options));
}
