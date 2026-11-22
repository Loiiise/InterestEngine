namespace InterestEngine.CompoundInterest.Tests;

// A summary of several periods of a pot: its contributions, shortfalls and taxes are summed, its total and deferred tax
// and its tax position come from the last period, and its rates are compounded over the whole span, not per year.
public class SummaryTests
{
    /// <summary>The magnitude of the figures, for comparing them to 20 significant digits.</summary>
    private const decimal Scale = 100_000m;

    private const int Years = 6;

    private static readonly Dictionary<string, Rule> Rules = new()
    {
        [nameof(CompoundInterestPeriodResult.Contribution)] = Rule.Sum,
        [nameof(CompoundInterestPeriodResult.Shortfall)] = Rule.Sum,
        [nameof(CompoundInterestPeriodResult.PlannedContribution)] = Rule.Sum,
        [nameof(CompoundInterestPeriodResult.Tax)] = Rule.Sum,
        [nameof(CompoundInterestPeriodResult.TotalTax)] = Rule.Last,
        [nameof(CompoundInterestPeriodResult.DeferredTax)] = Rule.Last,
    };

    /// <summary>A period, a yearly contribution (a withdrawal that runs the pot dry, nothing, or a deposit), and taxed or not.</summary>
    public static TheoryData<Period, decimal, bool> Runs => Grid.Of(
        Enum.GetValues<Period>(),
        [-600m, 0m, 1_200m],
        [false, true]);

