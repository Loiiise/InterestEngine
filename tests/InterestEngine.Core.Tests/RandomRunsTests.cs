namespace InterestEngine.Core.Tests;

public class RandomRunsTests
{
    [Fact]
    public void Requires_runs() =>
        Should.Throw<ArgumentNullException>(() => new RandomRuns<PeriodResult>(null!));

    [Fact]
    public void Rejects_an_empty_list_of_runs() =>
        Should.Throw<ArgumentException>(() => new RandomRuns<PeriodResult>([]));

    [Fact]
    public void Rejects_a_missing_run() =>
        Should.Throw<ArgumentException>(() =>
            new RandomRuns<PeriodResult>([TestResults.Create(1, balance: 1m), null!]));

    [Fact]
    public void Keeps_the_runs_in_order()
    {
        var first = TestResults.Create(1, balance: 1m);
        var second = TestResults.Create(1, balance: 2m);
        var third = TestResults.Create(1, balance: 3m);

        var runs = new RandomRuns<PeriodResult>([first, second, third]);

        runs.Count.ShouldBe(3);
        runs[0].ShouldBeSameAs(first);
        runs[1].ShouldBeSameAs(second);
        runs[2].ShouldBeSameAs(third);
        runs.ToArray().ShouldBe([first, second, third]);
    }

    [Fact]
    public void The_runs_are_copied()
    {
        var results = new List<PeriodResult> { TestResults.Create(1, balance: 1m) };
        var runs = new RandomRuns<PeriodResult>(results);

        results.Add(TestResults.Create(1, balance: 2m));

        runs.Count.ShouldBe(1);
    }

    [Fact]
    public void Distribution_takes_the_figure_from_every_run() =>
        Runs(3m, 1m, 2m).Distribution(result => result.ClosingBalance.Nominal).Values.ShouldBe([1m, 2m, 3m]);

    [Fact]
    public void Distribution_requires_a_figure() =>
        Should.Throw<ArgumentNullException>(() => Runs(1m).Distribution(null!));

    [Fact]
    public void Distribution_works_with_the_figures_of_a_specialised_result()
    {
        var runs = new RandomRuns<ContributionPeriodResult>(
        [
            new ContributionPeriodResult(TestResults.Create(1, balance: 1m)) { ScheduledContribution = 30m },
            new ContributionPeriodResult(TestResults.Create(1, balance: 1m)) { ScheduledContribution = 10m },
        ]);

        runs.Distribution(result => result.ScheduledContribution).Median.ShouldBe(20m);
    }

    // Shouldly compares collections item by item, so these call Equals directly.
    [Fact]
    public void Runs_with_equal_results_in_the_same_order_are_equal()
    {
        var first = Runs(1m, 2m);
        var second = Runs(1m, 2m);

        first.Equals(second).ShouldBeTrue();
        first.Equals((object)second).ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void Runs_in_another_order_or_number_are_not_equal()
    {
        var runs = Runs(1m, 2m);

        runs.Equals(Runs(2m, 1m)).ShouldBeFalse();
        runs.Equals(Runs(1m, 2m, 3m)).ShouldBeFalse();
        runs.Equals(Runs(1m)).ShouldBeFalse();
    }

    [Fact]
    public void Runs_are_not_equal_to_null_or_another_type()
    {
        var runs = Runs(1m);

        runs.Equals(null).ShouldBeFalse();
        runs.Equals((object?)null).ShouldBeFalse();
        runs.Equals("runs").ShouldBeFalse();
    }

    private static RandomRuns<PeriodResult> Runs(params decimal[] balances) =>
        new(balances.Select(balance => TestResults.Create(1, balance)));
}
