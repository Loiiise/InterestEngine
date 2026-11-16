namespace InterestEngine.Core.Tests;

public class ScenarioRateSelectorTests
{
    public static TheoryData<Scenario> Scenarios => [.. Enum.GetValues<Scenario>()];

    public static TheoryData<decimal> Fractions => [0m, 0.25m, 0.5m, 0.75m, 0.9999m];

    [Fact]
    public void Minimum_picks_the_lowest_interest_and_the_highest_inflation()
    {
        var selector = new ScenarioRateSelector(Scenario.Minimum);

        selector.SelectInterestRate(Rate.Range(0.02m, 0.06m)).ShouldBe(0.02m);
        selector.SelectInflationRate(Rate.Range(0.01m, 0.03m)).ShouldBe(0.03m);
    }

    [Fact]
    public void Maximum_picks_the_highest_interest_and_the_lowest_inflation()
    {
        var selector = new ScenarioRateSelector(Scenario.Maximum);

        selector.SelectInterestRate(Rate.Range(0.02m, 0.06m)).ShouldBe(0.06m);
        selector.SelectInflationRate(Rate.Range(0.01m, 0.03m)).ShouldBe(0.01m);
    }

    [Fact]
    public void Average_picks_the_midpoints()
    {
        var selector = new ScenarioRateSelector(Scenario.Average);

        selector.SelectInterestRate(Rate.Range(0.02m, 0.06m)).ShouldBe(0.04m);
        selector.SelectInflationRate(Rate.Range(0.01m, 0.03m)).ShouldBe(0.02m);
    }

    [Theory]
    [MemberData(nameof(Fractions))]
    public void Random_maps_the_random_fraction_onto_the_range(decimal fraction)
    {
        var selector = new ScenarioRateSelector(Scenario.Random, new StubRandomSource(fraction));

        selector.SelectInterestRate(Rate.Range(0.02m, 0.06m)).ShouldBe(0.02m + 0.04m * fraction);
        selector.SelectInflationRate(Rate.Range(0.01m, 0.03m)).ShouldBe(0.01m + 0.02m * fraction);
    }

    [Fact]
    public void Random_draws_a_new_value_on_every_call()
    {
        var selector = new ScenarioRateSelector(Scenario.Random, new StubRandomSource(0m, 0.5m, 0.25m));
        var rate = Rate.Range(0m, 0.1m);

        selector.SelectInterestRate(rate).ShouldBe(0m);
        selector.SelectInterestRate(rate).ShouldBe(0.05m);
        selector.SelectInterestRate(rate).ShouldBe(0.025m);
    }

    [Fact]
    public void Random_with_a_fraction_of_one_half_equals_average()
    {
        var random = new ScenarioRateSelector(Scenario.Random, new StubRandomSource(0.5m));
        var average = new ScenarioRateSelector(Scenario.Average);
        var interest = Rate.Range(0.013m, 0.087m);
        var inflation = Rate.Range(-0.01m, 0.045m);

        random.SelectInterestRate(interest).ShouldBe(average.SelectInterestRate(interest));
        random.SelectInflationRate(inflation).ShouldBe(average.SelectInflationRate(inflation));
    }

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void Every_scenario_returns_a_fixed_rate_as_it_is(Scenario scenario)
    {
        var selector = new ScenarioRateSelector(scenario, new StubRandomSource(0.7m));

        selector.SelectInterestRate(Rate.Fixed(0.035m)).ShouldBe(0.035m);
        selector.SelectInflationRate(Rate.Fixed(0.021m)).ShouldBe(0.021m);
    }

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void Scenario_is_the_one_it_was_created_for(Scenario scenario) =>
        new ScenarioRateSelector(scenario).Scenario.ShouldBe(scenario);

    [Fact]
    public void An_undefined_scenario_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new ScenarioRateSelector((Scenario)42));
}