    [Fact]
    public void Combines_every_figure_by_its_rule()
    {
        var first = new CompoundInterestPeriodResult(Summaries.Figures(1));
        var second = new CompoundInterestPeriodResult(Summaries.Figures(2));
        Summaries.GiveDistinctAmounts(first, second);

        new[] { first, second }.Summarize().ShouldFollowRules(first, second, Rules);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_summed_figure_is_the_sum_of_its_periods(Period period, decimal yearlyContribution, bool taxed)
    {
        var results = Pot(period, yearlyContribution, taxed);

        foreach (var (from, to) in Summaries.SpansOf(results.Count))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.Contribution.ShouldBeApproximately(span.Summed(result => result.Contribution), Scale);
            summary.Shortfall.ShouldBeApproximately(span.Summed(result => result.Shortfall), Scale);
            summary.PlannedContribution.ShouldBeApproximately(span.Summed(result => result.PlannedContribution), Scale);
            summary.Tax.ShouldBeApproximately(span.Summed(result => result.Tax), Scale);
            summary.Adjustment.ShouldBeApproximately(span.Summed(result => result.Adjustment), Scale);
            summary.Interest.ShouldBeApproximately(span.Summed(result => result.Interest), Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Figures_of_a_moment_come_from_the_last_period(Period period, decimal yearlyContribution, bool taxed)
    {
        var results = Pot(period, yearlyContribution, taxed);

        foreach (var (from, to) in Summaries.SpansOf(results.Count))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.OpeningBalance.ShouldBe(span[0].OpeningBalance);
            summary.ClosingBalance.ShouldBe(span[^1].ClosingBalance);
            summary.TotalTax.ShouldBe(span[^1].TotalTax);
            summary.DeferredTax.ShouldBe(span[^1].DeferredTax);
            summary.TaxPosition.ShouldBe(span[^1].TaxPosition);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void From_the_first_period_the_money_adds_up_to_the_running_totals(
        Period period,
        decimal yearlyContribution,
        bool taxed)
    {
        var results = Pot(period, yearlyContribution, taxed);

        for (var to = 1; to <= results.Count; to++)
        {
            var summary = results.Span(1, to).Summarize();

            summary.Tax.ShouldBeApproximately(results[to - 1].TotalTax, Scale);
            summary.Adjustment.ShouldBeApproximately(results[to - 1].TotalAdjustments, Scale);
            summary.Interest.ShouldBeApproximately(results[to - 1].TotalInterest, Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Over_a_later_span_the_tax_is_what_the_total_tax_grew_by(
        Period period,
        decimal yearlyContribution,
        bool taxed)
    {
        var results = Pot(period, yearlyContribution, taxed);

        foreach (var (from, to) in Summaries.SpansOf(results.Count))
        {
            results.Span(from, to).Summarize().Tax
                .ShouldBeApproximately(results.Growth(from, to, result => result.TotalTax), Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Opening_balance_plus_adjustment_plus_interest_is_the_closing_balance(
        Period period,
        decimal yearlyContribution,
        bool taxed)
    {
        var results = Pot(period, yearlyContribution, taxed);

        foreach (var (from, to) in Summaries.SpansOf(results.Count))
        {
            var summary = results.Span(from, to).Summarize();

            summary.ClosingBalance.Nominal.ShouldBeApproximately(
                summary.OpeningBalance.Nominal + summary.Adjustment.Nominal + summary.Interest.Nominal,
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Summarizing_the_years_gives_the_summary_of_the_periods(
        Period period,
        decimal yearlyContribution,
        bool taxed)
    {
        var results = Pot(period, yearlyContribution, taxed);
        var whole = results.Summarize();

        var years = results.Chunk(period.PeriodsPerYear()).Select(year => year.Summarize()).ToList();

        years.Count.ShouldBe(Years);
        years.Summarize().ShouldMatch(whole, Scale);
        years.Summarize().TaxPosition.ShouldBe(whole.TaxPosition);
    }

    [Fact]
    public void An_untaxed_summary_has_no_tax_position() =>
        Pot(Period.Month, 1_200m, taxed: false).Summarize().TaxPosition.ShouldBeNull();

    [Fact]
    public void A_year_of_months_earns_the_annual_rate()
    {
        var months = Calculators.Calculator(0.05m, Period.Month).CalculatePeriods(10_000m, 24);

        months.Span(1, 12).Summarize().InterestRate.ShouldBeApproximately(0.05m);
        months.Span(13, 24).Summarize().InterestRate.ShouldBeApproximately(0.05m);
        months.Summarize().InterestRate.ShouldBeApproximately(0.1025m);   // two years: 1.05² - 1, not 5 % a year
    }

    [Fact]
    public void A_year_of_months_without_contributions_equals_a_year()
    {
        var months = Calculators.Calculator(0.05m, Period.Month, annualInflationRate: 0.02m)
            .CalculatePeriods(10_000m, 12)
            .Summarize();
        var year = Calculators.Calculator(0.05m, Period.Year, annualInflationRate: 0.02m).CalculatePeriods(10_000m, 1)[0];

        months.InterestRate.ShouldBeApproximately(year.InterestRate);
        months.InflationRate.ShouldBeApproximately(year.InflationRate);
        months.RealInterestRate.ShouldBeApproximately(year.RealInterestRate);
        months.ClosingBalance.ShouldBeApproximately(year.ClosingBalance, Scale);
        months.PriceIndex.ShouldBeApproximately(year.PriceIndex);
        months.Interest.Nominal.ShouldBeApproximately(year.Interest.Nominal, Scale);
    }

    [Fact]
    public void A_year_of_monthly_contributions_adds_up_to_the_year()
    {
        var year = Calculators.Calculator(0.05m, Period.Month, contribution: 100m).CalculatePeriods(1_000m, 12).Summarize();

        year.Contribution.ShouldBe(new Amount(1_200m, 1_200m));
        year.PlannedContribution.ShouldBe(new Amount(1_200m, 1_200m));
        year.Shortfall.ShouldBe(default(Amount));
    }

    [Fact]
    public void A_pot_that_runs_dry_sums_its_shortfalls()
    {
        // Withdrawing 100 a month from 250 at 0 %: 100, 100, 50, then nothing.
        var summary = Calculators.Calculator(0m, Period.Month, contribution: -100m).CalculatePeriods(250m, 6).Summarize();

        summary.Contribution.ShouldBe(new Amount(-250m, -250m));
        summary.Shortfall.ShouldBe(new Amount(350m, 350m));
        summary.PlannedContribution.ShouldBe(new Amount(-600m, -600m));
        summary.ClosingBalance.ShouldBe(default(Amount));
    }

    [Fact]
    public void Every_scenario_and_run_is_summarized_on_its_own()
    {
        var periods = new ScenarioCompoundInterestCalculator(
                Calculators.Options(0m, Period.Month, contribution: 50m) with
                {
                    AnnualInterestRate = Rate.Range(0.01m, 0.07m),
                    AnnualInflationRate = Rate.Range(0m, 0.03m),
                },
                new StubRandomSource(0.2m, 0.8m, 0.5m, 0.1m, 0.9m),
                new RandomScenarioOptions { Runs = 2, Movement = RateMovement.Independent })
            .CalculatePeriods(1_000m, 24);

        var summary = periods.Summarize();

        summary.Minimum.ShouldBe(periods.Select(period => period.Minimum).Summarize());
        summary.Maximum.ShouldBe(periods.Select(period => period.Maximum).Summarize());
        summary.Average.ShouldBe(periods.Select(period => period.Average).Summarize());
        summary.RandomRuns[0].ShouldBe(periods.Select(period => period.RandomRuns[0]).Summarize());
        summary.RandomRuns[1].ShouldBe(periods.Select(period => period.RandomRuns[1]).Summarize());
    }

    /// <summary>
    /// Six years of a pot at 5 % with 2 % inflation and a contribution that rises 1 % a year. Taxed, it pays a wealth tax,
    /// a tax on the actual return until 2030 and one on realized gains from 2031, so the years cross the change.
    /// </summary>
    private static IReadOnlyList<CompoundInterestPeriodResult> Pot(Period period, decimal yearlyContribution, bool taxed)
    {
        var options = Calculators.Options(
            0.05m,
            period,
            contribution: yearlyContribution / period.PeriodsPerYear(),
            annualContributionIncrease: 0.01m,
            annualInflationRate: 0.02m);

        if (taxed)
        {
            options = options.TaxedWith(
                Taxes.Wealth(0.002m),
                Taxes.ActualReturn(0.3m, allowance: 5m, carryForwardLosses: true) with { UntilYear = 2030 },
                Taxes.RealizedGain(0.25m, allowance: 2m, carryForwardLosses: true) with { FromYear = 2031 });
        }

        return new CompoundInterestCalculator(options).CalculatePeriods(2_000m, Years * period.PeriodsPerYear());
    }
}
