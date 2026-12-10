using InterestEngine.Plan;

namespace InterestEngine.Runner.Tests;

// Calculating the plan page: one path with fixed rates; with a range the library's scenarios and runs, with net worth
// bands, each milestone's chance and timing, and the taxes over whole runs.
public class PlanRunnerTests
{
    [Fact]
    public async Task Fixed_rates_give_one_path_equal_to_the_plan_calculators_own()
    {
        var settings = PlanSamples.Saver(ranged: false);

        var report = await PlanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.HasRanges.ShouldBeFalse();
        report.Scenarios.Average.ShouldBe(new PlanCalculator(report.Mapping.Options).CalculatePeriods(1_000m, 24));
    }

    [Fact]
    public async Task The_mapping_is_the_settings_mapping()
    {
        var report = await PlanRunner.RunAsync(PlanSamples.Saver(), cancellationToken: Test.Ct);

        report.Mapping.Accounts.Keys.ShouldBe(["savings"]);
        report.Mapping.Milestones.Keys.ShouldBe(["goal"]);
        report.Mapping.Options.Accounts.Single().ShouldBeSameAs(report.Mapping.Accounts["savings"]);
    }

    [Fact]
    public async Task With_a_range_the_scenarios_and_runs_are_the_librarys()
    {
        var settings = PlanSamples.Saver(runs: 100);

        var report = await PlanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        var options = report.Mapping.Options;
        report.Scenarios.Minimum.ShouldBe(new PlanCalculator(options, new ScenarioRateSelector(Scenario.Minimum)).CalculatePeriods(1_000m, 24));
        report.Scenarios.Maximum.ShouldBe(new PlanCalculator(options, new ScenarioRateSelector(Scenario.Maximum)).CalculatePeriods(1_000m, 24));
        report.Scenarios.Average.ShouldBe(new PlanCalculator(options, new ScenarioRateSelector(Scenario.Average)).CalculatePeriods(1_000m, 24));
        var library = Library(report);
        report.Scenarios.ExampleRun.ShouldBe(library.Select(month => month.RandomRuns[0]));
        report.Scenarios.RecordedPeriods.ShouldBe(Enumerable.Range(1, 24));
        var bands = report.Scenarios.Bands(PlanReport.NetWorth);
        for (var index = 0; index < 24; index++)
        {
            bands[index].ShouldBe(Expect.PercentilesOf(library[index].RandomRuns, PlanReport.NetWorth.Value));
        }

        report.FinalNetWorth.ShouldBe(report.Scenarios.AtEnd(PlanReport.NetWorth));
    }

    [Fact]
    public async Task A_milestones_chance_and_timing_come_from_the_runs()
    {
        var report = await PlanRunner.RunAsync(PlanSamples.Saver(runs: 100), cancellationToken: Test.Ct);

        var library = Library(report);
        var goal = report.Mapping.Milestones["goal"];
        var reached = Enumerable.Range(0, 100)
            .Select(run => library.FirstOrDefault(month => month.RandomRuns[run].Milestones.Contains(goal))?.RandomRuns[run].PeriodNumber)
            .Where(month => month is not null)
            .Select(month => (decimal)month!.Value)
            .ToArray();
        var outcome = report.Milestones.ShouldHaveSingleItem();
        (outcome.Id, outcome.Name).ShouldBe(("goal", "Spaardoel"));
        outcome.Share.ShouldBe(reached.Length / 100m);
        outcome.Month.ShouldBe(Expect.PercentilesOf(new Distribution(reached)));
        outcome.Share.ShouldBe(1m);
    }

    [Fact]
    public async Task With_fixed_rates_a_milestone_that_is_reached_is_certain_in_its_month()
    {
        var report = await PlanRunner.RunAsync(PlanSamples.Saver(ranged: false), cancellationToken: Test.Ct);

        var goal = report.Mapping.Milestones["goal"];
        var month = report.Scenarios.Average.First(result => result.Milestones.Contains(goal)).PeriodNumber;
        report.Milestones.ShouldBe([new MilestoneOutcome("goal", "Spaardoel", 1m, Expect.Single(month))]);
    }

    [Fact]
    public async Task Without_random_runs_the_milestones_and_taxes_are_the_average_scenarios()
    {
        var settings = PlanSamples.Saver();
        settings.Scenarios.IncludeRandomRuns = false;

        var report = await PlanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.HasRanges.ShouldBeTrue();
        report.Scenarios.HasRandomRuns.ShouldBeFalse();
        var goal = report.Mapping.Milestones["goal"];
        var path = report.Scenarios.Average;
        var month = path.First(result => result.Milestones.Contains(goal)).PeriodNumber;
        report.Milestones.ShouldBe([new MilestoneOutcome("goal", "Spaardoel", 1m, Expect.Single(month))]);
        report.TotalTaxes.ShouldBe(Expect.Single(new Amount(path.Sum(result => result.Taxes.Nominal), path.Sum(result => result.Taxes.Real))));
    }

    [Fact]
    public async Task The_month_a_path_reaches_a_milestone_is_its_first_month_with_it()
    {
        var settings = PlanSamples.Saver();
        settings.Scenarios.IncludeRandomRuns = false;

        var report = await PlanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        var goal = report.Mapping.Milestones["goal"];
        foreach (var path in new[] { report.Scenarios.Minimum!, report.Scenarios.Average, report.Scenarios.Maximum! })
        {
            report.MonthReached(path, "goal").ShouldBe(path.First(result => result.Milestones.Contains(goal)).PeriodNumber);
        }
    }

    [Fact]
    public async Task A_path_that_never_reaches_a_milestone_has_no_month_for_it()
    {
        var report = await PlanRunner.RunAsync(PlanSamples.Example(years: 1, runs: 100), cancellationToken: Test.Ct);

        report.MonthReached(report.Scenarios.Average, "house").ShouldBeNull();
    }

