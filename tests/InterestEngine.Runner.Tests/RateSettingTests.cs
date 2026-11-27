namespace InterestEngine.Runner.Tests;

// A rate as a page edits it: an expected rate and a variation, stored as the engine's range.
public class RateSettingTests
{
    public static TheoryData<decimal> LowestRatesAtOrBelowMinus100Percent => [-1m, -1.5m];

    public static TheoryData<decimal, decimal> ValidRanges => new()
    {
        { 0.02m, 0.08m },
        { 0m, 0m },
        { -0.5m, -0.5m },
        { -0.99m, 1m },
    };

    [Fact]
    public void The_expected_rate_is_the_middle_and_the_variation_half_the_width()
    {
        var rate = Samples.Between(0.02m, 0.08m);

        rate.Expected.ShouldBe(0.05m);
        rate.Variation.ShouldBe(0.03m);
    }

    [Fact]
    public void Setting_the_expected_rate_moves_the_range_and_keeps_the_variation()
    {
        var rate = Samples.Between(0.02m, 0.08m);

        rate.Expected = 0.04m;

        rate.Minimum.ShouldBe(0.01m);
        rate.Maximum.ShouldBe(0.07m);
    }

    [Fact]
    public void Setting_the_variation_keeps_the_expected_rate()
    {
        var rate = Samples.Between(0.02m, 0.08m);

        rate.Variation = 0.01m;

        rate.Minimum.ShouldBe(0.04m);
        rate.Maximum.ShouldBe(0.06m);
    }

    [Fact]
    public void A_variation_of_zero_makes_the_rate_fixed()
    {
        var rate = Samples.Between(0.02m, 0.08m);

        rate.Variation = 0m;

        rate.IsFixed.ShouldBeTrue();
        rate.Minimum.ShouldBe(0.05m);
        rate.Maximum.ShouldBe(0.05m);
        rate.ToRate().ShouldBe(Rate.Fixed(0.05m));
    }

    [Fact]
    public void A_range_is_not_fixed()
    {
        Samples.Between(0.02m, 0.08m).IsFixed.ShouldBeFalse();
        Samples.Fixed(0.05m).IsFixed.ShouldBeTrue();
    }

    [Fact]
    public void A_range_becomes_the_engines_range() =>
        Samples.Between(0.02m, 0.08m).ToRate().ShouldBe(Rate.Range(0.02m, 0.08m));

    [Fact]
    public void A_range_that_is_not_symmetric_keeps_its_ends()
    {
        var rate = Samples.Between(-0.02m, 0.10m);

        rate.Expected.ShouldBe(0.04m);
        rate.Variation.ShouldBe(0.06m);
        rate.ToRate().ShouldBe(Rate.Range(-0.02m, 0.10m));
    }

    [Theory]
    [MemberData(nameof(LowestRatesAtOrBelowMinus100Percent))]
    public void Check_reports_a_lowest_rate_at_or_below_minus_100_percent(decimal minimum) =>
        Samples.Between(minimum, 0.05m).Check("Return")
            .ShouldContain(new SettingsIssue("Return", IssueKind.MustBeAbove, -1m));

    [Fact]
    public void Check_reports_a_highest_rate_above_100_percent() =>
        Samples.Between(0.02m, 1.01m).Check("Return")
            .ShouldContain(new SettingsIssue("Return", IssueKind.MustBeAtMost, RateSetting.Highest));

    [Fact]
    public void Check_reports_a_range_whose_highest_rate_is_below_its_lowest() =>
        Samples.Between(0.05m, 0.03m).Check("Inflation")
            .ShouldBe([new SettingsIssue("Inflation", IssueKind.MaximumBelowMinimum)]);

    [Theory]
    [MemberData(nameof(ValidRanges))]
    public void A_valid_rate_has_no_issues(decimal minimum, decimal maximum) =>
        Samples.Between(minimum, maximum).Check("Return").ShouldBeEmpty();

    [Fact]
    public void A_rate_the_engine_would_reject_is_reported_first()
    {
        var rate = Samples.Between(-1m, 0.05m);

        rate.Check("Return").ShouldNotBeEmpty();
        Expect.Rejects(() => rate.ToRate());
    }
}
