namespace InterestEngine.Pension.Tests;

// A summary of several years of a pension: its contributions, payouts and their tax figures are summed, its running
// totals and advantage come from the last year, the alternative is summarized the same way, and the return is compounded
// over the whole span, not per year. The generated runs are taxed under the Dutch rules from 2026.
public class SummaryTests
{
    /// <summary>The magnitude of the figures, for comparing them to 20 significant digits.</summary>
    private const decimal Scale = 250_000m;

    private const int Years = 16;

    private static readonly Dictionary<string, Rule> PensionRules = new()
    {
        [nameof(PensionPeriodResult.Contribution)] = Rule.Sum,
        [nameof(PensionPeriodResult.Payout)] = Rule.Sum,
        [nameof(PensionPeriodResult.TotalContributions)] = Rule.Last,
        [nameof(PensionPeriodResult.TotalPayouts)] = Rule.Last,
        [nameof(PensionPeriodResult.DeductedContribution)] = Rule.Sum,
        [nameof(PensionPeriodResult.TaxRefund)] = Rule.Sum,
        [nameof(PensionPeriodResult.NetContribution)] = Rule.Sum,
        [nameof(PensionPeriodResult.PayoutTax)] = Rule.Sum,
        [nameof(PensionPeriodResult.NetPayout)] = Rule.Sum,
        [nameof(PensionPeriodResult.TotalTaxRefunds)] = Rule.Last,
        [nameof(PensionPeriodResult.TotalPayoutTax)] = Rule.Last,
        [nameof(PensionPeriodResult.TotalNetPayouts)] = Rule.Last,
        [nameof(PensionPeriodResult.Advantage)] = Rule.Last,
    };

    private static readonly Dictionary<string, Rule> RouteRules = new()
    {
        [nameof(PotPeriodResult.Contribution)] = Rule.Sum,
        [nameof(PotPeriodResult.Payout)] = Rule.Sum,
        [nameof(PotPeriodResult.TotalContributions)] = Rule.Last,
        [nameof(PotPeriodResult.TotalPayouts)] = Rule.Last,
        [nameof(PotPeriodResult.Tax)] = Rule.Sum,
        [nameof(PotPeriodResult.TotalTax)] = Rule.Last,
        [nameof(PotPeriodResult.NetPayout)] = Rule.Sum,
        [nameof(PotPeriodResult.TotalNetPayouts)] = Rule.Last,
        [nameof(PotPeriodResult.DeferredTax)] = Rule.Last,
    };

    /// <summary>The accumulation and payout years: payouts from the start, or after ten years of saving.</summary>
    public static TheoryData<int, int> Runs => new() { { 0, 16 }, { 10, 6 } };

    [Fact]
    public void Combines_every_figure_by_its_rule()
    {
        var first = new PensionPeriodResult(Summaries.Figures(1), new PotPeriodResult(Summaries.Figures(1)));
        var second = new PensionPeriodResult(Summaries.Figures(2), new PotPeriodResult(Summaries.Figures(2)));
        Summaries.GiveDistinctAmounts(first, second);

        new[] { first, second }.Summarize().ShouldFollowRules(first, second, PensionRules);
    }

