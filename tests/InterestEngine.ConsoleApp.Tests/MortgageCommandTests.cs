using InterestEngine.Data;
using InterestEngine.Mortgage;

namespace InterestEngine.ConsoleApp.Tests;

// The settings of the mortgage: the plain base with the values, each flag, and the website's example.
public class MortgageCommandTests : IDisposable
{
    private static readonly string[] Plain = ["mortgage", "350000", "4%"];

    private static readonly string[] Taxed = ["--tax", "nl", "--income", "65000", "--home-value", "400000"];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    public static TheoryData<FlagCase<MortgageSettings>> Flags =>
    [
        new FlagCase<MortgageSettings>("another term", ["--term", "25"], settings => settings.TermYears = 25),
        new FlagCase<MortgageSettings>("a term in months", ["--term", "300m"], settings => settings.TermYears = 25),
        new FlagCase<MortgageSettings>("linear", ["--repayment", "linear"], settings => settings.RepaymentType = MortgageRepaymentType.Linear),
        new FlagCase<MortgageSettings>("a fixed period", ["--fixed-period", "10y", "--follow-up-rate", "3%..6%"], settings =>
        {
            settings.FixedRateMonths = 120;
            settings.FollowUpRate = Expected.Range(0.03m, 0.06m);
        }),
        new FlagCase<MortgageSettings>("a variable rate", ["--fixed-period", "1m", "--follow-up-rate", "4%"], settings =>
        {
            settings.FixedRateMonths = 1;
            settings.FollowUpRate = Expected.Fixed(0.04m);
        }),
        new FlagCase<MortgageSettings>("a deduction period", ["--deduction-period", "20y"], settings => settings.InterestDeductionMonths = 240),
        new FlagCase<MortgageSettings>("a loan part", ["--part", "principal=100000,rate=3.5%,repayment=interest-only"], settings =>
            settings.AdditionalParts = [new MortgagePartSetting { Principal = 100_000m, InterestRate = 0.035m, RepaymentType = MortgageRepaymentType.InterestOnly }]),
        new FlagCase<MortgageSettings>("a home value", ["--home-value", "400000"], settings => settings.HomeValue = 400_000m),
        new FlagCase<MortgageSettings>("a home value that grows", ["--home-value", "400000", "--home-value-growth", "2%"], settings =>
        {
            settings.HomeValue = 400_000m;
            settings.HomeValueGrowth = Expected.Custom(0.02m);
        }),
        new FlagCase<MortgageSettings>("an effective rate", ["--rate-convention", "effective"], settings => settings.RateConvention = AnnualRateConvention.Effective),
        new FlagCase<MortgageSettings>("taxed", Taxed, settings => SetTaxed(settings)),
        new FlagCase<MortgageSettings>("another income", [.. Taxed, "--other-income", "10000"], settings =>
        {
            SetTaxed(settings);
            settings.OtherIncomes = [new IncomeSetting { Amount = 10_000m }];
        }),
        new FlagCase<MortgageSettings>("a state pension year", [.. Taxed, "--state-pension-year", "2050"], settings =>
        {
            SetTaxed(settings);
            settings.StatePensionYear = 2050;
        }),
        new FlagCase<MortgageSettings>("inflation", ["--inflation", "1%..3%"], settings => settings.Inflation = Expected.Range(0.01m, 0.03m)),
        new FlagCase<MortgageSettings>("another start year", ["--start-year", "2030"], settings => settings.StartYear = 2030),
        new FlagCase<MortgageSettings>("random futures", ["--fixed-period", "10y", "--follow-up-rate", "3%..6%", "--runs", "100"], settings =>
        {
            settings.FixedRateMonths = 120;
            settings.FollowUpRate = Expected.Range(0.03m, 0.06m);
            settings.Scenarios = new ScenarioSettings { IncludeRandomRuns = true, Runs = 100 };
        }),
        new FlagCase<MortgageSettings>("the debt below zero", ["--negative-debt"], _ => { }),
    ];

    [Fact]
    public void The_plain_base_holds_nothing_the_command_does_not_say() =>
        _console.SettingsOf(Plain).ShouldBeSettings(Expected.Mortgage(350_000m, 0.04m));

    [Theory]
    [MemberData(nameof(Flags))]
    public void Each_flag_sets_its_setting(FlagCase<MortgageSettings> flag)
    {
        var expected = Expected.Mortgage(350_000m, 0.04m);
        flag.Change(expected);

        _console.SettingsOf([.. Plain, .. flag.Args]).ShouldBeSettings(expected);
    }

    [Fact]
    public void The_rate_is_the_one_rate_of_the_fixed_period() =>
        _console.Refusal("mortgage", "350000", "3%..5%").ShouldContain("--follow-up-rate");

    [Fact]
    public void A_fixed_period_needs_the_rate_after_it() =>
        _console.Refusal([.. Plain, "--fixed-period", "10y"]).ShouldContain("--follow-up-rate");

    [Fact]
    public void The_term_is_in_whole_years() => _console.Refusal([.. Plain, "--term", "18m"]).ShouldContain("whole");

    [Fact]
    public void The_example_is_the_websites_first_visit() =>
        _console.SettingsOf("mortgage", "--example").ShouldBeSettings(Expected.Example(new MortgageSettings()));

    [Fact]
    public void Flags_change_the_example()
    {
        var expected = Expected.Example(new MortgageSettings());
        expected.Income = new IncomeSetting { Amount = 70_000m };
        expected.FixedRateMonths = 60;

        _console.SettingsOf("mortgage", "--example", "--income", "70000", "--fixed-period", "5y").ShouldBeSettings(expected);
    }

    private static void SetTaxed(MortgageSettings settings)
    {
        settings.Taxed = true;
        settings.TaxRules = Expected.Rules(Country.Netherlands);
        settings.Income = new IncomeSetting { Amount = 65_000m };
        settings.HomeValue = 400_000m;
    }
}
