using InterestEngine.CompoundInterest;

namespace InterestEngine.Runner.Tests;

// Calculating the compound interest page: one path with fixed rates; with a range the library's scenarios and runs,
// recorded as bands.
public class CompoundInterestRunnerTests
{
    [Fact]
    public async Task Fixed_rates_give_one_path_equal_to_the_calculators_own()
    {
        var settings = Samples.FixedCompound(years: 3);

        var report = await CompoundInterestRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.HasRanges.ShouldBeFalse();
        report.Scenarios.Runs.ShouldBe(0);
        report.Scenarios.Minimum.ShouldBeNull();
        report.Scenarios.Maximum.ShouldBeNull();
        report.Scenarios.ExampleRun.ShouldBeNull();
        report.Scenarios.Average.ShouldBe(new CompoundInterestCalculator(settings.ToOptions()).CalculatePeriods(10_000m, 36));
    }

    [Fact]
    public async Task A_taxed_pot_is_calculated_with_its_taxes()
    {
        var settings = Samples.FixedCompound(years: 2);
        settings.Taxed = true;
        settings.StartingAmount = 100_000m;

        var report = await CompoundInterestRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.Average.ShouldBe(new CompoundInterestCalculator(settings.ToOptions()).CalculatePeriods(100_000m, 24));
        report.Scenarios.Average[^1].TotalTax.Nominal.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public async Task With_fixed_rates_every_band_is_the_paths_value()
    {
        var report = await CompoundInterestRunner.RunAsync(Samples.FixedCompound(years: 3), cancellationToken: Test.Ct);

        var bands = report.Scenarios.Bands(CompoundInterestReport.Balance);
        for (var index = 0; index < report.Scenarios.RecordedPeriods.Count; index++)
        {
            var period = report.Scenarios.RecordedPeriods[index];
            bands[index].ShouldBe(Expect.Single(report.Scenarios.Average[period - 1].ClosingBalance));
        }
    }

    [Fact]
    public async Task With_a_range_the_three_scenarios_are_those_of_the_scenario_rate_selector()
    {
        var settings = Samples.Compound(years: 3, runs: 100);

        var report = await CompoundInterestRunner.RunAsync(settings, cancellationToken: Test.Ct);

        var options = settings.ToOptions();
        report.Scenarios.HasRanges.ShouldBeTrue();
        report.Scenarios.Minimum.ShouldBe(new CompoundInterestCalculator(options, new ScenarioRateSelector(Scenario.Minimum)).CalculatePeriods(10_000m, 36));
        report.Scenarios.Maximum.ShouldBe(new CompoundInterestCalculator(options, new ScenarioRateSelector(Scenario.Maximum)).CalculatePeriods(10_000m, 36));
        report.Scenarios.Average.ShouldBe(new CompoundInterestCalculator(options, new ScenarioRateSelector(Scenario.Average)).CalculatePeriods(10_000m, 36));
    }

    [Fact]
    public async Task Without_random_runs_a_range_gives_the_three_scenarios_alone()
    {
        var settings = Samples.ScenariosOnly(years: 3);

        var report = await CompoundInterestRunner.RunAsync(settings, cancellationToken: Test.Ct);

        var options = settings.ToOptions();
        report.Scenarios.HasRanges.ShouldBeTrue();
        report.Scenarios.HasRandomRuns.ShouldBeFalse();
        report.Scenarios.Runs.ShouldBe(0);
        report.Scenarios.ExampleRun.ShouldBeNull();
        report.Scenarios.Minimum.ShouldBe(new CompoundInterestCalculator(options, new ScenarioRateSelector(Scenario.Minimum)).CalculatePeriods(10_000m, 36));
        report.Scenarios.Maximum.ShouldBe(new CompoundInterestCalculator(options, new ScenarioRateSelector(Scenario.Maximum)).CalculatePeriods(10_000m, 36));
        report.Scenarios.Average.ShouldBe(new CompoundInterestCalculator(options, new ScenarioRateSelector(Scenario.Average)).CalculatePeriods(10_000m, 36));
    }

    [Fact]
    public async Task Without_random_runs_every_band_is_the_average_scenarios_value()
    {
        var report = await CompoundInterestRunner.RunAsync(Samples.ScenariosOnly(years: 3), cancellationToken: Test.Ct);

        foreach (var figure in CompoundInterestReport.Figures)
        {
            var bands = report.Scenarios.Bands(figure);
            for (var index = 0; index < report.Scenarios.RecordedPeriods.Count; index++)
            {
                var period = report.Scenarios.RecordedPeriods[index];
                bands[index].ShouldBe(Expect.Single(figure.Value(report.Scenarios.Average[period - 1])));
            }
        }

        report.FinalBalance.ShouldBe(Expect.Single(report.Scenarios.Average[^1].ClosingBalance));
    }

    [Fact]
    public async Task Without_random_runs_the_other_scenario_settings_are_not_used()
    {
        var settings = Samples.ScenariosOnly(years: 1);
        settings.Scenarios.Runs = 0;
        settings.Scenarios.Movement = (MovementKind)9;

        var report = await CompoundInterestRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.Average.Count.ShouldBe(12);
    }

    [Fact]
    public async Task The_random_runs_are_the_librarys_runs_with_the_same_seed()
    {
        var settings = Samples.Compound(years: 3, runs: 100);

        var report = await CompoundInterestRunner.RunAsync(settings, cancellationToken: Test.Ct);

        var library = new ScenarioCompoundInterestCalculator(
                settings.ToOptions(),
                new SystemRandomSource(settings.Scenarios.Seed),
                settings.Scenarios.ToRandomOptions())
            .CalculatePeriods(10_000m, 36);
        report.Scenarios.Runs.ShouldBe(100);
        report.Scenarios.HasRandomRuns.ShouldBeTrue();
        report.Scenarios.Seed.ShouldBe(settings.Scenarios.Seed);
        report.Scenarios.ExampleRun.ShouldBe(library.Select(result => result.RandomRuns[0]));
        foreach (var figure in CompoundInterestReport.Figures)
        {
            var bands = report.Scenarios.Bands(figure);
            for (var index = 0; index < report.Scenarios.RecordedPeriods.Count; index++)
            {
                var period = report.Scenarios.RecordedPeriods[index];
                bands[index].ShouldBe(Expect.PercentilesOf(library[period - 1].RandomRuns, figure.Value));
            }
        }
    }

    [Fact]
    public async Task A_monthly_calculation_of_ten_years_or_less_records_every_month()
    {
        var report = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 3, runs: 100), cancellationToken: Test.Ct);

