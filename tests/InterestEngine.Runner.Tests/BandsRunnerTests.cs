using InterestEngine.CompoundInterest;
using InterestEngine.Plan;

namespace InterestEngine.Runner.Tests;

// Asking a runner for bands besides the standard ones: measured in every report, and only with enough runs for them.
// The compound interest runner stands in for the four engines, which share the machinery; the plan has its own figures.
public class BandsRunnerTests
{
    /// <summary>One standard deviation either side of a normal distribution's mean: 63 runs put ten beyond each edge.</summary>
    private static readonly Band OneSigma = Band.Of(68m);

    private static readonly RunnerOptions WithOneSigma = new() { Bands = [OneSigma] };

    [Fact]
    public async Task Without_bands_asked_for_a_report_measures_the_standard_ones()
    {
        var report = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 1), cancellationToken: Test.Ct);

        report.Scenarios.MeasuredBands.ShouldBe(Band.Standard);
        report.FinalBalance.Nominal.Bands.Select(edges => edges.Band).ShouldBe(Band.Standard);
    }

    [Fact]
    public async Task A_report_measures_the_bands_asked_for_besides_the_standard_ones_from_the_narrowest()
    {
        var options = new RunnerOptions { Bands = [Band.Of(99.9m), Band.Of(95m), OneSigma, Band.Of(95m)] };

        var report = await CompoundInterestRunner.RunAsync(Samples.FixedCompound(years: 1), options: options, cancellationToken: Test.Ct);

        report.Scenarios.MeasuredBands.ShouldBe([Band.Of(50m), OneSigma, Band.Of(80m), Band.Of(95m), Band.Of(99.9m)]);
        report.FinalBalance.Real.Bands.Select(edges => edges.Band).ShouldBe(report.Scenarios.MeasuredBands);
    }

    [Fact]
    public async Task Every_band_asked_for_comes_from_the_librarys_runs_at_every_recorded_period()
    {
        var settings = Samples.Compound(years: 2, runs: 100);

        var report = await CompoundInterestRunner.RunAsync(settings, options: WithOneSigma, cancellationToken: Test.Ct);

        var library = new ScenarioCompoundInterestCalculator(
                settings.ToOptions(),
                new SystemRandomSource(settings.Scenarios.Seed),
                settings.Scenarios.ToRandomOptions())
            .CalculatePeriods(10_000m, 24);
        foreach (var figure in CompoundInterestReport.Figures)
        {
            var bands = report.Scenarios.Bands(figure);
            for (var index = 0; index < report.Scenarios.RecordedPeriods.Count; index++)
            {
                var period = report.Scenarios.RecordedPeriods[index];
                bands[index].ShouldBe(Expect.PercentilesOf(library[period - 1].RandomRuns, figure.Value, [OneSigma]));
            }
        }

        report.FinalBalance.ShouldBe(report.Scenarios.AtEnd(CompoundInterestReport.Balance));
    }

    [Fact]
    public async Task Asking_for_bands_doesnt_change_what_is_calculated()
    {
        var plain = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 2), cancellationToken: Test.Ct);

        var wider = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 2), options: WithOneSigma, cancellationToken: Test.Ct);

        wider.Scenarios.ExampleRun.ShouldBe(plain.Scenarios.ExampleRun);
        wider.Scenarios.Average.ShouldBe(plain.Scenarios.Average);
        wider.FinalBalance.Nominal.Median.ShouldBe(plain.FinalBalance.Nominal.Median);
        wider.FinalBalance.Nominal[Band.Wide].ShouldBe(plain.FinalBalance.Nominal[Band.Wide]);
    }

    [Fact]
    public async Task With_fixed_rates_every_band_asked_for_is_the_paths_value()
    {
        var options = new RunnerOptions { Bands = [Band.Of(99.9m)] };

        var report = await CompoundInterestRunner.RunAsync(Samples.FixedCompound(years: 2), options: options, cancellationToken: Test.Ct);

        var bands = report.Scenarios.Bands(CompoundInterestReport.Balance);
        for (var index = 0; index < report.Scenarios.RecordedPeriods.Count; index++)
        {
            var period = report.Scenarios.RecordedPeriods[index];
            bands[index].ShouldBe(Expect.Single(report.Scenarios.Average[period - 1].ClosingBalance, [Band.Of(99.9m)]));
        }
    }

    [Fact]
    public async Task Without_random_runs_every_band_asked_for_is_the_average_scenarios_value()
    {
        var options = new RunnerOptions { Bands = [Band.Of(99.9m)] };

        var report = await CompoundInterestRunner.RunAsync(Samples.ScenariosOnly(years: 2), options: options, cancellationToken: Test.Ct);

        report.FinalBalance.ShouldBe(Expect.Single(report.Scenarios.Average[^1].ClosingBalance, [Band.Of(99.9m)]));
    }

    [Fact]
    public async Task Too_few_runs_for_a_band_asked_for_are_refused_before_anything_is_calculated()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();
        var options = new RunnerOptions { Bands = [Band.Of(95m)] };

        var exception = await Test.ThrowsAsync<InvalidSettingsException>(() =>
            CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 399), progress, options, Test.Ct));

        exception.Issues.ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 400m)]);
        progress.Reports.ShouldBeEmpty();
    }

    [Fact]
    public async Task Too_few_runs_for_the_bands_are_refused_without_the_limits_too()
    {
        var options = new RunnerOptions { Bands = [Band.Of(95m)], CheckLimits = false };

        var exception = await Test.ThrowsAsync<InvalidSettingsException>(() =>
            CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 100), options: options, cancellationToken: Test.Ct));

        exception.Issues.ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 400m)]);
    }

    [Fact]
    public async Task Too_few_runs_for_the_standard_bands_are_refused()
    {
        var exception = await Test.ThrowsAsync<InvalidSettingsException>(() =>
            CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 99), cancellationToken: Test.Ct));

        exception.Issues.ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 100m)]);
    }

    [Fact]
    public async Task A_band_that_wasnt_made_with_its_coverage_is_refused() =>
        await Test.ThrowsAsync<ArgumentException>(() =>
            CompoundInterestRunner.RunAsync(Samples.Compound(years: 1), options: new RunnerOptions { Bands = [default] }, cancellationToken: Test.Ct));

    [Fact]
    public async Task A_provisional_report_measures_the_bands_asked_for_over_the_runs_done_so_far()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();
        var options = new RunnerOptions { Bands = [OneSigma], ProvisionalInterval = TimeSpan.Zero };
        await CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 101), progress, options, Test.Ct);

        var ofHundredRuns = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 100), options: WithOneSigma, cancellationToken: Test.Ct);

        progress.Reports.ShouldAllBe(report => report.Provisional!.Scenarios.MeasuredBands.SequenceEqual(ofHundredRuns.Scenarios.MeasuredBands));
        var provisional = progress.Reports[99].Provisional.ShouldNotBeNull();
        provisional.Scenarios.Bands(CompoundInterestReport.Balance).ShouldBe(ofHundredRuns.Scenarios.Bands(CompoundInterestReport.Balance));
    }

    [Fact]
    public async Task Every_engines_runner_measures_the_bands_asked_for()
    {
        var loan = await LoanRunner.RunAsync(Samples.RangedLoan(), options: WithOneSigma, cancellationToken: Test.Ct);
        var mortgage = await MortgageRunner.RunAsync(Samples.Mortgage(), options: WithOneSigma, cancellationToken: Test.Ct);
        var pension = await PensionRunner.RunAsync(Samples.Pension(), options: WithOneSigma, cancellationToken: Test.Ct);

        IReadOnlyList<Band> measured = [Band.Likely, OneSigma, Band.Wide];
        loan.Scenarios.MeasuredBands.ShouldBe(measured);
        loan.Scenarios.AtEnd(LoanReport.Figures[0]).Nominal.Bands.Select(edges => edges.Band).ShouldBe(measured);
        mortgage.Scenarios.MeasuredBands.ShouldBe(measured);
        mortgage.Scenarios.AtEnd(MortgageReport.Figures[0]).Nominal.Bands.Select(edges => edges.Band).ShouldBe(measured);
        pension.Scenarios.MeasuredBands.ShouldBe(measured);
        pension.Scenarios.AtEnd(PensionReport.Figures[0]).Nominal.Bands.Select(edges => edges.Band).ShouldBe(measured);
    }

    [Fact]
    public void Every_engines_settings_check_the_runs_for_the_bands_asked_for()
    {
        IEngineSettings[] pages = [Samples.Compound(), Samples.RangedLoan(), Samples.Mortgage(), Samples.Pension(), PlanSamples.Saver()];
        IReadOnlyList<Band> bands = [Band.Of(95m)];

        foreach (var page in pages)
        {
            page.Check().ShouldBeEmpty();
            page.Check(bands: bands).ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 400m)]);
            page.Check(limits: false, bands: bands).ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 400m)]);
        }
    }

    [Fact]
    public async Task A_plans_report_measures_the_bands_asked_for()
    {
        var report = await PlanRunner.RunAsync(PlanSamples.Saver(), options: WithOneSigma, cancellationToken: Test.Ct);

        report.Scenarios.MeasuredBands.ShouldBe([Band.Likely, OneSigma, Band.Wide]);
        report.FinalNetWorth.Nominal.Bands.Select(edges => edges.Band).ShouldBe(report.Scenarios.MeasuredBands);
    }

    [Fact]
    public async Task A_milestones_timing_measures_the_bands_asked_for_over_the_runs_that_reach_it()
    {
        var report = await PlanRunner.RunAsync(PlanSamples.Saver(), options: WithOneSigma, cancellationToken: Test.Ct);

        var library = PlanLibrary(report);
        var goal = report.Mapping.Milestones["goal"];
        var reached = Enumerable.Range(0, 100)
            .Select(run => library.FirstOrDefault(month => month.RandomRuns[run].Milestones.Contains(goal))?.RandomRuns[run].PeriodNumber)
            .Where(month => month is not null)
            .Select(month => (decimal)month!.Value)
            .ToArray();
        reached.Length.ShouldBe(100);
        report.Milestones.ShouldHaveSingleItem().Month.ShouldBe(Expect.PercentilesOf(new Distribution(reached), [OneSigma]));
    }

    [Fact]
    public async Task A_plans_total_taxes_measure_the_bands_asked_for()
    {
        var settings = PlanSamples.Example(years: 2);
        settings.StartingCash = 200_000m;

        var report = await PlanRunner.RunAsync(settings, options: WithOneSigma, cancellationToken: Test.Ct);

        var library = PlanLibrary(report);
        var nominal = Enumerable.Range(0, 100).Select(run => library.Sum(month => month.RandomRuns[run].Taxes.Nominal));
        var real = Enumerable.Range(0, 100).Select(run => library.Sum(month => month.RandomRuns[run].Taxes.Real));
        report.TotalTaxes.ShouldBe(new AmountPercentiles(
            Expect.PercentilesOf(new Distribution(nominal), [OneSigma]),
            Expect.PercentilesOf(new Distribution(real), [OneSigma])));
    }

    [Fact]
    public async Task With_fixed_rates_a_plans_milestone_and_taxes_are_every_band_asked_for()
    {
        var settings = PlanSamples.Saver(ranged: false);

        var report = await PlanRunner.RunAsync(settings, options: WithOneSigma, cancellationToken: Test.Ct);

        var goal = report.Mapping.Milestones["goal"];
        var path = report.Scenarios.Average;
        var month = path.First(result => result.Milestones.Contains(goal)).PeriodNumber;
        report.Milestones.ShouldBe([new MilestoneOutcome("goal", "Spaardoel", 1m, Expect.Single(month, [OneSigma]))]);
        report.TotalTaxes.ShouldBe(Expect.Single(
            new Amount(path.Sum(result => result.Taxes.Nominal), path.Sum(result => result.Taxes.Real)),
            [OneSigma]));
    }

    [Fact]
    public async Task Too_few_runs_for_a_plans_bands_are_refused()
    {
        var options = new RunnerOptions { Bands = [Band.Of(95m)] };

        var exception = await Test.ThrowsAsync<InvalidSettingsException>(() =>
            PlanRunner.RunAsync(PlanSamples.Saver(), options: options, cancellationToken: Test.Ct));

        exception.Issues.ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 400m)]);
    }

    [Fact]
    public async Task A_pension_without_years_of_saving_has_every_band_asked_for_at_retirement()
    {
        var settings = Samples.Pension();
        settings.AccumulationYears = 0;
        settings.StartingCapital = 50_000m;

        var report = await PensionRunner.RunAsync(settings, options: WithOneSigma, cancellationToken: Test.Ct);

        report.PotAtRetirement.ShouldBe(Expect.Single(new Amount(50_000m, 50_000m), [OneSigma]));
    }

    /// <summary>The library's scenario calculation of the plan the report was made from, with the same seed and runs.</summary>
    private static IReadOnlyList<ScenarioResult<PlanPeriodResult>> PlanLibrary(PlanReport report) =>
        new ScenarioPlanCalculator(
                report.Mapping.Options,
                new SystemRandomSource(report.Settings.Scenarios.Seed),
                report.Settings.Scenarios.ToRandomOptions())
            .CalculatePeriods(report.Settings.StartingCash, report.Settings.PeriodsToCalculate());
}
