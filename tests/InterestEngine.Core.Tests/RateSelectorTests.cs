namespace InterestEngine.Core.Tests;

// How an engine uses its rate selector, the extension point behind every scenario.
public class RateSelectorTests
{
    private static readonly InterestEngineOptions RangedOptions = new()
    {
        Period = Period.Year,
        InterestRate = Rate.Range(0.01m, 0.05m),
        InflationRate = Rate.Range(0m, 0.02m),
    };

    [Fact]
    public void Every_simulation_starts_its_own_path_with_the_engines_period()
    {
        var selector = new RecordingRateSelector();
        var engine = new StandardInterestEngine(Engines.Options(0.01m, period: Period.Month), selector);

        engine.StartSimulation(1_000m);
        engine.CalculatePeriods(1_000m, 3);

        selector.StartedPaths.ShouldBe([Period.Month, Period.Month]);
    }

    [Fact]
    public void Every_period_asks_its_path_for_both_rates_once()
    {
        var selector = new RecordingRateSelector();

        new StandardInterestEngine(RangedOptions, selector).CalculatePeriods(1_000m,
        [
            new PeriodInput(),
            new PeriodInput { InterestRate = Rate.Fixed(0.03m) },
            new PeriodInput { InflationRate = Rate.Range(0.04m, 0.06m) },
        ]);

        selector.Requests.ShouldBe(
        [
            (1, Rate.Range(0.01m, 0.05m), Rate.Range(0m, 0.02m)),
            (1, Rate.Fixed(0.03m), Rate.Range(0m, 0.02m)),
            (1, Rate.Range(0.01m, 0.05m), Rate.Range(0.04m, 0.06m)),
        ]);
    }

    [Fact]
    public void Without_inflation_the_path_is_asked_for_a_fixed_zero()
    {
        var selector = new RecordingRateSelector();

        new StandardInterestEngine(Engines.Options(0.02m), selector).CalculateFinal(1_000m, 1);

        selector.Requests.Single().InflationRate.ShouldBe(Rate.Fixed(0m));
    }

    [Fact]
    public void A_period_applies_the_rates_its_path_picks()
    {
        // The recording selector picks the lowest interest rate and the highest inflation.
        var result = new StandardInterestEngine(RangedOptions, new RecordingRateSelector()).CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.01m);
        result.InflationRate.ShouldBe(0.02m);
        result.ClosingBalance.ShouldBe(new Amount(1_010m, 1_010m / 1.02m));
    }

    [Fact]
    public void Simulations_of_one_engine_ask_their_own_paths()
    {
        var selector = new RecordingRateSelector();
        var engine = new StandardInterestEngine(Engines.Options(0.01m), selector);
        var first = engine.StartSimulation(1_000m);
        var second = engine.StartSimulation(1_000m);

        first.Next();
        second.Next();
        first.Next();

        selector.Requests.Select(request => request.Path).ShouldBe([1, 2, 1]);
    }
}
