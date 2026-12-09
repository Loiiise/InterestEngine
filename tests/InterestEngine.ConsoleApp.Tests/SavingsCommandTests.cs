using InterestEngine.CompoundInterest;
using InterestEngine.Data;
using InterestEngine.Tax;

namespace InterestEngine.ConsoleApp.Tests;

// The settings of compound interest: the plain base with the values, each flag, and the website's example.
public class SavingsCommandTests : IDisposable
{
    private static readonly string[] Plain = ["savings", "10000", "5%", "30"];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    public static TheoryData<FlagCase<CompoundInterestSettings>> Flags =>
    [
        new FlagCase<CompoundInterestSettings>("a contribution", ["--contribution", "200"], settings => settings.Contribution = 200m),
        new FlagCase<CompoundInterestSettings>("a withdrawal", ["--contribution", "-500"], settings => settings.Contribution = -500m),
        new FlagCase<CompoundInterestSettings>("paid yearly", ["--contribution", "2400", "--period", "year"], settings =>
        {
            settings.Contribution = 2_400m;
            settings.Period = Period.Year;
        }),
        new FlagCase<CompoundInterestSettings>("a growing contribution", ["--contribution", "200", "--contribution-growth", "2%"], settings =>
        {
            settings.Contribution = 200m;
            settings.ContributionGrowth = Expected.Custom(0.02m);
        }),
        new FlagCase<CompoundInterestSettings>("a contribution that follows inflation", ["--contribution", "200", "--contribution-growth", "inflation"], settings =>
        {
            settings.Contribution = 200m;
            settings.ContributionGrowth = new GrowthSetting { Kind = GrowthKind.FollowsInflation };
        }),
        new FlagCase<CompoundInterestSettings>("a contribution at the end of the month", ["--contribution", "200", "--contribution-timing", "end"], settings =>
        {
            settings.Contribution = 200m;
            settings.ContributionTiming = ContributionTiming.End;
        }),
        new FlagCase<CompoundInterestSettings>("a nominal rate", ["--rate-convention", "nominal"], settings => settings.RateConvention = AnnualRateConvention.Nominal),
        new FlagCase<CompoundInterestSettings>("taxed", ["--tax", "nl"], settings =>
        {
            settings.Taxed = true;
            settings.TaxRules = Expected.Rules(Country.Netherlands);
        }),
        new FlagCase<CompoundInterestSettings>("taxed as savings", ["--tax", "nl", "--asset-class", "savings"], settings =>
        {
            settings.Taxed = true;
            settings.TaxRules = Expected.Rules(Country.Netherlands);
            settings.AssetClass = AssetClass.Savings;
        }),
        new FlagCase<CompoundInterestSettings>("fixed inflation", ["--inflation", "2%"], settings => settings.Inflation = Expected.Fixed(0.02m)),
        new FlagCase<CompoundInterestSettings>("inflation as a range", ["--inflation", "1%..3%"], settings => settings.Inflation = Expected.Range(0.01m, 0.03m)),
        new FlagCase<CompoundInterestSettings>("another start year", ["--start-year", "2030"], settings => settings.StartYear = 2030),
        new FlagCase<CompoundInterestSettings>("random futures", ["--inflation", "1%..3%", "--runs", "1000"], settings =>
        {
            settings.Inflation = Expected.Range(0.01m, 0.03m);
            settings.Scenarios = new ScenarioSettings { IncludeRandomRuns = true, Runs = 1_000 };
        }),
        new FlagCase<CompoundInterestSettings>("another seed", ["--inflation", "1%..3%", "--runs", "500", "--seed", "7"], settings =>
        {
            settings.Inflation = Expected.Range(0.01m, 0.03m);
            settings.Scenarios = new ScenarioSettings { IncludeRandomRuns = true, Runs = 500, Seed = 7 };
        }),
        new FlagCase<CompoundInterestSettings>("independent movement", ["--inflation", "1%..3%", "--runs", "500", "--movement", "independent"], settings =>
        {
            settings.Inflation = Expected.Range(0.01m, 0.03m);
            settings.Scenarios = new ScenarioSettings { IncludeRandomRuns = true, Runs = 500, Movement = MovementKind.Independent };
        }),
        new FlagCase<CompoundInterestSettings>("a correlation of one's own", ["--inflation", "1%..3%", "--runs", "500", "--correlation", "0.5"], settings =>
        {
            settings.Inflation = Expected.Range(0.01m, 0.03m);
            settings.Scenarios = new ScenarioSettings { IncludeRandomRuns = true, Runs = 500, Movement = MovementKind.Custom, Correlation = 0.5m };
        }),
        new FlagCase<CompoundInterestSettings>("a persistence of one's own", ["--inflation", "1%..3%", "--runs", "500", "--persistence", "0.3"], settings =>
        {
            settings.Inflation = Expected.Range(0.01m, 0.03m);
            settings.Scenarios = new ScenarioSettings { IncludeRandomRuns = true, Runs = 500, Movement = MovementKind.Custom, Persistence = 0.3m };
        }),
        new FlagCase<CompoundInterestSettings>("a movement of one's own", ["--inflation", "1%..3%", "--runs", "500", "--correlation", "-0.2", "--persistence", "0.9"], settings =>
        {
            settings.Inflation = Expected.Range(0.01m, 0.03m);
            settings.Scenarios = new ScenarioSettings
            {
                IncludeRandomRuns = true,
                Runs = 500,
                Movement = MovementKind.Custom,
                Correlation = -0.2m,
                Persistence = 0.9m,
            };
        }),
        new FlagCase<CompoundInterestSettings>("output flags", ["--yearly", "--exact", "--separator", ",", "--decimal", ".", "--name", "pot", "-o", "results", "-q"], _ => { }),
    ];

    [Fact]
    public void The_plain_base_holds_nothing_the_command_does_not_say() =>
        _console.SettingsOf(Plain).ShouldBeSettings(Expected.Savings(10_000m, 0.05m, 30));

    [Fact]
    public void The_return_can_be_a_range()
    {
        var expected = Expected.Savings(10_000m, 0.05m, 30);
        expected.Return = Expected.Range(0.02m, 0.08m);

        _console.SettingsOf("savings", "10000", "2%..8%", "30").ShouldBeSettings(expected);
    }

    [Fact]
    public void The_start_year_is_this_year()
    {
        _console.Time = new DateTimeOffset(2031, 3, 1, 9, 0, 0, TimeSpan.FromHours(1));

        _console.SettingsOf(Plain).StartYear.ShouldBe(2031);
    }

    [Theory]
    [MemberData(nameof(Flags))]
    public void Each_flag_sets_its_setting(FlagCase<CompoundInterestSettings> flag)
    {
        var expected = Expected.Savings(10_000m, 0.05m, 30);
        flag.Change(expected);

        _console.SettingsOf([.. Plain, .. flag.Args]).ShouldBeSettings(expected);
    }

    [Fact]
    public void The_example_is_the_websites_first_visit() =>
        _console.SettingsOf("savings", "--example").ShouldBeSettings(Expected.Example(new CompoundInterestSettings()));

    [Fact]
    public void Values_and_flags_change_the_example()
    {
        var expected = Expected.Example(new CompoundInterestSettings());
        expected.StartingAmount = 20_000m;
        expected.Contribution = 300m;

        _console.SettingsOf("savings", "--example", "20000", "--contribution", "300").ShouldBeSettings(expected);
    }
}
