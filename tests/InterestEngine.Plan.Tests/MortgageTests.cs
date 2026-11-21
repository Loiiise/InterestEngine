namespace InterestEngine.Plan.Tests;

// A mortgage pays at the end of every month, and the plan sets that payment aside before any Save. A linear mortgage of
// 12,000 over 12 months at 6 % a year (0.5 % a month) pays 1,060 in its first month: 1,000 off and 60 interest.
public class MortgageTests
{
    private static readonly MortgageAccount Linear =
        Plans.Mortgage("Hypotheek", 12_000m, MortgageRepaymentType.Linear, termInMonths: 12);

    [Fact]
    public void In_the_plan_a_mortgage_is_a_debt()
    {
        var account = Run(Options(2_000m))[0].Accounts[Linear];

        account.OpeningBalance.ShouldBe(new Amount(-12_000m, -12_000m));
        account.Deposits.ShouldBe(new Amount(1_060m, 1_060m));
        account.Withdrawals.ShouldBe(default(Amount));
        account.Interest.ShouldBe(new Amount(-60m, -60m));
        account.ClosingBalance.ShouldBe(new Amount(-11_000m, -11_000m));
    }

    [Fact]
    public void The_payment_is_paid_from_cash_at_the_end_of_the_month()
    {
        var result = Run(Options(2_000m) with { Cash = Plans.CashAtOnePercent })[0];

        result.Cash.Interest.Nominal.ShouldBe(20m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(960m);
    }

    [Fact]
    public void The_payment_is_set_aside_before_any_Save()
    {
        var savings = Plans.Pot("Sparen");
        var options = Options(2_000m) with { Accounts = [savings], Allocation = [new Save { Account = savings }] };

        var result = Run(options)[0];

        result.Accounts[savings].Deposits.Nominal.ShouldBe(940m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_payment_cash_cannot_pay_comes_from_the_withdrawals()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 5_000m);
        var options = Options(0m) with { Accounts = [savings], Withdrawals = [savings] };

        var result = Run(options)[0];

        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(1_060m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_payment_nothing_covers_takes_cash_below_zero() =>
        Run(Options(0m))[0].Cash.ClosingBalance.Nominal.ShouldBe(-1_060m);

    [Fact]
    public void A_payment_is_no_spending()
    {
        var result = Run(Options(2_000m))[0];

        result.Expenses.Nominal.ShouldBe(0m);
        result.Adjustment.Nominal.ShouldBe(2_000m);
    }

    [Fact]
    public void The_mortgage_runs_as_the_mortgage_calculator_runs_it()
    {
        var options = Options(2_000m) with { AnnualInflationRate = Rate.Fixed(0.02m) };

        var actual = Run(options, months: 14).Select(result => result.Of(Linear).ShouldNotBeNull()).ToList();

        actual.ShouldBe(new MortgageCalculator(Linear.Options with { AnnualInflationRate = Rate.Fixed(0.02m) })
            .CalculatePeriods(12_000m, 14));
    }

    [Fact]
    public void A_mortgage_has_no_home_value_of_its_own_as_the_value_of_its_home_counts()
    {
        var result = Run(Options(2_000m))[0];
        var engine = result.Of(Linear).ShouldNotBeNull();

        engine.HomeValue.ShouldBe(default(Amount));
        engine.Equity.ShouldBe(new Amount(-11_000m, -11_000m));
        result.HomeValue.ShouldBe(new Amount(20_000m, 20_000m));
    }

    [Fact]
    public void A_mortgage_that_is_paid_off_stays_at_zero()
    {
        var results = Run(Options(2_000m), months: 14);

        results[11].Accounts[Linear].ClosingBalance.Nominal.ShouldBe(0m);
        results[12].Accounts[Linear].Deposits.Nominal.ShouldBe(0m);
        results[13].Accounts[Linear].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_mortgage_shares_the_inflation_of_the_plan() =>
        Run(Options(2_000m) with { AnnualInflationRate = Plans.InflationOfOnePercent })[0]
            .Of(Linear).ShouldNotBeNull().InflationRate.ShouldBe(0.01m);

    [Fact]
    public void The_follow_up_rate_is_placed_at_the_position_of_every_scenario()
    {
        // Variable after the first month, at 2.4 % to 7.2 % a year: 0.2 % to 0.6 % a month.
        var variable = Linear with
        {
            Options = Linear.Options with
            {
                FixedRatePeriodInMonths = 1,
                FollowUpAnnualInterestRate = Rate.Range(0.024m, 0.072m),
            },
        };

        var results = Plans.Scenarios(new PlanOptions { Homes = [Plans.Home("Huis", 20_000m, variable)] })
            .CalculatePeriods(0m, 2);

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            results[0][scenario].Of(variable).ShouldNotBeNull().InterestRate.ShouldBe(0.005m);
        }

        results[1].Minimum.Of(variable).ShouldNotBeNull().InterestRate.ShouldBe(0.002m);
        results[1].Maximum.Of(variable).ShouldNotBeNull().InterestRate.ShouldBe(0.006m);
        results[1].Average.Of(variable).ShouldNotBeNull().InterestRate.ShouldBe(0.004m);
        results[1].Random.Of(variable).ShouldNotBeNull().InterestRate.ShouldBe(0.003m);
    }

    /// <summary>A plan with an income, owning a home financed by the linear mortgage.</summary>
    private static PlanOptions Options(decimal income) =>
        new() { CashFlow = Plans.Income(income), Homes = [Plans.Home("Huis", 20_000m, Linear)] };

    private static IReadOnlyList<PlanPeriodResult> Run(PlanOptions options, int months = 1) =>
        new PlanCalculator(options).CalculatePeriods(0m, months);
}
