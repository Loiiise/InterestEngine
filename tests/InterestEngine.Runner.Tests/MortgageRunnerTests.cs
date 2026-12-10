using InterestEngine.Mortgage;

namespace InterestEngine.Runner.Tests;

// Calculating the mortgage page.
public class MortgageRunnerTests
{
    [Fact]
    public async Task Fixed_rates_give_one_path_equal_to_the_calculators_own()
    {
        var settings = Samples.FixedMortgage(years: 5);

        var report = await MortgageRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.HasRanges.ShouldBeFalse();
        report.Scenarios.Average.ShouldBe(new MortgageCalculator(settings.ToOptions()).CalculatePeriods(350_000m, 60));
    }

    [Fact]
    public async Task An_untaxed_mortgage_is_calculated_without_the_deduction()
    {
        var settings = Samples.FixedMortgage(years: 2);
        settings.Taxed = false;

        var report = await MortgageRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.Average.ShouldBe(new MortgageCalculator(settings.ToOptions()).CalculatePeriods(350_000m, 24));
        report.TotalTaxBenefit.ShouldBe(Expect.Single(new Amount(0m, 0m)));
    }

    [Fact]
    public async Task With_a_range_the_scenarios_and_runs_are_the_librarys()
    {
        var settings = Samples.Mortgage(years: 12, runs: 100);

        var report = await MortgageRunner.RunAsync(settings, cancellationToken: Test.Ct);

        var options = settings.ToOptions();
        report.Scenarios.Minimum.ShouldBe(new MortgageCalculator(options, new ScenarioRateSelector(Scenario.Minimum)).CalculatePeriods(350_000m, 144));
        report.Scenarios.Maximum.ShouldBe(new MortgageCalculator(options, new ScenarioRateSelector(Scenario.Maximum)).CalculatePeriods(350_000m, 144));
        report.Scenarios.Average.ShouldBe(new MortgageCalculator(options, new ScenarioRateSelector(Scenario.Average)).CalculatePeriods(350_000m, 144));
        var library = new ScenarioMortgageCalculator(options, new SystemRandomSource(settings.Scenarios.Seed), settings.Scenarios.ToRandomOptions())
            .CalculatePeriods(350_000m, 144);
        report.Scenarios.ExampleRun.ShouldBe(library.Select(result => result.RandomRuns[0]));
        report.Scenarios.RecordedPeriods.ShouldBe(Enumerable.Range(1, 12).Select(year => year * 12));
        foreach (var figure in MortgageReport.Figures)
        {
            var bands = report.Scenarios.Bands(figure);
            for (var index = 0; index < report.Scenarios.RecordedPeriods.Count; index++)
            {
                bands[index].ShouldBe(Expect.PercentilesOf(library[report.Scenarios.RecordedPeriods[index] - 1].RandomRuns, figure.Value));
            }
        }
    }

    [Fact]
    public async Task The_first_payment_and_the_first_years_net_cost_come_from_the_average_scenario()
    {
        var report = await MortgageRunner.RunAsync(Samples.Mortgage(years: 12, runs: 100), cancellationToken: Test.Ct);

        var firstYear = report.Scenarios.Average.Take(12).ToArray();
        report.FirstPayment.ShouldBe(firstYear[0].Payment.Nominal);
        report.FirstYearNetMonthlyPayment.ShouldBe(
            (firstYear.Sum(month => month.Payment.Nominal) - firstYear.Sum(month => month.TaxBenefit.Nominal)) / 12m);
    }

    [Fact]
    public async Task The_payment_after_the_fixed_period_is_the_band_at_the_first_recorded_month_after_it()
    {
        var report = await MortgageRunner.RunAsync(Samples.Mortgage(years: 12, runs: 100), cancellationToken: Test.Ct);

        // Fixed for 60 months; recorded at every year end, so month 72 is the first after it.
        var index = report.Scenarios.RecordedPeriods.ToList().IndexOf(72);
        report.PaymentAfterFixedPeriod.ShouldBe(report.Scenarios.Bands(MortgageReport.Payment)[index]);
    }

    [Fact]
    public async Task A_rate_fixed_for_the_whole_term_has_no_payment_after_the_fixed_period()
    {
        var settings = Samples.Mortgage(years: 12, runs: 100);
        settings.FixedRateMonths = null;

        var report = await MortgageRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.PaymentAfterFixedPeriod.ShouldBeNull();
    }

    [Fact]
    public async Task The_totals_and_the_equity_are_the_bands_at_the_end()
    {
        var report = await MortgageRunner.RunAsync(Samples.Mortgage(years: 12, runs: 100), cancellationToken: Test.Ct);

        report.TotalInterest.ShouldBe(report.Scenarios.AtEnd(MortgageReport.InterestPaid));
        report.TotalTaxBenefit.ShouldBe(report.Scenarios.AtEnd(MortgageReport.TaxBenefits));
        report.FinalEquity.ShouldBe(report.Scenarios.AtEnd(MortgageReport.Equity));
    }

    [Fact]
    public async Task The_report_keeps_a_snapshot_of_the_settings()
    {
        var settings = Samples.FixedMortgage(years: 1);

        var report = await MortgageRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Snapshot.ShouldBe(RunnerJson.Serialize(settings));
        report.Settings.ShouldNotBeSameAs(settings);
    }

    [Fact]
    public async Task Settings_with_problems_are_not_calculated()
    {
        var settings = new MortgageSettings { AdditionalParts = [new() { Principal = 400_000m }] };

        var exception = await Test.ThrowsAsync<InvalidSettingsException>(() => MortgageRunner.RunAsync(settings, cancellationToken: Test.Ct));

        exception.Issues.ShouldContain(new SettingsIssue("AdditionalParts", IssueKind.PartsExceedAmount));
    }
}