        report.Scenarios.RecordedPeriods.ShouldBe(Enumerable.Range(1, 36));
    }

    [Fact]
    public async Task A_longer_monthly_calculation_records_every_year_end()
    {
        var report = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 11, runs: 100), cancellationToken: Test.Ct);

        report.Scenarios.RecordedPeriods.ShouldBe(Enumerable.Range(1, 11).Select(year => year * 12));
    }

    [Fact]
    public async Task A_yearly_calculation_records_every_year()
    {
        var settings = Samples.Compound(years: 12, runs: 100);
        settings.Period = Period.Year;

        var report = await CompoundInterestRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.RecordedPeriods.ShouldBe(Enumerable.Range(1, 12));
    }

    [Fact]
    public async Task Every_recorded_figure_has_a_band_per_recorded_period()
    {
        var report = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 3, runs: 100), cancellationToken: Test.Ct);

        foreach (var figure in CompoundInterestReport.Figures)
        {
            report.Scenarios.Bands(figure).Count.ShouldBe(report.Scenarios.RecordedPeriods.Count);
        }
    }

    [Fact]
    public async Task A_figure_the_report_doesnt_record_has_no_bands()
    {
        var report = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 100), cancellationToken: Test.Ct);
        var unknown = new Figure<CompoundInterestPeriodResult>("unknown", result => result.Tax);

        Test.Throws<KeyNotFoundException>(() => report.Scenarios.Bands(unknown));
    }

    [Fact]
    public async Task The_headline_figures_are_the_bands_at_the_end()
    {
        var report = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 3, runs: 100), cancellationToken: Test.Ct);

        report.Scenarios.AtEnd(CompoundInterestReport.Balance).ShouldBe(report.Scenarios.Bands(CompoundInterestReport.Balance)[^1]);
        report.FinalBalance.ShouldBe(report.Scenarios.AtEnd(CompoundInterestReport.Balance));
        report.InterestEarned.ShouldBe(report.Scenarios.AtEnd(CompoundInterestReport.Interest));
        report.TotalContributions.ShouldBe(report.Scenarios.AtEnd(CompoundInterestReport.Contributions));
    }

    [Fact]
    public async Task Yearly_rows_are_the_months_summarized_per_year()
    {
        var report = await CompoundInterestRunner.RunAsync(Samples.FixedCompound(years: 3), cancellationToken: Test.Ct);
        var months = report.Scenarios.Average;

        ScenarioReport<CompoundInterestPeriodResult>.Yearly(months, Period.Month)
            .ShouldBe(months.Chunk(12).Select(year => year.Summarize()));
        ScenarioReport<CompoundInterestPeriodResult>.Yearly(months.Take(30).ToArray(), Period.Month)
            .ShouldBe(months.Take(30).Chunk(12).Select(year => year.Summarize()));
    }

    [Fact]
    public async Task Yearly_rows_of_a_yearly_path_are_the_path_itself()
    {
        var settings = Samples.FixedCompound(years: 4);
        settings.Period = Period.Year;

        var report = await CompoundInterestRunner.RunAsync(settings, cancellationToken: Test.Ct);

        ScenarioReport<CompoundInterestPeriodResult>.Yearly(report.Scenarios.Average, Period.Year).ShouldBe(report.Scenarios.Average);
    }

    [Fact]
    public async Task The_report_keeps_a_copy_and_a_snapshot_of_the_settings()
    {
        var settings = Samples.Compound(years: 2, runs: 100);
        var json = RunnerJson.Serialize(settings);

        var report = await CompoundInterestRunner.RunAsync(settings, cancellationToken: Test.Ct);
        settings.Years = 9;

        report.Snapshot.ShouldBe(json);
        report.Settings.ShouldNotBeSameAs(settings);
        report.Settings.Years.ShouldBe(2);
    }

    [Fact]
    public async Task Settings_with_problems_are_not_calculated()
    {
        var exception = await Test.ThrowsAsync<InvalidSettingsException>(() =>
            CompoundInterestRunner.RunAsync(new CompoundInterestSettings { Years = 0 }, cancellationToken: Test.Ct));

        exception.Issues.ShouldContain(new SettingsIssue("Years", IssueKind.MustBeAtLeast, 1m));
    }

    [Fact]
    public async Task Settings_are_required() =>
        await Test.ThrowsAsync<ArgumentNullException>(() => CompoundInterestRunner.RunAsync(null!, cancellationToken: Test.Ct));
}
