namespace InterestEngine.Runner.Tests;

// The random runs of a calculation with a range: how many, the seed and the movement.
public class ScenarioSettingsTests
{
    public static TheoryData<int> TooFewRunsForTheStandardBands => [99, 1, 0, -5];

    /// <summary>A band, and the fewest runs that put ten beyond each of its edges, never fewer than the standard bands' 100.</summary>
    public static TheoryData<decimal, int> BandsAndTheirRuns => new()
    {
        { 50m, 100 },
        { 68m, 100 },
        { 80m, 100 },
        { 90m, 200 },
        { 95m, 400 },
        { 98m, 1_000 },
        { 99m, 2_000 },
        { 99.7m, 6_667 },
        { 99.9m, 20_000 },
    };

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
    [MemberData(nameof(TooFewRunsForTheStandardBands))]
    public void Check_reports_fewer_runs_than_the_standard_bands_need(int runs) =>
        new ScenarioSettings { IncludeRandomRuns = true, Runs = runs }.Check("Scenarios")
            .ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 100m)]);

    [Fact]
    public void A_hundred_runs_are_enough_for_the_standard_bands() =>
        new ScenarioSettings { IncludeRandomRuns = true, Runs = 100 }.Check("Scenarios").ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(BandsAndTheirRuns))]
    public void A_band_asked_for_needs_ten_runs_beyond_each_edge(decimal coverage, int runs)
    {
        IReadOnlyList<Band> bands = [Band.Of(coverage)];

        new ScenarioSettings { IncludeRandomRuns = true, Runs = runs }.Check("Scenarios", bands: bands).ShouldBeEmpty();
        new ScenarioSettings { IncludeRandomRuns = true, Runs = runs - 1 }.Check("Scenarios", bands: bands)
            .ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, runs)]);
    }

    [Theory]
    [MemberData(nameof(BandsAndTheirRuns))]
    public void The_runs_the_bands_need_are_a_rule_checked_without_the_limits_too(decimal coverage, int runs) =>
        new ScenarioSettings { IncludeRandomRuns = true, Runs = runs - 1 }.Check("Scenarios", limits: false, bands: [Band.Of(coverage)])
            .ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, runs)]);

    [Fact]
    public void The_widest_band_asked_for_sets_the_runs_needed() =>
        new ScenarioSettings { IncludeRandomRuns = true, Runs = 1_999 }.Check("Scenarios", bands: [Band.Of(99m), Band.Of(68m), Band.Of(95m)])
            .ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 2_000m)]);

    [Fact]
    public void The_bands_of_a_fan_chart_need_two_thousand_runs()
    {
        new ScenarioSettings { IncludeRandomRuns = true, Runs = 2_000 }.Check("Scenarios", bands: Band.Fan).ShouldBeEmpty();
        new ScenarioSettings { IncludeRandomRuns = true, Runs = 1_999 }.Check("Scenarios", bands: Band.Fan)
            .ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 2_000m)]);
    }

    [Fact]
    public void More_runs_than_a_page_accepts_are_too_many_whatever_the_bands() =>
        new ScenarioSettings { IncludeRandomRuns = true, Runs = ScenarioSettings.MaximumRuns + 1 }.Check("Scenarios", bands: [Band.Of(99.9m)])
            .ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.MustBeAtMost, ScenarioSettings.MaximumRuns)]);

    [Fact]
    public void Without_random_runs_the_bands_need_no_runs() =>
        new ScenarioSettings { Runs = 5 }.Check("Scenarios", bands: [Band.Of(99.9m)]).ShouldBeEmpty();

    [Fact]
    public void A_band_that_wasnt_made_with_its_coverage_is_refused() =>
        Test.Throws<ArgumentException>(() =>
            new ScenarioSettings { IncludeRandomRuns = true, Runs = 1_000 }.Check("Scenarios", bands: [default]));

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
