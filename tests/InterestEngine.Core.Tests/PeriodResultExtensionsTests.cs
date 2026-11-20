namespace InterestEngine.Core.Tests;

// An engine that runs its own loop, such as one made of other engines, works out the inflation of the year before from
// its results so far: the figure InterestEngineBase puts in the PeriodContext of the next period.
public class PeriodResultExtensionsTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    [Fact]
    public void Rejects_null_results() =>
        Should.Throw<ArgumentNullException>(() =>
            ((IReadOnlyList<PeriodResult>)null!).PreviousYearInflationRate(Period.Year));

    [Fact]
    public void Rejects_an_undefined_period() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            Array.Empty<PeriodResult>().PreviousYearInflationRate((Period)42));

    [Theory]
    [MemberData(nameof(Periods))]
    public void Is_0_until_the_first_year_is_complete(Period period)
    {
        var results = Engines.Standard(0.05m, inflationRate: 0.1m, period: period)
            .CalculatePeriods(1_000m, period.PeriodsPerYear());

        for (var count = 0; count < results.Count; count++)
        {
            results.Take(count).ToArray().PreviousYearInflationRate(period).ShouldBe(0m);
        }
    }

    [Fact]
    public void After_a_yearly_period_it_is_that_periods_inflation()
    {
        var results = Engines.Standard(0.05m).CalculatePeriods(1_000m, Inflation(0.1m, 0.05m, -0.02m));

        results.Take(1).ToArray().PreviousYearInflationRate(Period.Year).ShouldBe(0.1m);
        results.Take(2).ToArray().PreviousYearInflationRate(Period.Year).ShouldBe(0.05m);
        results.PreviousYearInflationRate(Period.Year).ShouldBe(-0.02m);
    }

    [Fact]
    public void Monthly_it_is_the_twelve_months_of_the_year_before_compounded()
    {
        // 1 % a month in the first year and 2 % a month in the second; 1.01^12 is exact in decimal.
        var results = Engines.Standard(0.05m, period: Period.Month).CalculatePeriods(
            1_000m,
            Inflation([.. Enumerable.Repeat(0.01m, 12), .. Enumerable.Repeat(0.02m, 12)]));

        var firstYear = DecimalMath.Pow(1.01m, 12) - 1m;
        results.Take(12).ToArray().PreviousYearInflationRate(Period.Month).ShouldBe(firstYear);
        results.Take(18).ToArray().PreviousYearInflationRate(Period.Month).ShouldBe(firstYear);
        results.PreviousYearInflationRate(Period.Month).ShouldBeApproximately(DecimalMath.Pow(1.02m, 12) - 1m);
    }

    [Theory]
    [MemberData(nameof(Periods))]
    public void Equals_what_the_engine_gives_every_period(Period period)
    {
        var engine = new ContributionEngine(Engines.Options(0.05m, period: period), contribution: 100m);
        decimal[] rates = [0.01m, -0.005m, 0.02m, 0m, 0.03m, 0.004m, -0.01m];
        var inputs = Enumerable.Range(0, 3 * period.PeriodsPerYear() + 2)
            .Select(index => new PeriodInput { InflationRate = Rate.Fixed(rates[index % rates.Length]) })
            .ToArray();

        // The results of a specialised engine work too: a list of them is a list of period results.
        var results = engine.CalculatePeriods(1_000m, inputs);

        for (var count = 0; count < results.Count; count++)
        {
            results.Take(count).ToList().PreviousYearInflationRate(period)
                .ShouldBe(engine.Contexts[count].PreviousYearInflationRate);
        }
    }

    /// <summary>One input per period, each with its own inflation.</summary>
    private static PeriodInput[] Inflation(params decimal[] rates) =>
        [.. rates.Select(rate => new PeriodInput { InflationRate = Rate.Fixed(rate) })];
}
