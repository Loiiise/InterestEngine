using System.Diagnostics.CodeAnalysis;

namespace InterestEngine.Core.Tests;

// A summary turns the results of consecutive periods into one result of the same type, as if they were one longer
// period: money that moves is summed, balances and running totals come from the first or the last period, and the rates
// are compounded over the whole span, Π(1 + rate) - 1, not per year.
public class SummarizeTests
{
    /// <summary>The magnitude of the generated figures, for comparing them to 20 significant digits.</summary>
    private const decimal Scale = 100_000m;

    public static TheoryData<decimal, decimal, int, decimal> Runs => Grid.Of(
        [1_000m, -250.5m],
        [0m, 0.0125m, -0.02m],
        [1, 7, 40],
        [0m, 0.025m]);

    public static TheoryData<int[]> PeriodsThatDoNotFollowOn =>
        new() { new[] { 1, 3 }, new[] { 2, 1 }, new[] { 1, 1 }, new[] { 1, 2, 4 } };

    [Fact]
    public void Rejects_null_results() =>
        Should.Throw<ArgumentNullException>(() => ((IEnumerable<PeriodResult>)null!).Summarize())
            .ParamName.ShouldBe("results");

    [Fact]
    public void Rejects_no_results() =>
        Should.Throw<ArgumentException>(() => Array.Empty<PeriodResult>().Summarize()).ParamName.ShouldBe("results");

    [Fact]
    public void Rejects_a_null_result() =>
        Should.Throw<ArgumentException>(() => new[] { Summaries.Figures(1), null! }.Summarize())
            .ParamName.ShouldBe("results");

    [Theory]
    [MemberData(nameof(PeriodsThatDoNotFollowOn))]
    public void Rejects_periods_that_do_not_follow_on(int[] periodNumbers) =>
        Should.Throw<ArgumentException>(() => periodNumbers.Select(number => Summaries.Figures(number)).Summarize())
            .ParamName.ShouldBe("results");

    [Fact]
    public void Rejects_a_period_a_summary_already_covers()
    {
        var year = Summaries.Figures(12, periodCount: 12);

        Should.Throw<ArgumentException>(() => new[] { year, Summaries.Figures(12) }.Summarize())
            .ParamName.ShouldBe("results");
        Should.Throw<ArgumentException>(() => new[] { year, Summaries.Figures(6) }.Summarize())
            .ParamName.ShouldBe("results");
        Should.Throw<ArgumentException>(() => new[] { year, Summaries.Figures(24, periodCount: 13) }.Summarize())
            .ParamName.ShouldBe("results");
    }

    [Fact]
    public void Rejects_the_random_runs_of_one_period()
    {
        // The runs of one period are a list of results too, but of the same period.
        var lastPeriod = ScenarioEngine().CalculatePeriods(1_000m, 5)[^1];

        Should.Throw<ArgumentException>(() => lastPeriod.RandomRuns.Summarize()).ParamName.ShouldBe("results");
    }

    [Fact]
    public void Rejects_results_of_different_types()
    {
        PeriodResult[] plainFirst = [Summaries.Figures(1), new FeeResult(Summaries.Figures(2))];
        PeriodResult[] plainLast = [new FeeResult(Summaries.Figures(1)), Summaries.Figures(2)];

        Should.Throw<ArgumentException>(() => plainFirst.Summarize()).ParamName.ShouldBe("results");
        Should.Throw<ArgumentException>(() => plainLast.Summarize()).ParamName.ShouldBe("results");
    }

    [Fact]
    public void A_derived_result_that_does_not_combine_its_own_figures_cannot_be_summarized()
    {
        // ContributionPeriodResult adds a figure without saying how it combines, so summing or keeping it would be a guess.
        var results = new ContributionEngine(Engines.Options(0.05m), contribution: 100m).CalculatePeriods(1_000m, 3);

        Should.Throw<NotSupportedException>(() => results.Summarize());
    }

    [Fact]
    public void A_single_result_is_its_own_summary()
    {
        var result = Summaries.Figures(4);

        new[] { result }.Summarize().ShouldBe(result);
    }

    [Fact]
    public void Money_that_moves_is_summed_and_balances_come_from_the_first_and_last_periods()
    {
        var first = Summaries.Figures(1);
        var second = Summaries.Figures(2);

        new[] { first, second }.Summarize().ShouldFollowRules(first, second, new Dictionary<string, Rule>());
    }

    [Fact]
    public void Takes_the_price_index_of_the_last_period()
    {
        PeriodResult[] results = [Summaries.Figures(1), Summaries.Figures(2), Summaries.Figures(3)];

        results.Summarize().PriceIndex.ShouldBe(results[^1].PriceIndex);
    }

