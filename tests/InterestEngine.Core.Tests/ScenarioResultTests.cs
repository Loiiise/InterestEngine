namespace InterestEngine.Core.Tests;

public class ScenarioResultTests
{
    private static readonly ScenarioResult<PeriodResult> Result = new(
        Minimum: TestResults.Create(1, balance: 1m),
        Maximum: TestResults.Create(1, balance: 2m),
        Average: TestResults.Create(1, balance: 3m),
        Random: TestResults.Create(1, balance: 4m));

    [Fact]
    public void Indexer_returns_the_result_of_each_scenario()
    {
        Result[Scenario.Minimum].ShouldBeSameAs(Result.Minimum);
        Result[Scenario.Maximum].ShouldBeSameAs(Result.Maximum);
        Result[Scenario.Average].ShouldBeSameAs(Result.Average);
        Result[Scenario.Random].ShouldBeSameAs(Result.Random);
    }

    [Fact]
    public void Indexer_rejects_an_undefined_scenario() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Result[(Scenario)42]);
}
