using InterestEngine.Data;
using InterestEngine.Tax;

namespace InterestEngine.ConsoleApp.Tests;

// The settings of the pension: the plain base with the values, each flag, and the website's example.
public class PensionCommandTests : IDisposable
{
    private static readonly string[] Plain = ["pension", "5000", "5%", "25", "20"];

    private static readonly string[] Taxed = ["--tax", "nl", "--salary", "60000"];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    public static TheoryData<FlagCase<PensionSettings>> Flags =>
    [
        new FlagCase<PensionSettings>("starting capital", ["--starting-capital", "10000"], settings => settings.StartingCapital = 10_000m),
        new FlagCase<PensionSettings>("a contribution that follows inflation", ["--contribution-growth", "inflation"], settings =>
            settings.ContributionGrowth = new GrowthSetting { Kind = GrowthKind.FollowsInflation }),
        new FlagCase<PensionSettings>("taxed", Taxed, settings => SetTaxed(settings)),
        new FlagCase<PensionSettings>("a state pension", [.. Taxed, "--state-pension", "19500"], settings =>
        {
            SetTaxed(settings);
            settings.StatePension = 19_500m;
        }),
        new FlagCase<PensionSettings>("a state pension year", [.. Taxed, "--state-pension-year", "2052"], settings =>
        {
            SetTaxed(settings);
            settings.StatePensionYear = 2052;
        }),
        new FlagCase<PensionSettings>("pension accrual", [.. Taxed, "--pension-accrual", "1500"], settings =>
        {
            SetTaxed(settings);
            settings.PensionAccrual = 1_500m;
        }),
        new FlagCase<PensionSettings>("another income", [.. Taxed, "--other-income", "amount=5000,until=2040"], settings =>
        {
            SetTaxed(settings);
            settings.OtherIncomes = [new IncomeSetting { Amount = 5_000m, UntilYear = 2040 }];
        }),
        new FlagCase<PensionSettings>("the alternative in savings", [.. Taxed, "--alternative-asset-class", "savings"], settings =>
        {
            SetTaxed(settings);
            settings.AlternativeAssetClass = AssetClass.Savings;
        }),
        new FlagCase<PensionSettings>("inflation", ["--inflation", "1%..3%"], settings => settings.Inflation = Expected.Range(0.01m, 0.03m)),
        new FlagCase<PensionSettings>("another start year", ["--start-year", "2030"], settings => settings.StartYear = 2030),
    ];

    [Fact]
    public void The_plain_base_holds_nothing_the_command_does_not_say() =>
        _console.SettingsOf(Plain).ShouldBeSettings(Expected.Pension(5_000m, 0.05m, 25, 20));

    [Fact]
    public void The_years_can_say_y_and_must_be_whole()
    {
        _console.SettingsOf("pension", "5000", "5%", "25y", "20y").ShouldBeSettings(Expected.Pension(5_000m, 0.05m, 25, 20));
        _console.Refusal("pension", "5000", "5%", "18m", "20").ShouldContain("whole");
    }

    [Theory]
    [MemberData(nameof(Flags))]
    public void Each_flag_sets_its_setting(FlagCase<PensionSettings> flag)
    {
        var expected = Expected.Pension(5_000m, 0.05m, 25, 20);
        flag.Change(expected);

        _console.SettingsOf([.. Plain, .. flag.Args]).ShouldBeSettings(expected);
    }

    [Fact]
    public void The_example_is_the_websites_first_visit() =>
        _console.SettingsOf("pension", "--example").ShouldBeSettings(Expected.Example(new PensionSettings()));

    private static void SetTaxed(PensionSettings settings)
    {
        settings.Taxed = true;
        settings.TaxRules = Expected.Rules(Country.Netherlands);
        settings.Salary = 60_000m;
    }
}
