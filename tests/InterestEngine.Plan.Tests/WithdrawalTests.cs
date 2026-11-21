namespace InterestEngine.Plan.Tests;

// When the spending and repayments of a month take cash below zero, the withdrawal pots refill it to zero, in order, at
// the start of the month. What they can't give takes cash below zero.
public class WithdrawalTests
{
    [Fact]
    public void The_withdrawals_refill_cash_in_order()
    {
        var first = Plans.Pot("Sparen", startingBalance: 600m);
        var second = Plans.Pot("Beleggen", startingBalance: 5_000m);
        var options = new PlanOptions
        {
            CashFlow = Plans.LivingCosts(1_000m),
            Accounts = [first, second],
            Withdrawals = [first, second],
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 2);

        results[0].Accounts[first].Withdrawals.ShouldBe(new Amount(600m, 600m));
        results[0].Accounts[second].Withdrawals.Nominal.ShouldBe(400m);
        results[0].Cash.ClosingBalance.Nominal.ShouldBe(0m);
        results[1].Accounts[first].Withdrawals.Nominal.ShouldBe(0m);
        results[1].Accounts[second].Withdrawals.Nominal.ShouldBe(1_000m);
        results[1].Accounts[second].ClosingBalance.Nominal.ShouldBe(3_600m);
    }

    [Fact]
    public void Income_comes_in_before_anything_is_withdrawn()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 5_000m);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(800m) with { LivingCosts = Plans.Item("Levensonderhoud", 1_000m) },
            Accounts = [savings],
            Withdrawals = [savings],
        };

        new PlanCalculator(options).CalculateFinal(0m, 1).Accounts[savings].Withdrawals.Nominal.ShouldBe(200m);
    }

    [Fact]
    public void Cash_goes_below_zero_once_the_withdrawals_run_out()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 200m);
        var options = new PlanOptions
        {
            CashFlow = Plans.LivingCosts(1_000m),
            Accounts = [savings],
            Withdrawals = [savings],
        };

        var results = new PlanCalculator(options).CalculatePeriods(300m, 2);

        results[0].Accounts[savings].Withdrawals.Nominal.ShouldBe(200m);
        results[0].Cash.ClosingBalance.Nominal.ShouldBe(-500m);
        results[1].Cash.ClosingBalance.Nominal.ShouldBe(-1_500m);
    }

    [Fact]
    public void Without_withdrawals_cash_takes_the_shortfall() =>
        new PlanCalculator(new PlanOptions { CashFlow = Plans.LivingCosts(500m) })
            .CalculateFinal(0m, 1).Cash.ClosingBalance.Nominal.ShouldBe(-500m);

    [Fact]
    public void Cash_below_zero_is_charged_its_rate()
    {
        var result = new PlanCalculator(new PlanOptions { Cash = Plans.CashAtOnePercent }).CalculateFinal(-1_000m, 1);

        result.Cash.Interest.Nominal.ShouldBe(-10m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(-1_010m);
    }

    [Fact]
    public void The_withdrawals_refill_cash_to_zero_not_to_the_reserve()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 5_000m);
        var options = new PlanOptions
        {
            Cash = new CashOptions { Reserve = 2_000m },
            CashFlow = Plans.LivingCosts(500m),
            Accounts = [savings],
            Withdrawals = [savings],
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(500m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Cash_below_zero_from_an_earlier_month_is_refilled_once_a_pot_can()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 3_000m);
        var options = new PlanOptions { Accounts = [savings], Withdrawals = [savings] };

        var result = new PlanCalculator(options).CalculateFinal(-1_000m, 1);

        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(1_000m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_loan_gives_nothing()
    {
        var loan = Plans.Pot("Autolening", startingBalance: -1_000m);
        var savings = Plans.Pot("Sparen", startingBalance: 500m);
        var options = new PlanOptions
        {
            CashFlow = Plans.LivingCosts(300m),
            Accounts = [loan, savings],
            Withdrawals = [loan, savings],
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Accounts[loan].Withdrawals.Nominal.ShouldBe(0m);
        result.Accounts[loan].ClosingBalance.Nominal.ShouldBe(-1_000m);
        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(300m);
    }

    [Fact]
    public void A_withdrawal_is_made_at_the_start_of_the_month_so_it_misses_the_interest_of_that_month()
    {
        var savings = Plans.Pot("Sparen", Plans.OnePercentAMonth, 1_000m);
        var options = new PlanOptions
        {
            CashFlow = Plans.LivingCosts(400m),
            Accounts = [savings],
            Withdrawals = [savings],
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Accounts[savings].Interest.Nominal.ShouldBe(6m);
        result.Accounts[savings].ClosingBalance.Nominal.ShouldBe(606m);
    }

    [Fact]
    public void A_withdrawal_is_no_spending()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_000m);
        var options = new PlanOptions
        {
            CashFlow = Plans.LivingCosts(400m),
            Accounts = [savings],
            Withdrawals = [savings],
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Expenses.Nominal.ShouldBe(400m);
        result.Adjustment.Nominal.ShouldBe(-400m);
        result.ClosingBalance.Nominal.ShouldBe(600m);
    }
}
