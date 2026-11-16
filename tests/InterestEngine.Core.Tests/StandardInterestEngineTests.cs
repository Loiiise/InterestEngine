namespace InterestEngine.Core.Tests;

public class StandardInterestEngineTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    public static TheoryData<int> PeriodCountsBelowOne => [0, -1, int.MinValue];

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new StandardInterestEngine(null!));

    [Fact]
    public void Rejects_an_undefined_period() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new StandardInterestEngine(new InterestEngineOptions
        {
            Period = (Period)42,
            InterestRate = Rate.Fixed(0.05m),
        }));

    [Fact]
    public void Rejects_a_ranged_interest_rate_without_a_rate_selector() =>
        Should.Throw<ArgumentException>(() => new StandardInterestEngine(new InterestEngineOptions
        {
            Period = Period.Year,
            InterestRate = Rate.Range(0.01m, 0.02m),
        }));

    [Fact]
    public void Rejects_a_ranged_inflation_without_a_rate_selector() =>
        Should.Throw<ArgumentException>(() => new StandardInterestEngine(new InterestEngineOptions
        {
            Period = Period.Year,
            InterestRate = Rate.Fixed(0.05m),
            InflationRate = Rate.Range(0.01m, 0.02m),
        }));

    [Fact]
    public void Accepts_ranges_with_a_rate_selector() =>
        Should.NotThrow(() => new StandardInterestEngine(
            new InterestEngineOptions
            {
                Period = Period.Year,
                InterestRate = Rate.Range(0.01m, 0.02m),
                InflationRate = Rate.Range(0m, 0.03m),
            },
            new ScenarioRateSelector(Scenario.Average)));

    [Theory]
    [MemberData(nameof(Periods))]
    public void Period_comes_from_the_options(Period period) =>
        Engines.Standard(0.05m, period: period).Period.ShouldBe(period);

    [Theory]
    [MemberData(nameof(PeriodCountsBelowOne))]
    public void CalculateFinal_rejects_fewer_than_one_period(int periods) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Engines.Standard(0.05m).CalculateFinal(1_000m, periods));

    [Theory]
    [MemberData(nameof(PeriodCountsBelowOne))]
    public void CalculatePeriods_rejects_fewer_than_one_period(int periods) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Engines.Standard(0.05m).CalculatePeriods(1_000m, periods));

    [Fact]
    public void CalculateFinal_requires_inputs() =>
        Should.Throw<ArgumentNullException>(() =>
            Engines.Standard(0.05m).CalculateFinal(1_000m, (IReadOnlyList<PeriodInput>)null!));

    [Fact]
    public void CalculatePeriods_requires_inputs() =>
        Should.Throw<ArgumentNullException>(() =>
            Engines.Standard(0.05m).CalculatePeriods(1_000m, (IReadOnlyList<PeriodInput>)null!));

    [Fact]
    public void CalculateFinal_rejects_an_empty_list_of_inputs() =>
        Should.Throw<ArgumentException>(() =>
            Engines.Standard(0.05m).CalculateFinal(1_000m, Array.Empty<PeriodInput>()));

    [Fact]
    public void CalculatePeriods_rejects_an_empty_list_of_inputs() =>
        Should.Throw<ArgumentException>(() =>
            Engines.Standard(0.05m).CalculatePeriods(1_000m, Array.Empty<PeriodInput>()));

    [Fact]
    public void Next_rejects_a_ranged_interest_rate_without_a_rate_selector()
    {
        var simulation = Engines.Standard(0.05m).StartSimulation(1_000m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InterestRate = Rate.Range(0.01m, 0.02m) }));
    }

    [Fact]
    public void Next_rejects_a_ranged_inflation_without_a_rate_selector()
    {
        var simulation = Engines.Standard(0.05m).StartSimulation(1_000m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InflationRate = Rate.Range(0.01m, 0.02m) }));
    }

    [Fact]
    public void A_rate_selector_lets_the_engine_follow_one_scenario_through_ranges()
    {
        var engine = new StandardInterestEngine(
            new InterestEngineOptions
            {
                Period = Period.Year,
                InterestRate = Rate.Range(0.02m, 0.06m),
                InflationRate = Rate.Range(0.01m, 0.03m),
            },
            new ScenarioRateSelector(Scenario.Minimum));

        var result = engine.CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.02m);
        result.InflationRate.ShouldBe(0.03m);
        result.ClosingBalance.ShouldBe(new Amount(1_020m, 1_020m / 1.03m));
    }

    [Fact]
    public void Returns_plain_period_results() =>
        Engines.Standard(0.05m).CalculateFinal(1_000m, 1).GetType().ShouldBe(typeof(PeriodResult));
}
