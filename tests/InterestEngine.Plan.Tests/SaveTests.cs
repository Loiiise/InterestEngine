namespace InterestEngine.Plan.Tests;

// Every Save takes its turn, in order, from what cash holds above its reserve once the spending is paid. Every deposit
// is made at the start of the month. The pots earn 0 % unless a test says otherwise.
public class SaveTests
{
    private static readonly PotAccount A = Plans.Pot("A");
    private static readonly PotAccount B = Plans.Pot("B");

    [Fact]
    public void Saves_everything_cash_holds()
    {
        var results = Run(Options(1_000m, new Save { Account = A }), startingAmount: 500m, months: 2);

        results[0].Accounts[A].Deposits.ShouldBe(new Amount(1_500m, 1_500m));
        results[0].Cash.ClosingBalance.Nominal.ShouldBe(0m);
        results[1].Accounts[A].Deposits.Nominal.ShouldBe(1_000m);
        results[1].Accounts[A].ClosingBalance.Nominal.ShouldBe(2_500m);
    }

    [Fact]
    public void A_deposit_is_made_at_the_start_of_the_month()
    {
        var pot = Plans.Pot("Sparen", Plans.OnePercentAMonth);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(1_000m),
            Accounts = [pot],
            Allocation = [new Save { Account = pot }],
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Accounts[pot].Interest.Nominal.ShouldBe(10m);
        result.Accounts[pot].ClosingBalance.Nominal.ShouldBe(1_010m);
    }

    [Fact]
    public void Spending_is_paid_before_anything_is_saved()
    {
        var options = Options(3_000m, new Save { Account = A }) with
        {
            CashFlow = Plans.Income(3_000m) with { LivingCosts = Plans.Item("Levensonderhoud", 2_000m) },
        };

        new PlanCalculator(options).CalculateFinal(0m, 1).Accounts[A].Deposits.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void Cash_keeps_its_reserve()
    {
        var options = Options(1_000m, new Save { Account = A }) with
        {
            Cash = new CashOptions { Reserve = 2_000m },
        };

        var results = Run(options, startingAmount: 500m, months: 3);

        results.Select(result => result.Accounts[A].Deposits.Nominal).ShouldBe([0m, 500m, 1_000m]);
        results.Select(result => result.Cash.ClosingBalance.Nominal).ShouldBe([1_500m, 2_000m, 2_000m]);
    }

    [Fact]
    public void The_reserve_follows_inflation_unless_set()
    {
        var options = Options(200m, new Save { Account = A }) with
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Cash = new CashOptions { Reserve = 1_000m },
        };

        var results = Run(options, startingAmount: 2_000m, months: 13);

        results[0].Accounts[A].Deposits.Nominal.ShouldBe(1_200m);
        results[11].Accounts[A].Deposits.Nominal.ShouldBe(200m);
        results[12].Accounts[A].Deposits.Nominal.ShouldBe(73.174969868030279338799m);
        results[12].Cash.ClosingBalance.Nominal.ShouldBe(1_126.825030131969720661201m);
    }

    [Fact]
    public void The_reserve_follows_its_own_indexation()
    {
        var options = Options(200m, new Save { Account = A }) with
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Cash = new CashOptions { Reserve = 1_000m, ReserveIndexation = Indexation.None },
        };

