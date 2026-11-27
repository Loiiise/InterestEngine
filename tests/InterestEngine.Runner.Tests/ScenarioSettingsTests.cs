namespace InterestEngine.Runner.Tests;

// The random runs of a calculation with a range: how many, the seed and the movement.
public class ScenarioSettingsTests
{
    public static TheoryData<int> RunsBelowOne => [0, -5];

    public static TheoryData<decimal, IssueKind, decimal> CorrelationsOutOfRange => new()
    {
        { -1.1m, IssueKind.MustBeAtLeast, -1m },
        { 1.1m, IssueKind.MustBeAtMost, 1m },
    };

    public static TheoryData<decimal, IssueKind, decimal> PersistencesOutOfRange => new()
    {
        { -0.1m, IssueKind.MustBeAtLeast, 0m },
        { 1.1m, IssueKind.MustBeAtMost, 1m },
    };

    [Fact]
    public void The_defaults_leave_the_random_runs_out() => new ScenarioSettings().IncludeRandomRuns.ShouldBeFalse();

    [Fact]
    public void The_defaults_are_1000_runs_from_seed_42_moving_like_markets()
    {
        var scenarios = new ScenarioSettings();

        scenarios.Runs.ShouldBe(1_000);
        scenarios.Seed.ShouldBe(42);
        scenarios.Movement.ShouldBe(MovementKind.Default);
        scenarios.Correlation.ShouldBe(RateMovement.Default.Correlation);
        scenarios.Persistence.ShouldBe(RateMovement.Default.Persistence);
    }

    [Fact]
    public void The_runs_go_to_the_random_options() =>
        new ScenarioSettings { Runs = 250 }.ToRandomOptions().Runs.ShouldBe(250);

    [Fact]
    public void The_default_movement_is_the_librarys_default() =>
        new ScenarioSettings { Movement = MovementKind.Default }.ToRandomOptions().Movement.ShouldBe(RateMovement.Default);

    [Fact]
    public void An_independent_movement_is_the_librarys_independent_movement() =>
        new ScenarioSettings { Movement = MovementKind.Independent }.ToRandomOptions().Movement
            .ShouldBe(RateMovement.Independent);

    [Fact]
    public void A_custom_movement_takes_its_correlation_and_persistence() =>
        new ScenarioSettings { Movement = MovementKind.Custom, Correlation = -0.3m, Persistence = 0.95m }
            .ToRandomOptions().Movement.ShouldBe(new RateMovement { Correlation = -0.3m, Persistence = 0.95m });

    [Fact]
    public void The_random_source_draws_like_a_source_with_the_seed()
    {
        var source = new ScenarioSettings { Seed = 123 }.ToRandomSource();
        var expected = new SystemRandomSource(seed: 123);

        Enumerable.Range(0, 10).Select(_ => source.NextFraction())
            .ShouldBe(Enumerable.Range(0, 10).Select(_ => expected.NextFraction()));
    }

    [Fact]
    public void Every_random_source_starts_from_the_seed()
    {
        var scenarios = new ScenarioSettings { Seed = 5 };
        var first = scenarios.ToRandomSource();
        var second = scenarios.ToRandomSource();

        first.NextFraction().ShouldBe(second.NextFraction());
    }

    [Theory]
    [MemberData(nameof(RunsBelowOne))]
    public void Check_reports_fewer_than_one_run(int runs) =>
        new ScenarioSettings { IncludeRandomRuns = true, Runs = runs }.Check("Scenarios")
            .ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.MustBeAtLeast, 1m)]);

    [Fact]
    public void Check_reports_more_runs_than_a_page_accepts() =>
        new ScenarioSettings { IncludeRandomRuns = true, Runs = ScenarioSettings.MaximumRuns + 1 }.Check("Scenarios")
            .ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.MustBeAtMost, ScenarioSettings.MaximumRuns)]);

    [Theory]
    [MemberData(nameof(CorrelationsOutOfRange))]
    public void Check_reports_a_custom_correlation_outside_minus_one_to_one(decimal correlation, IssueKind kind, decimal limit) =>
        new ScenarioSettings { IncludeRandomRuns = true, Movement = MovementKind.Custom, Correlation = correlation }.Check("Scenarios")
            .ShouldBe([new SettingsIssue("Scenarios.Correlation", kind, limit)]);

    [Theory]
    [MemberData(nameof(PersistencesOutOfRange))]
    public void Check_reports_a_custom_persistence_outside_zero_to_one(decimal persistence, IssueKind kind, decimal limit) =>
        new ScenarioSettings { IncludeRandomRuns = true, Movement = MovementKind.Custom, Persistence = persistence }.Check("Scenarios")
            .ShouldBe([new SettingsIssue("Scenarios.Persistence", kind, limit)]);

    [Fact]
    public void The_custom_values_are_only_checked_for_a_custom_movement() =>
        new ScenarioSettings { IncludeRandomRuns = true, Movement = MovementKind.Default, Correlation = 7m, Persistence = -7m }
            .Check("Scenarios").ShouldBeEmpty();

    [Fact]
    public void Without_random_runs_nothing_is_checked_as_nothing_is_used() =>
        new ScenarioSettings { Runs = 0, Movement = (MovementKind)9, Correlation = 7m }.Check("Scenarios").ShouldBeEmpty();

    [Fact]
    public void The_defaults_have_no_issues() =>
        new ScenarioSettings { IncludeRandomRuns = true }.Check("Scenarios").ShouldBeEmpty();

    [Fact]
    public void Settings_the_engine_would_reject_are_reported_first()
    {
        var scenarios = new ScenarioSettings { IncludeRandomRuns = true, Runs = 0, Movement = MovementKind.Custom, Correlation = 2m };

        scenarios.Check("Scenarios").Count.ShouldBe(2);
        Expect.Rejects(() => scenarios.ToRandomOptions());
    }
}
