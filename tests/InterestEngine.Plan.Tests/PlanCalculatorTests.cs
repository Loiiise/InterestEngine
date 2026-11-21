namespace InterestEngine.Plan.Tests;

public class PlanCalculatorTests
{
    [Fact]
    public void Period_is_a_month() => new PlanCalculator(new PlanOptions()).Period.ShouldBe(Period.Month);

    [Fact]
    public void Keeps_its_options()
    {
        var options = new PlanOptions { CashFlow = Plans.Income(1_000m) };

        new PlanCalculator(options).Options.ShouldBeSameAs(options);
    }

    [Fact]
    public void A_plan_is_empty_unless_set()
    {
        var options = new PlanOptions();

        options.AnnualInflationRate.ShouldBeNull();
        options.Cash.AnnualInterestRate.ShouldBe(Rate.Fixed(0m));
        options.Cash.Reserve.ShouldBe(0m);
        options.Cash.ReserveIndexation.ShouldBe(Indexation.Inflation);
        options.CashFlow.Income.ShouldBeEmpty();
        options.CashFlow.Rent.ShouldBeNull();
        options.CashFlow.LivingCosts.ShouldBeNull();
        options.CashFlow.OtherExpenses.ShouldBeEmpty();
        options.Accounts.ShouldBeEmpty();
        options.Allocation.ShouldBeEmpty();
        options.Withdrawals.ShouldBeEmpty();
    }

    [Fact]
    public void Without_accounts_or_a_cash_flow_the_starting_amount_stays_in_cash()
    {
        var results = new PlanCalculator(new PlanOptions()).CalculatePeriods(1_000m, 3);

        results.Count.ShouldBe(3);
        results.ShouldAllBe(result => result.ClosingBalance == new Amount(1_000m, 1_000m));
        results.ShouldAllBe(result => result.Cash.ClosingBalance == new Amount(1_000m, 1_000m));
        results.ShouldAllBe(result => result.Accounts.Count == 0);
    }

    [Fact]
    public void A_negative_starting_amount_is_cash_owed() =>
        new PlanCalculator(new PlanOptions()).CalculateFinal(-1_000m, 1).ClosingBalance.Nominal.ShouldBe(-1_000m);

    [Fact]
    public void Cash_earns_its_own_rate()
    {
        var results = new PlanCalculator(new PlanOptions { Cash = Plans.CashAtOnePercent }).CalculatePeriods(1_000m, 2);

        results[0].Cash.InterestRate.ShouldBe(0.01m);
        results[0].Cash.ClosingBalance.Nominal.ShouldBe(1_010m);
        results[1].Cash.ClosingBalance.Nominal.ShouldBe(1_020.1m);
        results[1].ClosingBalance.Nominal.ShouldBe(1_020.1m);
    }

    [Fact]
    public void Net_worth_is_cash_plus_every_account()
    {
        var options = new PlanOptions
        {
            Accounts = [Plans.Pot("Sparen", startingBalance: 2_000m), Plans.Pot("Beleggen", startingBalance: 500m)],
        };

        var result = new PlanCalculator(options).CalculateFinal(1_000m, 1);

        result.OpeningBalance.ShouldBe(new Amount(3_500m, 3_500m));
        result.ClosingBalance.ShouldBe(new Amount(3_500m, 3_500m));
    }

    [Fact]
    public void A_loan_counts_against_net_worth()
    {
        var options = new PlanOptions { Accounts = [Plans.Pot("Autolening", startingBalance: -5_000m)] };

        new PlanCalculator(options).CalculateFinal(1_000m, 1).ClosingBalance.Nominal.ShouldBe(-4_000m);
    }

    [Fact]
    public void A_plan_holds_any_number_of_pots()
    {
        var options = new PlanOptions
        {
            Accounts =
            [
                Plans.Pot("Spaarrekening", startingBalance: 1_000m),
                Plans.Pot("Noodfonds", startingBalance: 2_000m),
                Plans.Pot("Beleggingen", startingBalance: 3_000m),
                Plans.Pot("Autolening", startingBalance: -4_000m),
            ],
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Accounts.Count.ShouldBe(4);
        result.ClosingBalance.Nominal.ShouldBe(2_000m);
    }

    [Fact]
    public void Interest_is_the_return_of_cash_and_every_account_together()
    {
        var options = new PlanOptions
        {
            Cash = Plans.CashAtOnePercent,
            Accounts =
            [
                Plans.Pot("Sparen", Plans.OnePercentAMonth, 2_000m),
                Plans.Pot("Lening", Plans.OnePercentAMonth, -500m),
            ],
        };

        var result = new PlanCalculator(options).CalculateFinal(1_000m, 1);

        // 10 on cash, 20 on the savings, and 5 charged on the loan.
        result.Interest.ShouldBe(new Amount(25m, 25m));
        result.ClosingBalance.Nominal.ShouldBe(2_525m);
    }

    [Fact]
    public void The_interest_rate_is_the_return_on_net_worth()
    {
        var options = new PlanOptions
        {
            Cash = Plans.CashAtOnePercent,
            Accounts = [Plans.Pot("Sparen", startingBalance: 1_000m)],
        };

        var result = new PlanCalculator(options).CalculateFinal(1_000m, 1);

        result.Interest.Nominal.ShouldBe(10m);
        result.InterestRate.ShouldBe(0.005m);
        result.RealInterestRate.ShouldBe(0.005m);
    }

    [Fact]
    public void The_interest_rate_counts_what_came_in_at_the_start_of_the_month()
    {
        var options = new PlanOptions { Cash = Plans.CashAtOnePercent, CashFlow = Plans.Income(1_000m) };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Interest.Nominal.ShouldBe(10m);
        result.InterestRate.ShouldBe(0.01m);
    }

    [Fact]
    public void The_interest_rate_is_0_when_net_worth_is_not_positive()
    {
        var options = new PlanOptions
        {
            Cash = Plans.CashAtOnePercent,
            Accounts = [Plans.Pot("Lening", Plans.OnePercentAMonth, -2_000m)],
        };

        var result = new PlanCalculator(options).CalculateFinal(1_000m, 1);

        result.Interest.Nominal.ShouldBe(-10m);
        result.InterestRate.ShouldBe(0m);
        result.RealInterestRate.ShouldBe(0m);
    }

    [Fact]
    public void Every_account_shares_the_inflation()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_000m);
        var options = new PlanOptions { AnnualInflationRate = Plans.InflationOfOnePercent, Accounts = [savings] };

