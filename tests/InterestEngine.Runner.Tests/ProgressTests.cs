namespace InterestEngine.Runner.Tests;

// While a calculation runs: progress after every run, provisional reports that only sharpen, handing control back, and
// cancelling. The compound interest runner stands in for all four; they share the machinery.
public class ProgressTests
{
    private static readonly RunnerOptions NoProvisionalReports = new() { ProvisionalInterval = Timeout.InfiniteTimeSpan };

    private static readonly RunnerOptions ProvisionalAfterEveryRun = new() { ProvisionalInterval = TimeSpan.Zero };

    [Fact]
    public async Task Progress_is_reported_after_every_run_in_order()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();

        await CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 100), progress, NoProvisionalReports, Test.Ct);

        progress.Reports.Select(report => report.RunsDone).ShouldBe(Enumerable.Range(1, 100));
        progress.Reports.ShouldAllBe(report => report.TotalRuns == 100);
        progress.Reports.ShouldAllBe(report => report.Provisional == null);
    }

    [Fact]
    public async Task The_time_since_the_start_only_grows()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();

        await CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 100), progress, NoProvisionalReports, Test.Ct);

        progress.Reports.Select(report => report.Elapsed).ShouldBeInOrder(SortDirection.Ascending);
    }

    [Fact]
    public async Task Fixed_rates_have_no_runs_to_report()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();

        await CompoundInterestRunner.RunAsync(Samples.FixedCompound(years: 1), progress, NoProvisionalReports, Test.Ct);

        progress.Reports.ShouldBeEmpty();
    }

    [Fact]
    public async Task Without_random_runs_there_are_no_runs_to_report()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();

        await CompoundInterestRunner.RunAsync(Samples.ScenariosOnly(years: 1), progress, NoProvisionalReports, Test.Ct);

        progress.Reports.ShouldBeEmpty();
    }

    [Fact]
    public async Task With_an_interval_of_zero_every_progress_carries_a_provisional_report()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();

        await CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 100), progress, ProvisionalAfterEveryRun, Test.Ct);

        progress.Reports.ShouldAllBe(report => report.Provisional != null);
        progress.Reports.Select(report => report.Provisional!.Scenarios.Runs).ShouldBe(Enumerable.Range(1, 100));
    }

    [Fact]
    public async Task A_provisional_report_of_some_runs_is_the_report_of_that_many_runs()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();
        var final = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 2, runs: 101), progress, ProvisionalAfterEveryRun, Test.Ct);

        var ofHundredRuns = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 2, runs: 100), cancellationToken: Test.Ct);

        var provisional = progress.Reports[99].Provisional.ShouldNotBeNull();
        provisional.Scenarios.Runs.ShouldBe(100);
        provisional.Scenarios.ExampleRun.ShouldBe(final.Scenarios.ExampleRun);
        provisional.Scenarios.Average.ShouldBe(final.Scenarios.Average);
        foreach (var figure in CompoundInterestReport.Figures)
        {
            provisional.Scenarios.Bands(figure).ShouldBe(ofHundredRuns.Scenarios.Bands(figure));
        }
    }

    [Fact]
    public async Task The_last_provisional_report_is_the_final_report()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();

        var final = await CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 100), progress, ProvisionalAfterEveryRun, Test.Ct);

        var last = progress.Reports[^1].Provisional.ShouldNotBeNull();
        last.Scenarios.Bands(CompoundInterestReport.Balance).ShouldBe(final.Scenarios.Bands(CompoundInterestReport.Balance));
    }

    [Fact]
    public async Task The_runner_hands_control_back_while_it_runs()
    {
        // Big enough to take a while, so the task can't have finished by the time it is checked.
        var task = CompoundInterestRunner.RunAsync(
            Samples.Compound(years: 10, runs: 200),
            options: new RunnerOptions { YieldInterval = TimeSpan.Zero, ProvisionalInterval = Timeout.InfiniteTimeSpan },
            cancellationToken: Test.Ct);

        task.IsCompleted.ShouldBeFalse();
        (await task).Scenarios.Runs.ShouldBe(200);
    }

    [Fact]
    public async Task A_cancelled_calculation_stops_at_the_next_run()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Test.Ct);
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>(_ => cancellation.Cancel());

        await Test.ThrowsAsync<OperationCanceledException>(() =>
            CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 100), progress, NoProvisionalReports, cancellation.Token));

        progress.Reports.Count.ShouldBe(1);
    }

    [Fact]
    public async Task An_already_cancelled_calculation_calculates_nothing()
    {
        var progress = new RecordingProgress<RunProgress<CompoundInterestReport>>();

        await Test.ThrowsAsync<OperationCanceledException>(() =>
            CompoundInterestRunner.RunAsync(Samples.Compound(years: 1, runs: 100), progress, NoProvisionalReports, new CancellationToken(canceled: true)));

        progress.Reports.ShouldBeEmpty();
    }

    [Fact]
    public void The_share_done_and_the_time_left_follow_from_the_runs()
    {
        var halfway = new RunProgress<CompoundInterestReport>(50, 200, TimeSpan.FromSeconds(10), null);

        halfway.Fraction.ShouldBe(0.25);
        halfway.Remaining.ShouldBe(TimeSpan.FromSeconds(30));
        new RunProgress<CompoundInterestReport>(0, 200, TimeSpan.Zero, null).Remaining.ShouldBeNull();
    }
}
