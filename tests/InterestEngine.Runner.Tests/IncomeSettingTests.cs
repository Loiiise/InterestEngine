namespace InterestEngine.Runner.Tests;

// An income for the taxes, and the Dutch preset it is taxed under.
public class IncomeSettingTests
{
    [Fact]
    public void An_income_becomes_the_tax_projects_income()
    {
        var setting = new IncomeSetting
        {
            Amount = 40_000m,
            Growth = new GrowthSetting { Kind = GrowthKind.Custom, AnnualIncrease = 0.01m },
            FromYear = 2027,
            UntilYear = 2040,
        };

        setting.ToIncome(Currency.EUR).ShouldBe(new Income
        {
            Amount = 40_000m,
            Indexation = new Indexation { AnnualIncrease = 0.01m },
            FromYear = 2027,
            UntilYear = 2040,
            Currency = Currency.EUR,
        });
    }

    [Fact]
    public void An_income_rises_with_prices_unless_set() =>
        new IncomeSetting { Amount = 1m }.ToIncome(Currency.EUR).Indexation.ShouldBe(Indexation.Inflation);

    [Fact]
    public void Check_reports_a_negative_amount() =>
        new IncomeSetting { Amount = -1m }.Check("OtherIncomes[0]")
            .ShouldBe([new SettingsIssue("OtherIncomes[0].Amount", IssueKind.MustBeAtLeast, 0m)]);

    [Fact]
    public void Check_reports_years_a_page_does_not_accept()
    {
        new IncomeSetting { Amount = 1m, FromYear = SettingsLimits.FirstYear - 1 }.Check("Income")
            .ShouldBe([new SettingsIssue("Income.FromYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear)]);
        new IncomeSetting { Amount = 1m, UntilYear = SettingsLimits.LastYear + 1 }.Check("Income")
            .ShouldBe([new SettingsIssue("Income.UntilYear", IssueKind.MustBeAtMost, SettingsLimits.LastYear)]);
    }

    [Fact]
    public void Check_reports_a_first_year_after_the_last() =>
        new IncomeSetting { Amount = 1m, FromYear = 2030, UntilYear = 2029 }.Check("Income")
            .ShouldBe([new SettingsIssue("Income", IssueKind.YearsReversed)]);

    [Fact]
    public void Check_includes_the_growth() =>
        new IncomeSetting { Amount = 1m, Growth = new GrowthSetting { Kind = GrowthKind.Custom, InflationLinkage = 2m } }
            .Check("Income").ShouldBe([new SettingsIssue("Income.Growth.InflationLinkage", IssueKind.MustBeAtMost, 1m)]);

    [Fact]
    public void A_valid_income_has_no_issues() =>
        new IncomeSetting { Amount = 0m, FromYear = 2030, UntilYear = 2030 }.Check("Income").ShouldBeEmpty();

    [Fact]
    public void The_Dutch_preset_is_the_tax_projects_Dutch_system() =>
        TaxPreset.Netherlands.ToTaxSystem().ShouldBeSameAs(TaxSystemPresets.Newest(Country.Netherlands));
}
