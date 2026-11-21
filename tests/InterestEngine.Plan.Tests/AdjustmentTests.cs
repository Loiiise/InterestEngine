namespace InterestEngine.Plan.Tests;

// The adjustments passed in go to cash: those at the start of a month come in before the rules, those at its end after
// them. They count as money from outside.
public class AdjustmentTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen");

    [Fact]
    public void Adjust_reaches_cash_at_the_start_of_the_next_month()
    {
        var simulation = new PlanCalculator(new PlanOptions { Cash = Plans.CashAtOnePercent }).StartSimulation(0m);

        simulation.Next();
        simulation.Adjust(500m);
        var result = simulation.Next();

        result.Adjustment.ShouldBe(new Amount(500m, 500m));
        result.Cash.Interest.Nominal.ShouldBe(5m);
        result.ClosingBalance.Nominal.ShouldBe(505m);
    }

    [Fact]
    public void Adjustments_add_up()
    {
        var simulation = new PlanCalculator(new PlanOptions()).StartSimulation(0m);

        simulation.Adjust(300m);
        simulation.Adjust(200m);

        simulation.Next().Cash.ClosingBalance.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void Money_adjusted_in_goes_through_the_rules()
    {
        var simulation = new PlanCalculator(SavingEverything()).StartSimulation(0m);

        simulation.Adjust(500m);

        simulation.Next().Accounts[Savings].Deposits.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void An_adjustment_at_the_start_goes_through_the_rules_that_month() =>
        new PlanCalculator(SavingEverything())
            .CalculateFinal(0m, [new PeriodInput { AdjustmentAtStart = 500m }])
            .Accounts[Savings].Deposits.Nominal.ShouldBe(500m);

    [Fact]
    public void An_adjustment_at_the_end_reaches_cash_after_the_rules()
    {
        var results = new PlanCalculator(SavingEverything())
            .CalculatePeriods(0m, [new PeriodInput { AdjustmentAtEnd = 500m }, new PeriodInput()]);

        results[0].Accounts[Savings].Deposits.Nominal.ShouldBe(0m);
        results[0].Cash.ClosingBalance.Nominal.ShouldBe(500m);
        results[1].Accounts[Savings].Deposits.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void A_negative_adjustment_is_refilled_by_the_withdrawals()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_000m);
        var options = new PlanOptions { Accounts = [savings], Withdrawals = [savings] };

        var result = new PlanCalculator(options).CalculateFinal(0m, [new PeriodInput { AdjustmentAtStart = -800m }]);

        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(800m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Adjustments_count_as_money_from_outside()
    {
        var options = new PlanOptions { CashFlow = Plans.Income(1_000m) };

        var result = new PlanCalculator(options)
            .CalculateFinal(0m, [new PeriodInput { AdjustmentAtStart = 500m, AdjustmentAtEnd = -200m }]);

        result.Adjustment.Nominal.ShouldBe(1_300m);
        result.ClosingBalance.Nominal.ShouldBe(1_300m);
    }

    private static PlanOptions SavingEverything() =>
        new() { Accounts = [Savings], Allocation = [new Save { Account = Savings }] };
}
