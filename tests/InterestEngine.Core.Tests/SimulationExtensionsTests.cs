namespace InterestEngine.Core.Tests;

// The batch helpers engines outside Core use to implement CalculatePeriods and CalculateFinal.
public class SimulationExtensionsTests
{
    public static TheoryData<int> FewerThanOnePeriod => [0, -1];

    [Fact]
    public void Run_calculates_the_number_of_periods_and_returns_their_results() =>
        Engines.Standard(0.1m).StartSimulation(1_000m).Run(3)
            .Select(r => r.ClosingBalance.Nominal).ShouldBe([1_100m, 1_210m, 1_331m]);

    [Fact]
    public void Run_returns_every_period_calculated_so_far()
    {
        var simulation = Engines.Standard(0.1m).StartSimulation(1_000m);
        simulation.Next();

        var results = simulation.Run(2);

        results.Select(r => r.PeriodNumber).ShouldBe([1, 2, 3]);
        results.ShouldBe(simulation.Results);
    }

    [Fact]
    public void Run_with_inputs_calculates_one_period_per_input() =>
        Engines.Standard(0m).StartSimulation(0m)
            .Run([new PeriodInput { AdjustmentAtStart = 100m }, new PeriodInput { AdjustmentAtEnd = 50m }])
            .Select(r => r.ClosingBalance.Nominal).ShouldBe([100m, 150m]);

    [Theory]
    [MemberData(nameof(FewerThanOnePeriod))]
    public void Run_rejects_fewer_than_one_period(int periods)
    {
        var simulation = Engines.Standard(0.1m).StartSimulation(1_000m);

        Should.Throw<ArgumentOutOfRangeException>(() => simulation.Run(periods));
        simulation.PeriodsCompleted.ShouldBe(0);
    }

    [Fact]
    public void Run_rejects_null_inputs() =>
        Should.Throw<ArgumentNullException>(() => Engines.Standard(0.1m).StartSimulation(1_000m).Run(null!));

    [Fact]
    public void Run_rejects_empty_inputs()
    {
        var simulation = Engines.Standard(0.1m).StartSimulation(1_000m);

        Should.Throw<ArgumentException>(() => simulation.Run([]));
        simulation.PeriodsCompleted.ShouldBe(0);
    }

    [Fact]
    public void Run_rejects_a_null_simulation()
    {
        IInterestSimulation<PeriodResult> simulation = null!;

        Should.Throw<ArgumentNullException>(() => simulation.Run(1));
        Should.Throw<ArgumentNullException>(() => simulation.Run([new PeriodInput()]));
    }
}