    [Fact]
    public void Counts_the_periods_it_covers()
    {
        var summary = Enumerable.Range(5, 4).Select(number => Summaries.Figures(number)).Summarize();

        summary.PeriodNumber.ShouldBe(8);
        summary.PeriodCount.ShouldBe(4);
        summary.FirstPeriodNumber.ShouldBe(5);
    }

    [Fact]
    public void Accepts_summaries_of_periods_that_follow_on()
    {
        var firstYear = Summaries.Figures(12, periodCount: 12);

        var withAMonth = new[] { firstYear, Summaries.Figures(13) }.Summarize();
        var withAYear = new[] { firstYear, Summaries.Figures(24, periodCount: 12) }.Summarize();

        withAMonth.PeriodNumber.ShouldBe(13);
        withAMonth.PeriodCount.ShouldBe(13);
        withAYear.PeriodNumber.ShouldBe(24);
        withAYear.PeriodCount.ShouldBe(24);
        withAYear.FirstPeriodNumber.ShouldBe(1);
    }

    [Fact]
    public void Compounds_the_interest_rate_and_the_inflation()
    {
        PeriodResult[] results =
        [
            Summaries.Figures(1, interestRate: 0.1m, inflationRate: 0.05m),
            Summaries.Figures(2, interestRate: 0.2m, inflationRate: 0.1m),
            Summaries.Figures(3, interestRate: -0.5m, inflationRate: 0m),
        ];

        var summary = results.Summarize();

        summary.InterestRate.ShouldBe(-0.34m);      // 1.1 × 1.2 × 0.5 - 1
        summary.InflationRate.ShouldBe(0.155m);     // 1.05 × 1.1 × 1 - 1
        summary.RealInterestRate.ShouldBe(Oracle.FisherRate(-0.34m, 0.155m));
    }

    [Fact]
    public void A_year_of_months_has_the_rates_of_the_year()
    {
        // 2 % interest and 1 % inflation a month; 1.02^12 and 1.01^12 are exact in decimal.
        var year = Engines.Standard(0.02m, 0.01m, Period.Month).CalculatePeriods(1_000m, 12).Summarize();

        year.InterestRate.ShouldBe(DecimalMath.Pow(1.02m, 12) - 1m);
        year.InflationRate.ShouldBe(DecimalMath.Pow(1.01m, 12) - 1m);
        year.RealInterestRate.ShouldBe(Oracle.FisherRate(year.InterestRate, year.InflationRate));
    }

    [Fact]
    public void A_year_of_months_equals_one_yearly_period_at_the_rate_of_the_year()
    {
        var yearRate = DecimalMath.Pow(1.01m, 12) - 1m;
        var months = Engines.Standard(0.01m, 0.01m, Period.Month).CalculatePeriods(1_000m, 12).Summarize();
        var year = Engines.Standard(yearRate, yearRate, Period.Year).CalculatePeriods(1_000m, 1)[0];

        months.InterestRate.ShouldBe(year.InterestRate);
        months.InflationRate.ShouldBe(year.InflationRate);
        months.OpeningBalance.ShouldBe(year.OpeningBalance);
        months.ClosingBalance.ShouldBeApproximately(year.ClosingBalance);
        months.PriceIndex.ShouldBeApproximately(year.PriceIndex);

        // Each month's interest is deflated at the end of its month, the year's at the end of the year, so only the
        // nominal interest is the same.
        months.Interest.Nominal.ShouldBeApproximately(year.Interest.Nominal);
    }

