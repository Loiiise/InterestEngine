namespace InterestEngine.Core.Tests;

public class InterestOverrideTests
{
    [Fact]
    public void An_interest_rate_per_period_overrides_the_options_for_that_period_only()
    {
        var results = Engines.Standard(0.05m).CalculatePeriods(1_000m,
        [
            new PeriodInput(),
            new PeriodInput { InterestRate = Rate.Fixed(0.1m) },
            new PeriodInput(),
        ]);

        results.Select(r => r.InterestRate).ShouldBe([0.05m, 0.1m, 0.05m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_050m, 1_155m, 1_212.75m]);
    }

    [Fact]
    public void A_simulation_can_change_the_interest_rate_every_step()
    {
        var simulation = Engines.Standard(0.05m).StartSimulation(1_000m);

        simulation.Next(new PeriodInput { InterestRate = Rate.Fixed(0.2m) }).ClosingBalance.Nominal.ShouldBe(1_200m);
        simulation.Next(new PeriodInput { InterestRate = Rate.Fixed(-0.5m) }).ClosingBalance.Nominal.ShouldBe(600m);
        simulation.Next().ClosingBalance.Nominal.ShouldBe(630m);
    }
}
