namespace InterestEngine.Core.Tests;

// The random scenario's other movements are covered by MovingRatesTests.
public class ScenarioRateSelectorTests
{
    private static readonly Rate Interest = Rate.Range(0.02m, 0.06m);
    private static readonly Rate Inflation = Rate.Range(0.01m, 0.03m);

    public static TheoryData<Scenario> Scenarios => [.. Enum.GetValues<Scenario>()];

    public static TheoryData<decimal> Fractions => [0m, 0.25m, 0.5m, 0.75m, 0.9999m];

    [Fact]
    public void Minimum_picks_the_lowest_interest_and_the_highest_inflation() =>
        FirstRates(new ScenarioRateSelector(Scenario.Minimum)).ShouldBe(new PeriodRates(0.02m, 0.03m));

    [Fact]
    public void Maximum_picks_the_highest_interest_and_the_lowest_inflation() =>
        FirstRates(new ScenarioRateSelector(Scenario.Maximum)).ShouldBe(new PeriodRates(0.06m, 0.01m));

    [Fact]
    public void Average_picks_the_midpoints() =>
        FirstRates(new ScenarioRateSelector(Scenario.Average)).ShouldBe(new PeriodRates(0.04m, 0.02m));

    [Theory]
    [MemberData(nameof(Fractions))]
    public void Independent_random_maps_the_random_fraction_onto_the_range(decimal fraction) =>
        FirstRates(new ScenarioRateSelector(Scenario.Random, new StubRandomSource(fraction), RateMovement.Independent))
            .ShouldBe(new PeriodRates(0.02m + 0.04m * fraction, 0.01m + 0.02m * fraction));

    [Fact]
    public void Independent_random_draws_the_interest_rate_first_and_new_values_every_period()
    {
        var path = new ScenarioRateSelector(
                Scenario.Random,
                new StubRandomSource(0m, 0.5m, 0.5m, 0.25m, 0.25m, 0m),
                RateMovement.Independent)
            .StartPath(Period.Year);
        var range = Rate.Range(0m, 0.1m);

        path.Next(range, range).ShouldBe(new PeriodRates(0m, 0.05m));
        path.Next(range, range).ShouldBe(new PeriodRates(0.05m, 0.025m));
        path.Next(range, range).ShouldBe(new PeriodRates(0.025m, 0m));
    }

    [Fact]
    public void Independent_random_draws_nothing_for_a_fixed_rate()
    {
        var path = new ScenarioRateSelector(Scenario.Random, new StubRandomSource(0.2m, 0.6m), RateMovement.Independent)
            .StartPath(Period.Year);

        path.Next(Rate.Fixed(0.03m), Rate.Range(0m, 0.1m)).ShouldBe(new PeriodRates(0.03m, 0.02m));
        path.Next(Rate.Range(0m, 0.1m), Rate.Fixed(0.01m)).ShouldBe(new PeriodRates(0.06m, 0.01m));
    }

    [Fact]
    public void Independent_random_with_a_fraction_of_one_half_equals_average()
    {
        var interest = Rate.Range(0.013m, 0.087m);
        var inflation = Rate.Range(-0.01m, 0.045m);

        new ScenarioRateSelector(Scenario.Random, new StubRandomSource(0.5m), RateMovement.Independent)
            .StartPath(Period.Year).Next(interest, inflation)
            .ShouldBe(new ScenarioRateSelector(Scenario.Average).StartPath(Period.Year).Next(interest, inflation));
    }

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void Every_scenario_returns_a_fixed_rate_as_it_is(Scenario scenario) =>
        new ScenarioRateSelector(scenario, new StubRandomSource(0.7m)).StartPath(Period.Year)
            .Next(Rate.Fixed(0.035m), Rate.Fixed(0.021m))
            .ShouldBe(new PeriodRates(0.035m, 0.021m));

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void Scenario_is_the_one_it_was_created_for(Scenario scenario) =>
        new ScenarioRateSelector(scenario).Scenario.ShouldBe(scenario);

    [Fact]
    public void Movement_defaults_to_the_default_movement() =>
        new ScenarioRateSelector(Scenario.Random).Movement.ShouldBe(RateMovement.Default);

    [Fact]
    public void Movement_is_the_one_it_was_created_with()
    {
        var movement = new RateMovement { Correlation = 0.3m, Persistence = 0.4m };

        new ScenarioRateSelector(Scenario.Random, movement: movement).Movement.ShouldBeSameAs(movement);
    }

    [Fact]
    public void An_undefined_scenario_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new ScenarioRateSelector((Scenario)42));

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void Starting_a_path_rejects_an_undefined_period(Scenario scenario) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new ScenarioRateSelector(scenario).StartPath((Period)42));

    private static PeriodRates FirstRates(ScenarioRateSelector selector) =>
        selector.StartPath(Period.Year).Next(Interest, Inflation);
}
