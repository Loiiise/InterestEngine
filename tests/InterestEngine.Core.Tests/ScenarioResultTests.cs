namespace InterestEngine.Core.Tests;

public class ScenarioResultTests
{
    private static readonly ScenarioResult<PeriodResult> Result = Create();

    [Fact]
    public void Random_is_the_first_random_run() =>
        Result.Random.ShouldBeSameAs(Result.RandomRuns[0]);

    [Fact]
    public void Indexer_returns_the_result_of_each_scenario()
    {
        Result[Scenario.Minimum].ShouldBeSameAs(Result.Minimum);
        Result[Scenario.Maximum].ShouldBeSameAs(Result.Maximum);
        Result[Scenario.Average].ShouldBeSameAs(Result.Average);
        Result[Scenario.Random].ShouldBeSameAs(Result.RandomRuns[0]);
    }

    [Fact]
    public void Indexer_rejects_an_undefined_scenario() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Result[(Scenario)42]);

    [Fact]
    public void Results_with_equal_random_runs_are_equal() =>
        // Separately created runs, so the comparison can't fall back on references.
        Create().ShouldBe(Create());

    private static ScenarioResult<PeriodResult> Create() => new(
        Minimum: TestResults.Create(1, balance: 1m),
        Maximum: TestResults.Create(1, balance: 2m),
        Average: TestResults.Create(1, balance: 3m),
        RandomRuns: new RandomRuns<PeriodResult>([TestResults.Create(1, balance: 4m), TestResults.Create(1, balance: 5m)]));
}
