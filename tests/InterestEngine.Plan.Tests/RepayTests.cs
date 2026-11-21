namespace InterestEngine.Plan.Tests;

// A loan is a pot below zero. A Repay pays it off every month like a bill: before any Save, also from below the reserve,
// and with the withdrawals when cash runs short.
public class RepayTests
{
    private static readonly PotAccount Loan = Plans.Pot("Autolening", startingBalance: -1_000m);
    private static readonly PotAccount Savings = Plans.Pot("Sparen");

    [Fact]
    public void Repays_every_month_until_the_loan_is_paid_off()
    {
        var results = Run(Options(1_000m, new Repay { Account = Loan, MonthlyAmount = 300m }), months: 5);

        results.Select(result => result.Accounts[Loan].Deposits.Nominal).ShouldBe([300m, 300m, 300m, 100m, 0m]);
        results.Select(result => result.Accounts[Loan].ClosingBalance.Nominal).ShouldBe([-700m, -400m, -100m, 0m, 0m]);
        results[0].Cash.ClosingBalance.Nominal.ShouldBe(700m);
    }

    [Fact]
    public void A_repayment_is_made_at_the_start_of_the_month_so_it_saves_the_interest_of_that_month()
    {
        var loan = Plans.Pot("Autolening", Plans.OnePercentAMonth, -1_000m);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(1_000m),
            Accounts = [loan],
            Allocation = [new Repay { Account = loan, MonthlyAmount = 300m }],
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 4);

        results.Select(result => result.Accounts[loan].ClosingBalance.Nominal)
            .ShouldBe([-707m, -411.07m, -112.1807m, 0m]);
        results[3].Accounts[loan].Deposits.Nominal.ShouldBe(112.1807m);
    }

    [Fact]
    public void A_repayment_comes_before_the_savings_wherever_it_is_listed()
    {
        var result = Run(Options(
            1_000m,
            new Save { Account = Savings },
            new Repay { Account = Loan, MonthlyAmount = 300m }))[0];

        result.Accounts[Loan].Deposits.Nominal.ShouldBe(300m);
        result.Accounts[Savings].Deposits.Nominal.ShouldBe(700m);
    }

    [Fact]
    public void A_repayment_is_paid_from_below_the_reserve()
    {
        var options = Options(0m, new Repay { Account = Loan, MonthlyAmount = 300m }) with
        {
            Cash = new CashOptions { Reserve = 5_000m },
        };

        var result = Run(options, startingAmount: 1_000m)[0];

        result.Accounts[Loan].Deposits.Nominal.ShouldBe(300m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(700m);
    }

    [Fact]
    public void What_cash_cannot_repay_comes_from_the_withdrawals()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_000m);
        var options = new PlanOptions
        {
            Accounts = [Loan, savings],
            Allocation = [new Repay { Account = Loan, MonthlyAmount = 300m }],
            Withdrawals = [savings],
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(300m);
        result.Accounts[savings].ClosingBalance.Nominal.ShouldBe(700m);
        result.Accounts[Loan].ClosingBalance.Nominal.ShouldBe(-700m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_repayment_nothing_covers_takes_cash_below_zero()
    {
        var result = Run(Options(0m, new Repay { Account = Loan, MonthlyAmount = 300m }), startingAmount: 100m)[0];

        result.Accounts[Loan].ClosingBalance.Nominal.ShouldBe(-700m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(-200m);
    }

    [Fact]
    public void A_repayment_stays_the_same_unless_set()
    {
        var loan = Loan with { StartingBalance = -10_000m };
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            CashFlow = Plans.Income(1_000m),
            Accounts = [loan],
            Allocation = [new Repay { Account = loan, MonthlyAmount = 300m }],
        };

        new PlanCalculator(options).CalculatePeriods(0m, 13)[12].Accounts[loan].Deposits.Nominal.ShouldBe(300m);
    }

    [Fact]
    public void A_repayment_follows_its_indexation()
    {
        var loan = Loan with { StartingBalance = -10_000m };
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            CashFlow = Plans.Income(1_000m),
            Accounts = [loan],
            Allocation = [new Repay { Account = loan, MonthlyAmount = 300m, Indexation = Indexation.Inflation }],
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 13);

        results[11].Accounts[loan].Deposits.Nominal.ShouldBe(300m);
        results[12].Accounts[loan].Deposits.Nominal.ShouldBe(338.0475090395909161983603m);
    }

    [Fact]
    public void A_pot_that_owes_nothing_gets_nothing()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 500m);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(1_000m),
            Accounts = [savings],
            Allocation = [new Repay { Account = savings, MonthlyAmount = 300m }],
        };

        new PlanCalculator(options).CalculateFinal(0m, 1).Accounts[savings].Deposits.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_repayment_is_made_only_in_its_window()
    {
        var results = Run(
            Options(1_000m, new Repay { Account = Loan, MonthlyAmount = 300m, From = Moment.Month(2) }),
            months: 2);

        results[0].Accounts[Loan].Deposits.Nominal.ShouldBe(0m);
        results[1].Accounts[Loan].Deposits.Nominal.ShouldBe(300m);
    }

    [Fact]
    public void A_repayment_is_no_spending()
    {
        var result = Run(Options(0m, new Repay { Account = Loan, MonthlyAmount = 300m }), startingAmount: 1_000m)[0];

        result.Expenses.Nominal.ShouldBe(0m);
        result.Adjustment.Nominal.ShouldBe(0m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(700m);
    }

    private static PlanOptions Options(decimal income, params AllocationRule[] rules) =>
        new() { CashFlow = Plans.Income(income), Accounts = [Loan, Savings], Allocation = rules };

    private static IReadOnlyList<PlanPeriodResult> Run(PlanOptions options, decimal startingAmount = 0m, int months = 1) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
