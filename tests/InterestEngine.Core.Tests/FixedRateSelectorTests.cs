namespace InterestEngine.Core.Tests;

// The selector of every engine without one, and of the engines inside an engine built from others.
public class FixedRateSelectorTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    [Theory]
    [MemberData(nameof(Periods))]
    public void Returns_fixed_rates_as_they_are(Period period) =>
        FixedRateSelector.Instance.StartPath(period).Next(Rate.Fixed(0.05m), Rate.Fixed(-0.01m))
            .ShouldBe(new PeriodRates(0.05m, -0.01m));

    [Fact]
    public void Rejects_a_range_of_interest() =>
        Should.Throw<ArgumentException>(
                () => FixedRateSelector.Instance.StartPath(Period.Year).Next(Rate.Range(0.01m, 0.02m), Rate.Fixed(0m)))
            .ParamName.ShouldBe("interestRate");

    [Fact]
    public void Rejects_a_range_of_inflation() =>
        Should.Throw<ArgumentException>(
                () => FixedRateSelector.Instance.StartPath(Period.Year).Next(Rate.Fixed(0m), Rate.Range(0m, 0.02m)))
            .ParamName.ShouldBe("inflationRate");

    [Fact]
    public void An_engine_given_it_calculates_as_an_engine_without_a_selector()
    {
        var options = Engines.Options(0.01m, inflationRate: 0.02m, period: Period.Month);

        new StandardInterestEngine(options, FixedRateSelector.Instance).CalculatePeriods(1_000m, 12)
            .ShouldBe(new StandardInterestEngine(options).CalculatePeriods(1_000m, 12));
    }

    [Fact]
    public void An_engine_given_it_rejects_a_range_in_its_first_period()
    {
        var options = new InterestEngineOptions { Period = Period.Year, InterestRate = Rate.Range(0.01m, 0.05m) };
        var simulation = new StandardInterestEngine(options, FixedRateSelector.Instance).StartSimulation(1_000m);

        Should.Throw<ArgumentException>(() => simulation.Next());
        simulation.PeriodsCompleted.ShouldBe(0);
    }
}
