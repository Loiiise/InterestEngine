namespace InterestEngine.Runner.Tests;

// An inflation setting: how prices rise and how the rates move with them, under a name.
public class InflationSettingTests
{
    public static TheoryData<CheckCase<InflationSetting>> Checks =>
    [
        new CheckCase<InflationSetting>("a range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m), new("Inflation", IssueKind.MaximumBelowMinimum)),
        new CheckCase<InflationSetting>("no range", s => s.Inflation = null!, new("Inflation", IssueKind.Required)),
        new CheckCase<InflationSetting>("a movement that isn't defined", s => s.Movement = (MovementKind)9, new("Movement", IssueKind.NotDefined)),
        new CheckCase<InflationSetting>("a correlation below -1", s => { s.Movement = MovementKind.Custom; s.Correlation = -1.1m; }, new("Correlation", IssueKind.MustBeAtLeast, -1m)),
        new CheckCase<InflationSetting>("a correlation above 1", s => { s.Movement = MovementKind.Custom; s.Correlation = 1.1m; }, new("Correlation", IssueKind.MustBeAtMost, 1m)),
        new CheckCase<InflationSetting>("a persistence below 0", s => { s.Movement = MovementKind.Custom; s.Persistence = -0.1m; }, new("Persistence", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<InflationSetting>("a persistence above 1", s => { s.Movement = MovementKind.Custom; s.Persistence = 1.1m; }, new("Persistence", IssueKind.MustBeAtMost, 1m)),
    ];

    [Fact]
    public void The_defaults_are_the_dutch_history_moving_as_the_euro_countries_did()
    {
        var setting = new InflationSetting();
        var suggestion = RateSuggestions.Inflation(new HistoryChoice())!;

        setting.Version.ShouldBe(RunnerJson.CurrentVersion);
        setting.Name.ShouldBe("Dutch history");
        (setting.Inflation.Minimum, setting.Inflation.Maximum).ShouldBe((suggestion.Minimum, suggestion.Maximum));
        setting.Movement.ShouldBe(MovementKind.Default);
        setting.Correlation.ShouldBe(RateMovement.Default.Correlation);
        setting.Persistence.ShouldBe(RateMovement.Default.Persistence);
    }

    [Fact]
    public void Every_setting_has_a_range_of_its_own() =>
        new InflationSetting().Inflation.ShouldNotBeSameAs(new InflationSetting().Inflation);

    [Fact]
    public void The_defaults_have_no_issues() => new InflationSetting().Check().ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(Checks))]
    public void Check_reports_a_setting_that_breaks_a_rule(CheckCase<InflationSetting> check)
    {
        var setting = new InflationSetting();
        check.Change(setting);

        setting.Check().ShouldContain(check.Issue);
    }

    [Fact]
    public void A_fixed_rate_is_fine() => new InflationSetting { Inflation = Samples.Between(0.02m, 0.02m) }.Check().ShouldBeEmpty();

    [Fact]
    public void Values_the_movement_ignores_are_not_checked()
    {
        new InflationSetting { Movement = MovementKind.Default, Correlation = 5m, Persistence = -5m }.Check().ShouldBeEmpty();
        new InflationSetting { Movement = MovementKind.Independent, Correlation = 5m, Persistence = -5m }.Check().ShouldBeEmpty();
    }

    [Fact]
    public void The_name_is_left_to_the_file() => new InflationSetting { Name = "" }.Check().ShouldBeEmpty();
}