    [Fact]
    public void Combines_every_figure_of_a_route_by_its_rule()
    {
        var first = new PotPeriodResult(Summaries.Figures(1));
        var second = new PotPeriodResult(Summaries.Figures(2));
        Summaries.GiveDistinctAmounts(first, second);

        new[] { first, second }.Summarize().ShouldFollowRules(first, second, RouteRules);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_summed_figure_is_the_sum_of_its_years(int accumulationYears, int payoutYears)
    {
        var results = Pension(accumulationYears, payoutYears);

        foreach (var (from, to) in Summaries.SpansOf(Years))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.Contribution.ShouldBeApproximately(span.Summed(result => result.Contribution), Scale);
            summary.Payout.ShouldBeApproximately(span.Summed(result => result.Payout), Scale);
            summary.DeductedContribution.ShouldBeApproximately(span.Summed(result => result.DeductedContribution), Scale);
            summary.TaxRefund.ShouldBeApproximately(span.Summed(result => result.TaxRefund), Scale);
            summary.NetContribution.ShouldBeApproximately(span.Summed(result => result.NetContribution), Scale);
            summary.PayoutTax.ShouldBeApproximately(span.Summed(result => result.PayoutTax), Scale);
            summary.NetPayout.ShouldBeApproximately(span.Summed(result => result.NetPayout), Scale);
            summary.Interest.ShouldBeApproximately(span.Summed(result => result.Interest), Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Figures_of_a_moment_come_from_the_last_year(int accumulationYears, int payoutYears)
    {
        var results = Pension(accumulationYears, payoutYears);

        foreach (var (from, to) in Summaries.SpansOf(Years))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.OpeningBalance.ShouldBe(span[0].OpeningBalance);
            summary.ClosingBalance.ShouldBe(span[^1].ClosingBalance);
            summary.TotalContributions.ShouldBe(span[^1].TotalContributions);
            summary.TotalPayouts.ShouldBe(span[^1].TotalPayouts);
            summary.TotalTaxRefunds.ShouldBe(span[^1].TotalTaxRefunds);
            summary.TotalPayoutTax.ShouldBe(span[^1].TotalPayoutTax);
            summary.TotalNetPayouts.ShouldBe(span[^1].TotalNetPayouts);
            summary.Advantage.ShouldBe(span[^1].Advantage);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void From_the_first_year_the_money_adds_up_to_the_running_totals(int accumulationYears, int payoutYears)
    {
        var results = Pension(accumulationYears, payoutYears);

        for (var to = 1; to <= Years; to++)
        {
            var summary = results.Span(1, to).Summarize();
            var last = results[to - 1];

            summary.Contribution.ShouldBeApproximately(last.TotalContributions, Scale);
            summary.Payout.ShouldBeApproximately(last.TotalPayouts, Scale);
            summary.TaxRefund.ShouldBeApproximately(last.TotalTaxRefunds, Scale);
            summary.PayoutTax.ShouldBeApproximately(last.TotalPayoutTax, Scale);
            summary.NetPayout.ShouldBeApproximately(last.TotalNetPayouts, Scale);
            summary.Alternative.Tax.ShouldBeApproximately(last.Alternative.TotalTax, Scale);
            summary.Alternative.NetPayout.ShouldBeApproximately(last.Alternative.TotalNetPayouts, Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_alternative_is_summarized_as_a_route(int accumulationYears, int payoutYears)
    {
        var results = Pension(accumulationYears, payoutYears);

        foreach (var (from, to) in Summaries.SpansOf(Years))
        {
            var span = results.Span(from, to);

            span.Summarize().Alternative.ShouldBe(span.Select(result => result.Alternative).Summarize());
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_advantage_is_still_what_the_pension_paid_out_more_after_tax(int accumulationYears, int payoutYears)
    {
        var summary = Pension(accumulationYears, payoutYears).Summarize();

        summary.Advantage.Nominal.ShouldBeApproximately(
            summary.NetPayout.Nominal - summary.Alternative.NetPayout.Nominal,
            Scale);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Summarizing_summaries_gives_the_summary_of_the_years(int accumulationYears, int payoutYears)
    {
        var results = Pension(accumulationYears, payoutYears);
        var whole = results.Summarize();

        var fourYearly = results.Chunk(4).Select(years => years.Summarize()).Summarize();

        fourYearly.ShouldMatch(whole, Scale);
        fourYearly.Alternative.ShouldMatch(whole.Alternative, Scale);
        fourYearly.Alternative.TaxPosition.ShouldBe(whole.Alternative.TaxPosition);
    }

    [Fact]
    public void The_return_is_compounded_over_the_years()
    {
        var tenYears = Pensions.Calculator(0.05m, accumulationYears: 10, payoutYears: 5, contribution: 1_000m)
            .CalculatePeriods(0m, 10)
            .Summarize();

        tenYears.InterestRate.ShouldBeApproximately(DecimalMath.Pow(1.05m, 10) - 1m);
        tenYears.Alternative.InterestRate.ShouldBeApproximately(DecimalMath.Pow(1.05m, 10) - 1m);
    }

    [Fact]
    public void Every_scenario_and_run_is_summarized_on_its_own()
    {
        var options = Options(accumulationYears: 10, payoutYears: 6) with
        {
            AnnualInterestRate = Rate.Range(0.01m, 0.07m),
            AnnualInflationRate = Rate.Range(0m, 0.04m),
        };
        var periods = Pensions.Scenarios(options, 0.3m, 0.7m, 0.1m).CalculatePeriods(5_000m, Years);

        var summary = periods.Summarize();

        summary.Minimum.ShouldBe(periods.Select(period => period.Minimum).Summarize());
        summary.Maximum.ShouldBe(periods.Select(period => period.Maximum).Summarize());
        summary.Average.ShouldBe(periods.Select(period => period.Average).Summarize());
        summary.Random.ShouldBe(periods.Select(period => period.Random).Summarize());
    }

    private static IReadOnlyList<PensionPeriodResult> Pension(int accumulationYears, int payoutYears) =>
        new PensionCalculator(Options(accumulationYears, payoutYears)).CalculatePeriods(5_000m, Years);

    /// <summary>
    /// A pension at 5 % with 2 % inflation and a contribution of €6,000 that rises 2 % a year, taxed under
    /// the Dutch rules of 2026, from that year, for an owner who earns €45,000 until 2031 and €20,000 from the state
    /// pension age in 2032; the alternative holds real estate.
    /// </summary>
    private static PensionOptions Options(int accumulationYears, int payoutYears) =>
        Pensions.Options(
            0.05m,
            accumulationYears,
            payoutYears,
            contribution: 6_000m,
            annualContributionIncrease: 0.02m,
            annualInflationRate: 0.02m) with
        {
            AlternativeAssetClass = AssetClass.RealEstate,
            Taxation = new Taxation
            {
                System = TaxSystemPresets.For(Country.Netherlands, 2026),
                StartYear = 2026,
                Income = [new Income { Amount = 45_000m, UntilYear = 2031 }, new Income { FromYear = 2032, Amount = 20_000m }],
                StatePensionYear = 2032,
                PensionAccrual = 1_000m,
            },
        };
}
