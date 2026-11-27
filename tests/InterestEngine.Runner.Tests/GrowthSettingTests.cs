namespace InterestEngine.Runner.Tests;

// How an amount changes each year: stays, rises with prices, or a custom increase plus a share of inflation.
public class GrowthSettingTests
{
    public static TheoryData<decimal> IncreasesAtOrBelowMinus100Percent => [-1m, -2m];

    [Fact]
    public void An_amount_rises_with_prices_unless_set() => new GrowthSetting().Kind.ShouldBe(GrowthKind.FollowsInflation);

    [Fact]
    public void Staying_the_same_is_no_indexation() =>
        new GrowthSetting { Kind = GrowthKind.Stays }.ToIndexation().ShouldBe(Indexation.None);

    [Fact]
    public void Rising_with_prices_follows_all_of_inflation() =>
        new GrowthSetting { Kind = GrowthKind.FollowsInflation }.ToIndexation().ShouldBe(Indexation.Inflation);

    [Fact]
    public void A_custom_growth_takes_its_increase_and_linkage() =>
        new GrowthSetting { Kind = GrowthKind.Custom, AnnualIncrease = 0.01m, InflationLinkage = 0.5m }.ToIndexation()
            .ShouldBe(new Indexation { AnnualIncrease = 0.01m, InflationLinkage = 0.5m });

    [Fact]
    public void The_custom_values_count_only_for_a_custom_growth()
    {
        new GrowthSetting { Kind = GrowthKind.Stays, AnnualIncrease = 0.3m, InflationLinkage = 0.5m }.ToIndexation()
            .ShouldBe(Indexation.None);
        new GrowthSetting { Kind = GrowthKind.FollowsInflation, AnnualIncrease = 0.3m, InflationLinkage = 0.5m }.ToIndexation()
            .ShouldBe(Indexation.Inflation);
    }

    [Theory]
    [MemberData(nameof(IncreasesAtOrBelowMinus100Percent))]
    public void Check_reports_a_custom_increase_at_or_below_minus_100_percent(decimal increase) =>
        new GrowthSetting { Kind = GrowthKind.Custom, AnnualIncrease = increase }.Check("ContributionGrowth")
            .ShouldContain(new SettingsIssue("ContributionGrowth.AnnualIncrease", IssueKind.MustBeAbove, -1m));

    [Fact]
    public void Check_reports_a_custom_linkage_below_zero() =>
        new GrowthSetting { Kind = GrowthKind.Custom, InflationLinkage = -0.1m }.Check("ContributionGrowth")
            .ShouldBe([new SettingsIssue("ContributionGrowth.InflationLinkage", IssueKind.MustBeAtLeast, 0m)]);

    [Fact]
    public void Check_reports_a_custom_linkage_above_one() =>
        new GrowthSetting { Kind = GrowthKind.Custom, InflationLinkage = 1.1m }.Check("ContributionGrowth")
            .ShouldBe([new SettingsIssue("ContributionGrowth.InflationLinkage", IssueKind.MustBeAtMost, 1m)]);

    [Fact]
    public void Values_another_choice_ignores_are_not_checked() =>
        new GrowthSetting { Kind = GrowthKind.FollowsInflation, AnnualIncrease = -5m, InflationLinkage = 5m }
            .Check("ContributionGrowth").ShouldBeEmpty();

    [Fact]
    public void A_valid_custom_growth_has_no_issues() =>
        new GrowthSetting { Kind = GrowthKind.Custom, AnnualIncrease = -0.5m, InflationLinkage = 1m }
            .Check("ContributionGrowth").ShouldBeEmpty();
}