    [Fact]
    public void The_rates_of_a_summary_cover_its_whole_span_not_one_year()
    {
        var thirtyYears = Engines.Standard(0.01m, period: Period.Month).CalculatePeriods(1_000m, 360).Summarize();

        thirtyYears.InterestRate.ShouldBeApproximately(DecimalMath.Pow(1.01m, 360) - 1m);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_summary_takes_its_balances_from_its_first_and_last_periods(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        var results = Results(amount, rate, periods, inflation);

        foreach (var (from, to) in Summaries.SpansOf(periods))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.PeriodNumber.ShouldBe(to);
            summary.PeriodCount.ShouldBe(to - from + 1);
            summary.FirstPeriodNumber.ShouldBe(from);
            summary.OpeningBalance.ShouldBe(span[0].OpeningBalance);
            summary.ClosingBalance.ShouldBe(span[^1].ClosingBalance);
            summary.PriceIndex.ShouldBe(span[^1].PriceIndex);
            summary.TotalAdjustments.ShouldBe(span[^1].TotalAdjustments);
            summary.TotalInterest.ShouldBe(span[^1].TotalInterest);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_summary_adds_up_the_money_of_its_periods(decimal amount, decimal rate, int periods, decimal inflation)
    {
        var results = Results(amount, rate, periods, inflation);

        foreach (var (from, to) in Summaries.SpansOf(periods))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.Adjustment.ShouldBeApproximately(span.Summed(result => result.Adjustment), Scale);
            summary.Interest.ShouldBeApproximately(span.Summed(result => result.Interest), Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void From_the_first_period_the_money_adds_up_to_the_running_totals(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        var results = Results(amount, rate, periods, inflation);

        for (var to = 1; to <= periods; to++)
        {
            var summary = results.Span(1, to).Summarize();

            summary.Adjustment.ShouldBeApproximately(results[to - 1].TotalAdjustments, Scale);
            summary.Interest.ShouldBeApproximately(results[to - 1].TotalInterest, Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Over_a_later_span_the_money_is_what_the_running_totals_grew_by(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        var results = Results(amount, rate, periods, inflation);

        foreach (var (from, to) in Summaries.SpansOf(periods))
        {
            var summary = results.Span(from, to).Summarize();

            summary.Adjustment.ShouldBeApproximately(results.Growth(from, to, result => result.TotalAdjustments), Scale);
            summary.Interest.ShouldBeApproximately(results.Growth(from, to, result => result.TotalInterest), Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Opening_balance_plus_adjustment_plus_interest_is_the_closing_balance(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        var results = Results(amount, rate, periods, inflation);

        foreach (var (from, to) in Summaries.SpansOf(periods))
        {
            var summary = results.Span(from, to).Summarize();

            summary.ClosingBalance.Nominal.ShouldBeApproximately(
                summary.OpeningBalance.Nominal + summary.Adjustment.Nominal + summary.Interest.Nominal,
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_rates_are_those_of_the_periods_compounded(decimal amount, decimal rate, int periods, decimal inflation)
    {
        var results = Results(amount, rate, periods, inflation);

        foreach (var (from, to) in Summaries.SpansOf(periods))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.InterestRate.ShouldBeApproximately(span.Compounded(result => result.InterestRate));
            summary.InflationRate.ShouldBeApproximately(span.Compounded(result => result.InflationRate));
            summary.RealInterestRate.ShouldBe(Oracle.FisherRate(summary.InterestRate, summary.InflationRate));
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Summarizing_summaries_gives_the_summary_of_the_periods(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        var results = Results(amount, rate, periods, inflation);
        var whole = results.Summarize();

        foreach (var size in new[] { 1, 3, 12 })
        {
            results.Chunk(size).Select(chunk => chunk.Summarize()).Summarize().ShouldMatch(whole, Scale);
        }
    }

    [Fact]
    public void Every_scenario_and_every_run_is_summarized_along_its_own_path()
    {
        var periods = ScenarioEngine().CalculatePeriods(1_000m, 10);

        var summary = periods.Summarize();

        summary.Minimum.ShouldBe(periods.Select(period => period.Minimum).Summarize());
        summary.Maximum.ShouldBe(periods.Select(period => period.Maximum).Summarize());
        summary.Average.ShouldBe(periods.Select(period => period.Average).Summarize());
        summary.RandomRuns.Count.ShouldBe(3);
        for (var run = 0; run < 3; run++)
        {
            summary.RandomRuns[run].ShouldBe(periods.Select(period => period.RandomRuns[run]).Summarize());
        }
    }

    [Fact]
    public void A_distribution_over_a_summary_is_one_over_whole_runs()
    {
        var periods = ScenarioEngine().CalculatePeriods(1_000m, 10);

        var interestOfWholeRuns = periods.Summarize().RandomRuns.Distribution(run => run.Interest.Nominal).Values;
        var totalInterest = periods[^1].RandomRuns.Distribution(run => run.TotalInterest.Nominal).Values;

        interestOfWholeRuns.Count.ShouldBe(totalInterest.Count);
        for (var index = 0; index < totalInterest.Count; index++)
        {
            interestOfWholeRuns[index].ShouldBeApproximately(totalInterest[index], Scale);
        }
    }

    [Fact]
    public void A_single_scenario_result_is_its_own_summary()
    {
        var period = ScenarioEngine().CalculatePeriods(1_000m, 4)[3];

        new[] { period }.Summarize().ShouldBe(period);
    }

    [Fact]
    public void Rejects_null_scenario_results() =>
        Should.Throw<ArgumentNullException>(() => ((IEnumerable<ScenarioResult<PeriodResult>>)null!).Summarize())
            .ParamName.ShouldBe("results");

    [Fact]
    public void Rejects_no_scenario_results() =>
        Should.Throw<ArgumentException>(() => Array.Empty<ScenarioResult<PeriodResult>>().Summarize())
            .ParamName.ShouldBe("results");

    [Fact]
    public void Rejects_a_null_scenario_result()
    {
        var first = ScenarioEngine().CalculatePeriods(1_000m, 1)[0];

        Should.Throw<ArgumentException>(() => new[] { first, null! }.Summarize()).ParamName.ShouldBe("results");
    }

    [Fact]
    public void Rejects_scenario_results_with_different_numbers_of_runs()
    {
        var one = Scenario(Summaries.Figures(1), runs: 1);
        var two = Scenario(Summaries.Figures(2), runs: 2);

        Should.Throw<ArgumentException>(() => new[] { one, two }.Summarize()).ParamName.ShouldBe("results");
    }

    [Fact]
    public void Rejects_scenario_results_that_do_not_follow_on()
    {
        var periods = ScenarioEngine().CalculatePeriods(1_000m, 2);

        Should.Throw<ArgumentException>(() => new[] { periods[1], periods[0] }.Summarize())
            .ParamName.ShouldBe("results");
    }

    [Fact]
    public void The_result_of_another_engine_combines_its_own_figures_too()
    {
        var results = new FeeEngine(Engines.Options(0.05m, 0.02m)).CalculatePeriods(1_000m, 5);

        var summary = results.Summarize();

        summary.Fee.ShouldBe(new Amount(5m, 2.5m));
        summary.Level.ShouldBe(5m);
        summary.ClosingBalance.ShouldBe(results[^1].ClosingBalance);
        summary.Interest.ShouldBeApproximately(results.Summed(result => result.Interest));
    }

    [Fact]
    public void Results_seen_as_period_results_combine_as_their_own_type()
    {
        // An engine made of other engines holds the results of its inner engines as period results.
        IReadOnlyList<PeriodResult> results = new FeeEngine(Engines.Options(0.05m)).CalculatePeriods(1_000m, 3);

        var summary = results.Summarize();

        summary.ShouldBeOfType<FeeResult>().Fee.ShouldBe(new Amount(3m, 1.5m));
    }

    /// <summary>Calculates a generated run with adjustments, and inflation and interest that change per period.</summary>
    private static IReadOnlyList<PeriodResult> Results(decimal amount, decimal rate, int periods, decimal inflation) =>
        Engines.Standard(rate, inflation == 0m ? null : inflation).CalculatePeriods(
            amount,
            [
                .. Enumerable.Range(1, periods).Select(period => new PeriodInput
                {
                    AdjustmentAtStart = period * 10m,
                    AdjustmentAtEnd = -period,
                    InflationRate = period % 2 == 0 ? Rate.Fixed(0.03m) : null,
                    InterestRate = period % 3 == 0 ? Rate.Fixed(0.04m) : null,
                }),
            ]);

    /// <summary>A yearly scenario engine with ranges and three independent random runs that draw different fractions.</summary>
    private static ScenarioInterestEngine ScenarioEngine() =>
        new(
            new InterestEngineOptions
            {
                Period = Period.Year,
                InterestRate = Rate.Range(-0.02m, 0.08m),
                InflationRate = Rate.Range(0m, 0.04m),
            },
            new StubRandomSource(0.1m, 0.9m, 0.4m, 0.7m, 0.2m, 0.6m, 0.3m, 0.8m),
            Engines.Runs(3));

    /// <summary>A scenario result in which every scenario and run has the same result.</summary>
    private static ScenarioResult<PeriodResult> Scenario(PeriodResult result, int runs) =>
        new(result, result, result, new RandomRuns<PeriodResult>(Enumerable.Repeat(result, runs)));

    /// <summary>
    /// The result of another engine, with a figure that moves in the period (summed) and a level (the last one's), the
    /// way an engine outside this library adds its own figures.
    /// </summary>
    private sealed record FeeResult : PeriodResult
    {
        [SetsRequiredMembers]
        public FeeResult(PeriodResult figures)
            : base(figures)
        {
        }

        public Amount Fee { get; init; }

        public decimal Level { get; init; }

        protected override FeeResult Combine(PeriodResult next)
        {
            var later = (FeeResult)next;
            return new FeeResult(base.Combine(next)) { Fee = Fee + later.Fee, Level = later.Level };
        }
    }

    /// <summary>An engine that charges a fee of 1 at the start of every period and reports its period as its level.</summary>
    private sealed class FeeEngine(InterestEngineOptions options) : InterestEngineBase<FeeResult>(options)
    {
        protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context) => new(AtStart: -1m, AtEnd: 0m);

        protected override FeeResult CreateResult(PeriodResult result, PeriodContext context, PeriodAdjustment scheduled) =>
            new(result) { Fee = new Amount(1m, 0.5m), Level = result.PeriodNumber };
    }
}