        var result = new PlanCalculator(options).CalculateFinal(1_000m, 1);

        result.InflationRate.ShouldBe(0.01m);
        result.PriceIndex.ShouldBe(1.01m);
        result.Cash.InflationRate.ShouldBe(0.01m);
        result.Of(savings).ShouldNotBeNull().InflationRate.ShouldBe(0.01m);
        result.ClosingBalance.Nominal.ShouldBe(2_000m);
        result.ClosingBalance.Real.ShouldBeApproximately(2_000m / 1.01m);
    }

    [Fact]
    public void The_real_interest_rate_follows_from_the_return_and_the_inflation()
    {
        var options = new PlanOptions { AnnualInflationRate = Plans.InflationOfOnePercent, Cash = Plans.CashAtOnePercent };

        var result = new PlanCalculator(options).CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.01m);
        result.RealInterestRate.ShouldBe(0m);
    }

    [Fact]
    public void Reports_every_account_in_the_order_of_the_plan()
    {
        var first = Plans.Pot("A", startingBalance: 100m);
        var second = Plans.Pot("B", startingBalance: 200m);

        var result = new PlanCalculator(new PlanOptions { Accounts = [first, second] }).CalculateFinal(0m, 1);

        result.Accounts.Select(account => account.Account).ShouldBe([first, second]);
        result.Accounts[0].ClosingBalance.Nominal.ShouldBe(100m);
        result.Accounts[1].ClosingBalance.Nominal.ShouldBe(200m);
    }

    [Fact]
    public void An_account_result_shows_what_the_plan_did_with_it()
    {
        var savings = Plans.Pot("Sparen", Plans.OnePercentAMonth, 1_000m);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(500m),
            Accounts = [savings],
            Allocation = [new Save { Account = savings }],
        };

        var account = new PlanCalculator(options).CalculateFinal(0m, 1).Accounts[savings];

        account.Account.ShouldBe(savings);
        account.OpeningBalance.ShouldBe(new Amount(1_000m, 1_000m));
        account.Deposits.ShouldBe(new Amount(500m, 500m));
        account.Withdrawals.ShouldBe(default(Amount));
        account.Interest.ShouldBe(new Amount(15m, 15m));
        account.ClosingBalance.ShouldBe(new Amount(1_515m, 1_515m));
        account.EngineResult.ShouldBeOfType<CompoundInterestPeriodResult>().ClosingBalance.Nominal.ShouldBe(1_515m);
    }

    [Fact]
    public void Account_results_are_deflated_by_the_price_index_of_the_plan()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_000m);
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            CashFlow = Plans.Income(500m),
            Accounts = [savings],
            Allocation = [new Save { Account = savings }],
        };

        var account = new PlanCalculator(options).CalculatePeriods(0m, 2)[1].Accounts[savings];

        account.Deposits.ShouldBe(new Amount(500m, 500m / 1.01m));
        account.ClosingBalance.ShouldBe(new Amount(2_000m, 2_000m / 1.0201m));
    }

    [Fact]
    public void Of_gives_the_result_of_an_account_with_its_type()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_000m);

        var result = new PlanCalculator(new PlanOptions { Accounts = [savings] }).CalculateFinal(0m, 1);

        CompoundInterestPeriodResult? pot = result.Of(savings);
        pot.ShouldNotBeNull().ClosingBalance.Nominal.ShouldBe(1_000m);
        result.Accounts[savings].EngineResult.ShouldBeSameAs(pot);
    }

    [Fact]
    public void Of_rejects_an_account_that_is_not_in_the_plan()
    {
        var result = new PlanCalculator(new PlanOptions { Accounts = [Plans.Pot("Sparen")] }).CalculateFinal(0m, 1);

        Should.Throw<KeyNotFoundException>(() => result.Of(Plans.Pot("Beleggen")));
    }
}
