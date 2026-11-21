namespace InterestEngine.Plan.Tests;

// The random scenario runs once on a StubRandomSource that keeps drawing 0.25, so every expectation is deterministic: the
// position of the rates is 0.25, and so is the inflation's place in its range.
public class ScenarioTests
{
    private static readonly PotAccount First = Plans.Pot("A", Rate.Range(0.02m, 0.06m), 1_000m);
    private static readonly PotAccount Second = Plans.Pot("B", Rate.Range(0m, 0.2m), 1_000m);

    [Fact]
    public void Requires_options() => Should.Throw<ArgumentNullException>(() => new ScenarioPlanCalculator(null!));

    [Fact]
    public void Period_is_a_month() => Plans.Scenarios(Options()).Period.ShouldBe(Period.Month);

    [Fact]
    public void Each_scenario_places_every_range_at_its_own_position()
    {
        var result = Plans.Scenarios(Options()).CalculateFinal(0m, 1);

        AssertRates(result.Minimum, first: 0.02m, second: 0m, inflation: 0.05m);
        AssertRates(result.Maximum, first: 0.06m, second: 0.2m, inflation: 0.01m);
        AssertRates(result.Average, first: 0.04m, second: 0.1m, inflation: 0.03m);
        AssertRates(result.Random, first: 0.03m, second: 0.05m, inflation: 0.02m);
    }

    [Fact]
    public void Each_monthly_scenario_compounds_to_its_annual_rates()
    {
        var result = Plans.Scenarios(Options()).CalculateFinal(0m, 12);

        result.Minimum.Accounts[First].ClosingBalance.Nominal.ShouldBeApproximately(1_020m);
        result.Maximum.Accounts[First].ClosingBalance.Nominal.ShouldBeApproximately(1_060m);
        result.Average.Accounts[First].ClosingBalance.Nominal.ShouldBeApproximately(1_040m);
        result.Random.Accounts[First].ClosingBalance.Nominal.ShouldBeApproximately(1_030m);
        result.Maximum.Accounts[Second].ClosingBalance.Nominal.ShouldBeApproximately(1_200m);
    }

    [Fact]
    public void Every_scenario_runs_the_whole_plan()
    {
        var options = Options() with { CashFlow = Plans.Income(1_000m), Allocation = [new Save { Account = First }] };

        var result = Plans.Scenarios(options).CalculateFinal(0m, 1);

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].Income.Nominal.ShouldBe(1_000m);
            result[scenario].Accounts[First].Deposits.Nominal.ShouldBe(1_000m);
        }
    }

    [Fact]
    public void In_every_random_run_every_account_shares_the_inflation()
    {
        var calculator = new ScenarioPlanCalculator(
            Options() with { Cash = new CashOptions { AnnualInterestRate = Rate.Range(0m, 0.03m) } },
            new SystemRandomSource(7),
            new RandomScenarioOptions { Runs = 20 });

        var results = calculator.CalculatePeriods(1_000m, 24);

        foreach (var run in results.SelectMany(result => result.RandomRuns))
        {
            run.Cash.InflationRate.ShouldBe(run.InflationRate);
            run.Of(First).ShouldNotBeNull().InflationRate.ShouldBe(run.InflationRate);
            run.Of(Second).ShouldNotBeNull().InflationRate.ShouldBe(run.InflationRate);
        }
    }

    [Fact]
    public void The_same_seed_gives_the_same_runs()
    {
        ScenarioPlanCalculator Calculator() =>
            new(Options(), new SystemRandomSource(7), new RandomScenarioOptions { Runs = 5 });

        Calculator().CalculatePeriods(1_000m, 24).ShouldBe(Calculator().CalculatePeriods(1_000m, 24));
    }

    private static PlanOptions Options() =>
        new() { AnnualInflationRate = Rate.Range(0.01m, 0.05m), Accounts = [First, Second] };

    private static void AssertRates(PlanPeriodResult result, decimal first, decimal second, decimal inflation)
    {
        result.Of(First).ShouldNotBeNull().InterestRate.ShouldBe(Plans.Monthly(first));
        result.Of(Second).ShouldNotBeNull().InterestRate.ShouldBe(Plans.Monthly(second));
        result.InflationRate.ShouldBe(Plans.Monthly(inflation));
    }
}
