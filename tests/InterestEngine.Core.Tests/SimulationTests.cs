namespace InterestEngine.Core.Tests;

public class SimulationTests
{
    [Fact]
    public void A_new_simulation_has_no_results()
    {
        var simulation = Engines.Standard(0.05m).StartSimulation(1_000m);

        simulation.PeriodsCompleted.ShouldBe(0);
        simulation.Results.ShouldBeEmpty();
    }

    [Fact]
    public void Next_calculates_the_next_period_and_records_it()
    {
        var simulation = Engines.Standard(0.05m).StartSimulation(1_000m);

        var first = simulation.Next();
        var second = simulation.Next();

        first.PeriodNumber.ShouldBe(1);
        first.ClosingBalance.Nominal.ShouldBe(1_050m);
        second.PeriodNumber.ShouldBe(2);
        second.OpeningBalance.Nominal.ShouldBe(1_050m);
        second.ClosingBalance.Nominal.ShouldBe(1_102.5m);
        simulation.PeriodsCompleted.ShouldBe(2);
        simulation.Results.ShouldBe([first, second]);
    }

    [Fact]
    public void Simulations_of_the_same_engine_are_independent()
    {
        var engine = Engines.Standard(0.1m);
        var first = engine.StartSimulation(1_000m);
        var second = engine.StartSimulation(1_000m);

        first.Next();
        first.Adjust(500m);
        first.Next();
        var result = second.Next();

        result.ShouldBe(engine.CalculateFinal(1_000m, 1));
        second.PeriodsCompleted.ShouldBe(1);
    }
}
