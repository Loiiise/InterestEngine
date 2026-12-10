namespace InterestEngine.Runner.Tests;

// The bands of the random runs: the middle share of them, as many runs above as below, and only as wide as the runs allow.
public class BandTests
{
    /// <summary>A coverage, its edges, and the runs that put ten beyond each edge: 2,000 / (100 − coverage), rounded up.</summary>
    public static TheoryData<decimal, decimal, decimal, int> Bands => new()
    {
        { 50m, 25m, 75m, 40 },
        { 68m, 16m, 84m, 63 },
        { 80m, 10m, 90m, 100 },
        { 90m, 5m, 95m, 200 },
        { 95m, 2.5m, 97.5m, 400 },
        { 98m, 1m, 99m, 1_000 },
        { 99m, 0.5m, 99.5m, 2_000 },
        { 99.7m, 0.15m, 99.85m, 6_667 },
        { 99.9m, 0.05m, 99.95m, 20_000 },
        { 0.1m, 49.95m, 50.05m, 21 },
    };

    public static TheoryData<decimal> NotAShareOfTheRuns => [0m, 100m, -5m, 150m, 100.1m, -0.1m];

    public static TheoryData<decimal> TooManyDecimals => [95.25m, 99.95m, 0.05m, 50.01m];

    [Theory]
    [MemberData(nameof(Bands))]
    public void A_band_runs_from_a_percentile_to_its_mirror_image(decimal coverage, decimal lower, decimal upper, int runsNeeded)
    {
        var band = Band.Of(coverage);

        band.Coverage.ShouldBe(coverage);
        band.Lower.ShouldBe(lower);
        band.Upper.ShouldBe(upper);
        (band.Upper - band.Lower).ShouldBe(coverage);
        (band.Lower + band.Upper).ShouldBe(100m);
        band.RunsNeeded.ShouldBe(runsNeeded);
    }

    [Theory]
    [MemberData(nameof(Bands))]
    public void The_runs_needed_put_ten_beyond_each_edge_and_one_fewer_dont(decimal coverage, decimal lower, decimal upper, int runsNeeded)
    {
        lower.ShouldBe((100m - coverage) / 2m);
        upper.ShouldBe((100m + coverage) / 2m);
        (runsNeeded * lower / 100m).ShouldBeGreaterThanOrEqualTo(Band.RunsBeyondEachEdge);
        (runsNeeded * (100m - upper) / 100m).ShouldBeGreaterThanOrEqualTo(Band.RunsBeyondEachEdge);
        ((runsNeeded - 1) * lower / 100m).ShouldBeLessThan(Band.RunsBeyondEachEdge);
    }

    [Theory]
    [MemberData(nameof(NotAShareOfTheRuns))]
    public void A_band_holds_more_than_none_and_less_than_all_of_the_runs(decimal coverage) =>
        Test.Throws<ArgumentOutOfRangeException>(() => Band.Of(coverage));

    [Theory]
    [MemberData(nameof(TooManyDecimals))]
    public void A_band_goes_in_steps_of_a_tenth_of_a_percent(decimal coverage) =>
        Test.Throws<ArgumentOutOfRangeException>(() => Band.Of(coverage));

    [Fact]
    public void Trailing_zeros_dont_make_another_band()
    {
        Band.Of(95.0m).ShouldBe(Band.Of(95m));
        Band.Of(99.90m).ShouldBe(Band.Of(99.9m));
        Band.Of(99.90m).GetHashCode().ShouldBe(Band.Of(99.9m).GetHashCode());
    }

    [Fact]
    public void The_standard_bands_are_the_likely_and_the_wide_range()
    {
        Band.Likely.ShouldBe(Band.Of(50m));
        Band.Wide.ShouldBe(Band.Of(80m));
        Band.Standard.ShouldBe([Band.Of(50m), Band.Of(80m)]);
    }

    [Fact]
    public void A_fan_chart_widens_from_the_middle_half_to_the_middle_99_percent() =>
        Band.Fan.ShouldBe([Band.Of(50m), Band.Of(80m), Band.Of(90m), Band.Of(95m), Band.Of(98m), Band.Of(99m)]);

    [Fact]
    public void Bands_order_from_the_narrowest_to_the_widest()
    {
        Band[] bands = [Band.Of(95m), Band.Of(0.1m), Band.Of(99.9m), Band.Of(50m), Band.Of(80m)];

        bands.Order().ShouldBe([Band.Of(0.1m), Band.Of(50m), Band.Of(80m), Band.Of(95m), Band.Of(99.9m)]);
        Band.Of(50m).CompareTo(Band.Of(50.0m)).ShouldBe(0);
    }

    [Theory]
    [InlineData("95%", 95)]
    [InlineData("50%", 50)]
    [InlineData("99.9%", 99.9)]
    [InlineData("0.1%", 0.1)]
    [InlineData("97.5%", 97.5)]
    public void A_band_is_written_as_its_share_with_a_percent_sign(string written, double coverage) =>
        Band.Of((decimal)coverage).ToString().ShouldBe(written);

    [Fact]
    public void Trailing_zeros_arent_written() => Band.Of(95.0m).ToString().ShouldBe("95%");

    [Fact]
    public void The_standard_bands_alone_need_a_hundred_runs()
    {
        Band.FewestRuns().ShouldBe(100);
        Band.FewestRuns([]).ShouldBe(100);
    }

    [Fact]
    public void A_narrower_band_asked_for_still_needs_the_standard_bands_hundred_runs()
    {
        Band.FewestRuns([Band.Of(50m)]).ShouldBe(100);
        Band.FewestRuns([Band.Of(68m)]).ShouldBe(100);
        Band.FewestRuns([Band.Of(0.1m)]).ShouldBe(100);
    }

    [Fact]
    public void The_widest_band_asked_for_sets_the_fewest_runs()
    {
        Band.FewestRuns([Band.Of(95m)]).ShouldBe(400);
        Band.FewestRuns([Band.Of(68m), Band.Of(99m), Band.Of(95m)]).ShouldBe(2_000);
        Band.FewestRuns(Band.Fan).ShouldBe(2_000);
        Band.FewestRuns([Band.Of(99.9m)]).ShouldBe(20_000);
    }

    [Fact]
    public void A_band_that_wasnt_made_with_its_coverage_is_refused() =>
        Test.Throws<ArgumentException>(() => Band.FewestRuns([default]));
}
