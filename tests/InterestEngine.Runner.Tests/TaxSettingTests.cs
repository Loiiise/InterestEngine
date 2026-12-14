namespace InterestEngine.Runner.Tests;

// A tax setting: tax rules under a name, with the figures they're based on.
public class TaxSettingTests
{
    private const string BrokenRate = "Rules.IncomeTax[0].Brackets[1].Rate";

    public static TheoryData<CheckCase<TaxSetting>> Checks =>
    [
        new CheckCase<TaxSetting>("no figures", s => s.BasedOn = null!, new("BasedOn", IssueKind.Required)),
        new CheckCase<TaxSetting>("a kind of figures that isn't defined", s => s.BasedOn = new TaxChoice { Kind = (TaxChoiceKind)9 }, new("BasedOn.Kind", IssueKind.NotDefined)),
        new CheckCase<TaxSetting>("a country that isn't defined", s => s.BasedOn = TaxChoice.Newest((Country)99), new("BasedOn.Country", IssueKind.NotDefined)),
        new CheckCase<TaxSetting>("a year before the first figures", s => s.BasedOn = TaxChoice.Of(Country.Netherlands, 2000), new("BasedOn.Year", IssueKind.MustBeAtLeast, 2001m)),
        new CheckCase<TaxSetting>("a year too late", s => s.BasedOn = TaxChoice.Of(Country.Netherlands, SettingsLimits.LastYear + 1), new("BasedOn.Year", IssueKind.MustBeAtMost, SettingsLimits.LastYear)),
        new CheckCase<TaxSetting>("rules that break a rule", s => s.Rules.IncomeTax[0].Brackets[1].Rate = 1.5m, new(BrokenRate, IssueKind.MustBeAtMost, 1m)),
        new CheckCase<TaxSetting>("no rules", s => s.Rules = null!, new("Rules", IssueKind.Required)),
    ];

    [Fact]
    public void The_defaults_are_the_newest_dutch_figures()
    {
        var setting = new TaxSetting();

        setting.Version.ShouldBe(RunnerJson.CurrentVersion);
        setting.Name.ShouldBe("Netherlands (newest)");
        setting.BasedOn.ShouldBe(TaxChoice.Newest(Country.Netherlands));
        setting.Changed.ShouldBeFalse();
        setting.Rules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));
    }

    [Fact]
    public void Every_setting_has_rules_of_its_own() => new TaxSetting().Rules.ShouldNotBeSameAs(new TaxSetting().Rules);

    [Fact]
    public void The_defaults_have_no_issues() => new TaxSetting().Check().ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(Checks))]
    public void Check_reports_a_setting_that_breaks_a_rule(CheckCase<TaxSetting> check)
    {
        var setting = new TaxSetting();
        check.Change(setting);

        setting.Check().ShouldContain(check.Issue);
    }

    [Fact]
    public void A_country_without_figures_is_reported()
    {
        var country = Enum.GetValues<Country>().Except(TaxSystemPresets.Countries).Cast<Country?>().FirstOrDefault();
        Assert.SkipWhen(country is null, "Every country has figures.");

        new TaxSetting { BasedOn = TaxChoice.Newest(country!.Value) }.Check()
            .ShouldContain(new SettingsIssue("BasedOn.Country", IssueKind.UnknownReference));
    }

    [Fact]
    public void Values_that_blank_figures_ignore_are_not_checked() =>
        new TaxSetting { BasedOn = new TaxChoice { Kind = TaxChoiceKind.Blank, Country = (Country)99, Year = 1 }, Rules = new TaxSystemData() }
            .Check().ShouldBeEmpty();

    [Fact]
    public void The_name_is_left_to_the_file() => new TaxSetting { Name = "" }.Check().ShouldBeEmpty();

    [Fact]
    public void Changed_rules_are_checked_the_same() =>
        new TaxSetting { Changed = true, Rules = new TaxSystemData() }.Check().ShouldBeEmpty();
}
