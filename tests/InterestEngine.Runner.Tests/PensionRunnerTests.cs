using InterestEngine.Pension;

namespace InterestEngine.Runner.Tests;

// Calculating the pension page.
public class PensionRunnerTests
{
    [Fact]
    public async Task Fixed_rates_give_one_path_equal_to_the_calculators_own()
    {
        var settings = Samples.FixedPension();

        var report = await PensionRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.HasRanges.ShouldBeFalse();
        report.Scenarios.Average.ShouldBe(new PensionCalculator(settings.ToOptions()).CalculatePeriods(0m, 8));
    }

    [Fact]
    public async Task With_a_range_the_scenarios_and_runs_are_the_librarys()
    {
        var settings = Samples.Pension(runs: 100);

        var report = await PensionRunner.RunAsync(settings, cancellationToken: Test.Ct);

        var options = settings.ToOptions();
        report.Scenarios.Minimum.ShouldBe(new PensionCalculator(options, new ScenarioRateSelector(Scenario.Minimum)).CalculatePeriods(0m, 8));
        report.Scenarios.Maximum.ShouldBe(new PensionCalculator(options, new ScenarioRateSelector(Scenario.Maximum)).CalculatePeriods(0m, 8));
        report.Scenarios.Average.ShouldBe(new PensionCalculator(options, new ScenarioRateSelector(Scenario.Average)).CalculatePeriods(0m, 8));
        var library = new ScenarioPensionCalculator(options, new SystemRandomSource(settings.Scenarios.Seed), settings.Scenarios.ToRandomOptions())
            .CalculatePeriods(0m, 8);
        report.Scenarios.ExampleRun.ShouldBe(library.Select(result => result.RandomRuns[0]));
        report.Scenarios.RecordedPeriods.ShouldBe(Enumerable.Range(1, 8));
        foreach (var figure in PensionReport.Figures)
        {
            var bands = report.Scenarios.Bands(figure);
            for (var index = 0; index < 8; index++)
            {
                bands[index].ShouldBe(Expect.PercentilesOf(library[index].RandomRuns, figure.Value));
            }
        }
    }

    [Fact]
    public async Task The_pot_at_retirement_is_the_band_at_the_end_of_the_last_year_of_saving()
    {
        var report = await PensionRunner.RunAsync(Samples.Pension(runs: 100), cancellationToken: Test.Ct);

        report.PotAtRetirement.ShouldBe(report.Scenarios.Bands(PensionReport.Pot)[4]);
    }

    [Fact]
    public async Task Without_years_of_saving_the_pot_at_retirement_is_what_was_saved_already()
    {
        var settings = Samples.Pension(runs: 100);
        settings.AccumulationYears = 0;
        settings.StartingCapital = 80_000m;

        var report = await PensionRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.PotAtRetirement.ShouldBe(Expect.Single(new Amount(80_000m, 80_000m)));
    }

    [Fact]
    public async Task The_first_payout_comes_from_the_average_scenario()
    {
        var report = await PensionRunner.RunAsync(Samples.Pension(runs: 100), cancellationToken: Test.Ct);

        var firstPayoutYear = report.Scenarios.Average[5];
        report.FirstPayout.ShouldBe(firstPayoutYear.Payout.Nominal);
        report.FirstNetPayout.ShouldBe(firstPayoutYear.NetPayout.Nominal);
        report.FirstPayout.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public async Task The_advantage_is_the_band_at_the_end_and_the_refunds_the_average_scenarios()
    {
        var report = await PensionRunner.RunAsync(Samples.Pension(runs: 100), cancellationToken: Test.Ct);

        report.FinalAdvantage.ShouldBe(report.Scenarios.AtEnd(PensionReport.Advantage));
        report.TotalTaxRefunds.ShouldBe(report.Scenarios.Average[^1].TotalTaxRefunds.Nominal);
        report.TotalTaxRefunds.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public async Task Settings_with_problems_are_not_calculated()
    {
        var exception = await Test.ThrowsAsync<InvalidSettingsException>(() =>
            PensionRunner.RunAsync(new PensionSettings { PayoutYears = 0 }, cancellationToken: Test.Ct));

        exception.Issues.ShouldContain(new SettingsIssue("PayoutYears", IssueKind.MustBeAtLeast, 1m));
    }
}
