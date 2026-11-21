namespace InterestEngine.Plan.Tests;

// A pot in a plan grows exactly as the compound interest calculator grows it on its own: the plan's deposit of 100 at the
// start of every month stands in for the calculator's contribution, and the plan's inflation for the calculator's. With
// the same seed, the scenarios and every random run give the pot the same path too.
public class ParityTests
{
    private const int Months = 36;

    [Fact]
    public void A_pot_in_a_plan_grows_as_the_compound_interest_calculator_grows_it()
    {
        var potOptions = new CompoundInterestOptions { Period = Period.Month, AnnualInterestRate = Rate.Fixed(0.05m) };
        var pot = new PotAccount { Name = "Beleggen", Options = potOptions, StartingBalance = 1_000m };

        var expected = new CompoundInterestCalculator(
                potOptions with { Contribution = 100m, AnnualInflationRate = Rate.Fixed(0.02m) })
            .CalculatePeriods(1_000m, Months);
        var actual = new PlanCalculator(Plan(pot, Rate.Fixed(0.02m)))
            .CalculatePeriods(0m, Months)
            .Select(result => result.Of(pot).ShouldNotBeNull())
            .ToList();

        ShouldMatch(actual, expected);
    }

    [Fact]
    public void Every_scenario_and_random_run_gives_a_pot_the_path_the_calculator_gives_it()
    {
        var potOptions = new CompoundInterestOptions { Period = Period.Month, AnnualInterestRate = Rate.Range(0.01m, 0.09m) };
        var pot = new PotAccount { Name = "Beleggen", Options = potOptions, StartingBalance = 1_000m };
        var inflation = Rate.Range(0.01m, 0.03m);
        var random = new RandomScenarioOptions { Runs = 5 };

        var expected = new ScenarioCompoundInterestCalculator(
                potOptions with { Contribution = 100m, AnnualInflationRate = inflation },
                new SystemRandomSource(7),
                random)
            .CalculatePeriods(1_000m, Months);
        var actual = new ScenarioPlanCalculator(Plan(pot, inflation), new SystemRandomSource(7), random)
            .CalculatePeriods(0m, Months);

        foreach (var scenario in new[] { Scenario.Minimum, Scenario.Maximum, Scenario.Average })
        {
            ShouldMatch([.. actual.Select(result => result[scenario].Of(pot).ShouldNotBeNull())], [.. expected.Select(result => result[scenario])]);
        }

        for (var run = 0; run < random.Runs; run++)
        {
            ShouldMatch(
                [.. actual.Select(result => result.RandomRuns[run].Of(pot).ShouldNotBeNull())],
                [.. expected.Select(result => result.RandomRuns[run])]);
        }
    }

    /// <summary>A plan whose only income of 100 a month goes into the pot.</summary>
    private static PlanOptions Plan(PotAccount pot, Rate inflation) => new()
    {
        AnnualInflationRate = inflation,
        CashFlow = Plans.Income(100m),
        Accounts = [pot],
        Allocation = [new Save { Account = pot, MonthlyAmount = 100m, AmountsIndexation = Indexation.None }],
    };

    private static void ShouldMatch(
        IReadOnlyList<CompoundInterestPeriodResult> actual,
        IReadOnlyList<CompoundInterestPeriodResult> expected)
    {
        actual.Select(result => result.InterestRate).ShouldBe(expected.Select(result => result.InterestRate));
        actual.Select(result => result.InflationRate).ShouldBe(expected.Select(result => result.InflationRate));
        actual.Select(result => result.PriceIndex).ShouldBe(expected.Select(result => result.PriceIndex));
        actual.Select(result => result.Adjustment).ShouldBe(expected.Select(result => result.Adjustment));
        actual.Select(result => result.Interest).ShouldBe(expected.Select(result => result.Interest));
        actual.Select(result => result.ClosingBalance).ShouldBe(expected.Select(result => result.ClosingBalance));
    }
}
