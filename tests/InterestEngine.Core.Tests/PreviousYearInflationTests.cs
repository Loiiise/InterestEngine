namespace InterestEngine.Core.Tests;

// The context tells a specialised engine the inflation of the year before the one a period falls in, so it can raise an
// amount once a year, such as a contribution linked to inflation. These engines take rates per period, so a monthly
// engine is given monthly inflation, unless it has an AnnualRateSelector.
public class PreviousYearInflationTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    [Theory]
    [MemberData(nameof(Periods))]
    public void Is_0_throughout_the_first_year(Period period)
    {
        var engine = Recording(0.1m, period);

        engine.CalculatePeriods(1_000m, period.PeriodsPerYear());

        engine.Contexts.ShouldAllBe(context => context.PreviousYearInflationRate == 0m);
    }

    [Theory]
    [MemberData(nameof(Periods))]
    public void Without_inflation_it_is_0(Period period)
    {
        var engine = Recording(period: period);

        engine.CalculatePeriods(1_000m, 3 * period.PeriodsPerYear());

        engine.Contexts.ShouldAllBe(context => context.PreviousYearInflationRate == 0m);
    }

    [Fact]
    public void A_yearly_engine_reports_the_inflation_of_the_period_before()
    {
        var engine = Recording();

        engine.CalculatePeriods(1_000m, Inflation(0.1m, 0.05m, -0.02m, 0.2m));

        engine.Contexts.Select(context => context.PreviousYearInflationRate).ShouldBe([0m, 0.1m, 0.05m, -0.02m]);
    }

    [Fact]
    public void A_monthly_engine_reports_the_twelve_months_of_the_year_before_compounded()
    {
        var engine = Recording(period: Period.Month);

        // 1 % a month in the first year and 2 % a month in the second; 1.01^12 is exact in decimal.
        engine.CalculatePeriods(
            1_000m,
            Inflation([.. Enumerable.Repeat(0.01m, 12), .. Enumerable.Repeat(0.02m, 12), 0m]));

        var firstYear = DecimalMath.Pow(1.01m, 12) - 1m;
        var rates = engine.Contexts.Select(context => context.PreviousYearInflationRate).ToArray();
        rates.Take(12).ShouldAllBe(rate => rate == 0m);
        rates.Skip(12).Take(12).ShouldAllBe(rate => rate == firstYear);
        rates[24].ShouldBeApproximately(DecimalMath.Pow(1.02m, 12) - 1m);
    }

    [Fact]
    public void Inflation_during_a_year_counts_from_the_next_year()
    {
        var engine = Recording(period: Period.Month);

        // 10 % in month 6 and 20 % in month 18; no inflation in the other months.
        var inflation = new decimal[25];
        inflation[5] = 0.1m;
        inflation[17] = 0.2m;
        engine.CalculatePeriods(1_000m, Inflation(inflation));

        var rates = engine.Contexts.Select(context => context.PreviousYearInflationRate).ToArray();
        rates.Take(12).ShouldAllBe(rate => rate == 0m);
        rates.Skip(12).Take(12).ShouldAllBe(rate => rate == 0.1m);
        rates[24].ShouldBe(0.2m);
    }

    [Fact]
    public void Follows_the_inflation_passed_in_instead_of_the_options()
    {
        var engine = Recording(inflationRate: 0.02m);

        engine.CalculatePeriods(
            1_000m,
            [new PeriodInput(), new PeriodInput { InflationRate = Rate.Fixed(0.1m) }, new PeriodInput(), new PeriodInput()]);

        engine.Contexts.Select(context => context.PreviousYearInflationRate).ShouldBe([0m, 0.02m, 0.1m, 0.02m]);
    }

    [Fact]
    public void With_an_annual_rate_selector_a_monthly_engine_reports_the_annual_inflation()
    {
        var engine = new ContributionEngine(
            Engines.Options(0.05m, inflationRate: 0.1m, period: Period.Month),
            contribution: 0m,
            new AnnualRateSelector());

        engine.CalculatePeriods(1_000m, 36);

        foreach (var context in engine.Contexts.Skip(12))
        {
            context.PreviousYearInflationRate.ShouldBeApproximately(0.1m);
        }
    }

    [Fact]
    public void Each_scenario_reports_its_own_inflation()
    {
        var options = new InterestEngineOptions
        {
            Period = Period.Year,
            InterestRate = Rate.Fixed(0.05m),
            InflationRate = Rate.Range(0.01m, 0.03m),
        };
        var engines = new Dictionary<Scenario, ContributionEngine>();
        var engine = new ScenarioInterestEngine<ContributionPeriodResult>(
            selector =>
            {
                var recording = new ContributionEngine(options, contribution: 0m, selector);
                engines[selector.ShouldBeOfType<ScenarioRateSelector>().Scenario] = recording;
                return recording;
            },
            new StubRandomSource(0.25m),
            Engines.SingleRun);

        engine.CalculatePeriods(1_000m, 2);

        engines[Scenario.Minimum].Contexts[1].PreviousYearInflationRate.ShouldBe(0.03m);
        engines[Scenario.Maximum].Contexts[1].PreviousYearInflationRate.ShouldBe(0.01m);
        engines[Scenario.Average].Contexts[1].PreviousYearInflationRate.ShouldBe(0.02m);
        engines[Scenario.Random].Contexts[1].PreviousYearInflationRate.ShouldBe(0.015m);
    }

    /// <summary>An engine without contributions that records every context it is given.</summary>
    private static ContributionEngine Recording(decimal? inflationRate = null, Period period = Period.Year) =>
        new(Engines.Options(0.05m, inflationRate, period), contribution: 0m);

    /// <summary>One input per period, each with its own inflation.</summary>
    private static PeriodInput[] Inflation(params decimal[] rates) =>
        [.. rates.Select(rate => new PeriodInput { InflationRate = Rate.Fixed(rate) })];
}