        Run(options, startingAmount: 2_000m, months: 13)[12].Accounts[A].Deposits.Nominal.ShouldBe(200m);
    }

    [Fact]
    public void A_share_saves_part_of_what_is_left_and_the_next_rule_takes_from_the_rest()
    {
        var results = Run(Options(1_000m, new Save { Account = A, Share = 0.3m }, new Save { Account = B }));

        results[0].Accounts[A].Deposits.Nominal.ShouldBe(300m);
        results[0].Accounts[B].Deposits.Nominal.ShouldBe(700m);
    }

    [Fact]
    public void Every_share_is_of_what_is_left_when_the_rule_takes_its_turn()
    {
        var results = Run(Options(1_000m, new Save { Account = A, Share = 0.5m }, new Save { Account = B, Share = 0.5m }));

        results[0].Accounts[A].Deposits.Nominal.ShouldBe(500m);
        results[0].Accounts[B].Deposits.Nominal.ShouldBe(250m);
        results[0].Cash.ClosingBalance.Nominal.ShouldBe(250m);
    }

    [Fact]
    public void A_monthly_amount_caps_the_deposit()
    {
        var results = Run(Options(1_000m, new Save { Account = A, MonthlyAmount = 400m }, new Save { Account = B }));

        results[0].Accounts[A].Deposits.Nominal.ShouldBe(400m);
        results[0].Accounts[B].Deposits.Nominal.ShouldBe(600m);
    }

    [Fact]
    public void A_monthly_amount_takes_what_there_is_when_cash_falls_short() =>
        Run(Options(300m, new Save { Account = A, MonthlyAmount = 400m }))[0].Accounts[A].Deposits.Nominal.ShouldBe(300m);

    [Fact]
    public void The_rules_take_their_turns_in_order()
    {
        var results = Run(Options(
            500m,
            new Save { Account = A, MonthlyAmount = 300m },
            new Save { Account = B, MonthlyAmount = 300m }));

        results[0].Accounts[A].Deposits.Nominal.ShouldBe(300m);
        results[0].Accounts[B].Deposits.Nominal.ShouldBe(200m);
    }

    [Fact]
    public void What_no_rule_takes_stays_in_cash()
    {
        var results = Run(Options(1_000m, new Save { Account = A, MonthlyAmount = 300m }), months: 2);

        results[0].Cash.ClosingBalance.Nominal.ShouldBe(700m);
        results[1].Cash.ClosingBalance.Nominal.ShouldBe(1_400m);
    }

    [Fact]
    public void A_monthly_amount_follows_inflation_unless_set()
    {
        var options = Options(1_000m, new Save { Account = A, MonthlyAmount = 400m }, new Save { Account = B }) with
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
        };

        var result = Run(options, months: 13)[12];

        result.Accounts[A].Deposits.Nominal.ShouldBe(450.7300120527878882644804m);
        result.Accounts[B].Deposits.Nominal.ShouldBe(549.2699879472121117355196m);
    }

    [Fact]
    public void A_monthly_amount_follows_its_own_indexation()
    {
        var options = Options(
            1_000m,
            new Save { Account = A, MonthlyAmount = 400m, AmountsIndexation = new Indexation { AnnualIncrease = 0.1m } });

        Run(options, months: 13)[12].Accounts[A].Deposits.Nominal.ShouldBe(440m);
    }

    [Fact]
    public void A_target_stops_saving_once_the_pot_holds_it()
    {
        var results = Run(Options(1_000m, new Save { Account = A, Target = 2_500m }, new Save { Account = B }), months: 4);

        results.Select(result => result.Accounts[A].Deposits.Nominal).ShouldBe([1_000m, 1_000m, 500m, 0m]);
        results.Select(result => result.Accounts[B].Deposits.Nominal).ShouldBe([0m, 0m, 500m, 1_000m]);
    }

    [Fact]
    public void A_target_counts_the_interest_the_pot_earned()
    {
        var pot = Plans.Pot("A", Plans.OnePercentAMonth);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(1_000m),
            Accounts = [pot, B],
            Allocation = [new Save { Account = pot, Target = 2_050m }, new Save { Account = B }],
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 4);

        results[1].Accounts[pot].ClosingBalance.Nominal.ShouldBe(2_030.1m);
        results[2].Accounts[pot].Deposits.Nominal.ShouldBe(19.9m);
        results[2].Accounts[B].Deposits.Nominal.ShouldBe(980.1m);
        results[3].Accounts[pot].Deposits.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_target_follows_inflation_unless_set()
    {
        var options = Options(1_000m, new Save { Account = A, Target = 1_000m }, new Save { Account = B }) with
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
        };

        var results = Run(options, months: 13);

        results[0].Accounts[A].Deposits.Nominal.ShouldBe(1_000m);
        results[11].Accounts[A].Deposits.Nominal.ShouldBe(0m);
        results[12].Accounts[A].Deposits.Nominal.ShouldBe(126.825030131969720661201m);
        results[12].Accounts[B].Deposits.Nominal.ShouldBe(873.174969868030279338799m);
    }

    [Fact]
    public void A_rule_saves_only_in_its_window()
    {
        var results = Run(
            Options(
                1_000m,
                new Save { Account = A, Until = Moment.Month(3) },
                new Save { Account = B, From = Moment.Month(3) }),
            months: 4);

        results.Select(result => result.Accounts[A].Deposits.Nominal).ShouldBe([1_000m, 1_000m, 0m, 0m]);
        results.Select(result => result.Accounts[B].Deposits.Nominal).ShouldBe([0m, 0m, 1_000m, 1_000m]);
    }

    [Fact]
    public void Paid_from_pots_give_what_cash_cannot()
    {
        var source = Plans.Pot("Bron", startingBalance: 1_000m);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(200m),
            Accounts = [source, B],
            Allocation = [new Save { Account = B, MonthlyAmount = 500m, PaidFrom = [source] }],
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 5);

        results[0].Accounts[source].Withdrawals.ShouldBe(new Amount(300m, 300m));
        results[0].Accounts[B].Deposits.Nominal.ShouldBe(500m);
        results[0].Cash.ClosingBalance.Nominal.ShouldBe(0m);
        results[3].Accounts[B].Deposits.Nominal.ShouldBe(300m);
        results[3].Accounts[source].ClosingBalance.Nominal.ShouldBe(0m);
        results[4].Accounts[B].Deposits.Nominal.ShouldBe(200m);
    }

    [Fact]
    public void Paid_from_pots_give_in_order()
    {
        var first = Plans.Pot("Eerste", startingBalance: 200m);
        var second = Plans.Pot("Tweede", startingBalance: 1_000m);
        var options = new PlanOptions
        {
            Accounts = [first, second, B],
            Allocation = [new Save { Account = B, MonthlyAmount = 500m, PaidFrom = [first, second] }],
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Accounts[first].Withdrawals.Nominal.ShouldBe(200m);
        result.Accounts[second].Withdrawals.Nominal.ShouldBe(300m);
        result.Accounts[B].Deposits.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void Paid_from_pots_fill_a_target()
    {
        var source = Plans.Pot("Bron", startingBalance: 1_000m);
        var options = new PlanOptions
        {
            Accounts = [source, B],
            Allocation = [new Save { Account = B, Target = 600m, PaidFrom = [source] }],
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 2);

        results[0].Accounts[B].Deposits.Nominal.ShouldBe(600m);
        results[0].Accounts[source].ClosingBalance.Nominal.ShouldBe(400m);
        results[1].Accounts[B].Deposits.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Paid_from_pots_leave_the_reserve_alone()
    {
        var source = Plans.Pot("Bron", startingBalance: 1_000m);
        var options = new PlanOptions
        {
            Cash = new CashOptions { Reserve = 1_000m },
            Accounts = [source, B],
            Allocation = [new Save { Account = B, MonthlyAmount = 300m, PaidFrom = [source] }],
        };

        var result = new PlanCalculator(options).CalculateFinal(1_000m, 1);

        result.Accounts[source].Withdrawals.Nominal.ShouldBe(300m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void Saving_into_a_loan_up_to_0_pays_it_off_out_of_what_is_left()
    {
        var loan = Plans.Pot("Familielening", startingBalance: -1_500m);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(1_000m),
            Accounts = [loan],
            Allocation = [new Save { Account = loan, Target = 0m }],
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 2);

        results[0].Accounts[loan].ClosingBalance.Nominal.ShouldBe(-500m);
        results[1].Accounts[loan].Deposits.Nominal.ShouldBe(500m);
        results[1].Accounts[loan].ClosingBalance.Nominal.ShouldBe(0m);
        results[1].Cash.ClosingBalance.Nominal.ShouldBe(500m);
    }

    private static PlanOptions Options(decimal income, params AllocationRule[] rules) =>
        new() { CashFlow = Plans.Income(income), Accounts = [A, B], Allocation = rules };

    private static IReadOnlyList<PlanPeriodResult> Run(PlanOptions options, decimal startingAmount = 0m, int months = 1) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