    [Fact]
    public async Task The_month_of_a_milestone_the_plan_doesnt_have_is_refused()
    {
        var report = await PlanRunner.RunAsync(PlanSamples.Saver(runs: 100), cancellationToken: Test.Ct);

        Test.Throws<KeyNotFoundException>(() => report.MonthReached(report.Scenarios.Average, "nope"));
    }

    [Fact]
    public async Task A_milestone_that_is_never_reached_has_no_month()
    {
        var report = await PlanRunner.RunAsync(PlanSamples.Example(years: 1, runs: 100), cancellationToken: Test.Ct);

        report.Milestones.ShouldBe([
            new MilestoneOutcome("goal", "Spaardoel", 0m, null),
            new MilestoneOutcome("house", "Huis gekocht", 0m, null),
        ]);
    }

    [Fact]
    public async Task The_total_taxes_are_every_runs_taxes_added_up()
    {
        // Enough cash for box 3 and to buy the house at once, so there are taxes and refunds to add up.
        var settings = PlanSamples.Example(years: 2, runs: 100);
        settings.StartingCash = 200_000m;

        var report = await PlanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        var library = Library(report);
        var nominal = Enumerable.Range(0, 100).Select(run => library.Sum(month => month.RandomRuns[run].Taxes.Nominal));
        var real = Enumerable.Range(0, 100).Select(run => library.Sum(month => month.RandomRuns[run].Taxes.Real));
        report.TotalTaxes.ShouldBe(new AmountPercentiles(
            Expect.PercentilesOf(new Distribution(nominal)),
            Expect.PercentilesOf(new Distribution(real))));
        report.TotalTaxes.Nominal.Median.ShouldNotBe(0m);
    }

    [Fact]
    public async Task With_fixed_rates_the_total_taxes_are_the_paths()
    {
        var settings = PlanSamples.Example(years: 2);
        settings.StartingCash = 200_000m;
        settings.Inflation = Samples.Fixed(0.02m);
        settings.Savings().Return = Samples.Fixed(0.02m);
        settings.Investments().Return = Samples.Fixed(0.05m);
        settings.Pension().Return = Samples.Fixed(0.05m);

        var report = await PlanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.HasRanges.ShouldBeFalse();
        var path = report.Scenarios.Average;
        report.TotalTaxes.ShouldBe(Expect.Single(new Amount(path.Sum(month => month.Taxes.Nominal), path.Sum(month => month.Taxes.Real))));
    }

    [Fact]
    public async Task A_plan_of_more_than_ten_years_records_every_year_end()
    {
        var report = await PlanRunner.RunAsync(PlanSamples.Saver(years: 12, runs: 100), cancellationToken: Test.Ct);

        report.Scenarios.RecordedPeriods.ShouldBe(Enumerable.Range(1, 12).Select(year => year * 12));
    }

    [Fact]
    public async Task A_provisional_report_is_the_report_of_the_runs_done_so_far()
    {
        var progress = new RecordingProgress<RunProgress<PlanReport>>();
        await PlanRunner.RunAsync(PlanSamples.Saver(runs: 101), progress, new RunnerOptions { ProvisionalInterval = TimeSpan.Zero }, Test.Ct);

        var ofHundredRuns = await PlanRunner.RunAsync(PlanSamples.Saver(runs: 100), cancellationToken: Test.Ct);

        progress.Reports.Select(report => report.RunsDone).ShouldBe(Enumerable.Range(1, 101));
        var provisional = progress.Reports[99].Provisional.ShouldNotBeNull();
        provisional.Scenarios.Bands(PlanReport.NetWorth).ShouldBe(ofHundredRuns.Scenarios.Bands(PlanReport.NetWorth));
        provisional.Milestones.ShouldBe(ofHundredRuns.Milestones);
        provisional.TotalTaxes.ShouldBe(ofHundredRuns.TotalTaxes);
    }

    [Fact]
    public async Task The_report_keeps_a_copy_and_a_snapshot_of_the_settings()
    {
        var settings = PlanSamples.Saver(runs: 100);
        var json = RunnerJson.Serialize(settings);

        var report = await PlanRunner.RunAsync(settings, cancellationToken: Test.Ct);
        settings.Years = 9;

        report.Snapshot.ShouldBe(json);
        report.Settings.ShouldNotBeSameAs(settings);
        report.Settings.Years.ShouldBe(2);
    }

    [Fact]
    public async Task Settings_with_problems_are_not_calculated()
    {
        var settings = PlanSamples.Saver();
        settings.Rules = [new SaveSetting { AccountId = "nope" }];

        var exception = await Test.ThrowsAsync<InvalidSettingsException>(() => PlanRunner.RunAsync(settings, cancellationToken: Test.Ct));

        exception.Issues.ShouldContain(new SettingsIssue("Rules[0].AccountId", IssueKind.UnknownReference));
    }

    [Fact]
    public async Task Settings_are_required() =>
        await Test.ThrowsAsync<ArgumentNullException>(() => PlanRunner.RunAsync(null!, cancellationToken: Test.Ct));

    /// <summary>The library's scenario calculation of the plan the report was made from, with the same seed and runs.</summary>
    private static IReadOnlyList<ScenarioResult<PlanPeriodResult>> Library(PlanReport report) =>
        new ScenarioPlanCalculator(
                report.Mapping.Options,
                new SystemRandomSource(report.Settings.Scenarios.Seed),
                report.Settings.Scenarios.ToRandomOptions())
            .CalculatePeriods(report.Settings.StartingCash, report.Settings.PeriodsToCalculate());
}
