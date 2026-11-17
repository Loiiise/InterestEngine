namespace InterestEngine.Core.Tests;

public class DistributionTests
{
    // Excel's PERCENTILE.INC: the rank is (n - 1) * p / 100, interpolated linearly between the nearest values.
    public static TheoryData<decimal, decimal> PercentilesOfTenToFifty => new()
    {
        { 0m, 10m },
        { 2.5m, 11m },
        { 10m, 14m },
        { 25m, 20m },
        { 50m, 30m },
        { 62.5m, 35m },
        { 90m, 46m },
        { 100m, 50m },
    };

    public static TheoryData<decimal> Percentiles => [0m, 2.5m, 10m, 50m, 90m, 97.5m, 100m];

    public static TheoryData<decimal> PercentilesOutsideZeroToHundred =>
        [-0.0001m, -1m, 100.0001m, 101m, decimal.MinValue, decimal.MaxValue];

    [Fact]
    public void Requires_values() =>
        Should.Throw<ArgumentNullException>(() => new Distribution(null!));

    [Fact]
    public void Rejects_an_empty_list_of_values() =>
        Should.Throw<ArgumentException>(() => new Distribution([]));

    [Fact]
    public void Values_are_sorted_from_lowest_to_highest() =>
        new Distribution([3m, -1m, 2m, 2m]).Values.ShouldBe([-1m, 2m, 2m, 3m]);

    [Fact]
    public void Count_includes_duplicates() =>
        new Distribution([5m, 5m, 1m]).Count.ShouldBe(3);

    [Fact]
    public void The_values_are_copied()
    {
        var values = new[] { 3m, 1m, 2m };
        var distribution = new Distribution(values);

        values[0] = 100m;

        distribution.Values.ShouldBe([1m, 2m, 3m]);
        distribution.Highest.ShouldBe(3m);
    }

    [Fact]
    public void Lowest_and_highest_are_the_extremes()
    {
        var distribution = new Distribution([4m, -7m, 12m, 0m]);

        distribution.Lowest.ShouldBe(-7m);
        distribution.Highest.ShouldBe(12m);
    }

    [Fact]
    public void Mean_is_the_average_of_the_values()
    {
        new Distribution([1m, 2m, 3m, 10m]).Mean.ShouldBe(4m);
        new Distribution([1m, 1m, 2m]).Mean.ShouldBe(4m / 3m);
    }

    [Fact]
    public void Median_of_an_odd_number_of_values_is_the_middle_one() =>
        new Distribution([5m, 1m, 3m]).Median.ShouldBe(3m);

    [Fact]
    public void Median_of_an_even_number_of_values_is_halfway_between_the_middle_two() =>
        new Distribution([4m, 1m, 3m, 2m]).Median.ShouldBe(2.5m);

    [Theory]
    [MemberData(nameof(PercentilesOfTenToFifty))]
    public void Percentile_interpolates_linearly_between_the_nearest_values(decimal percentile, decimal expected) =>
        new Distribution([50m, 10m, 40m, 20m, 30m]).Percentile(percentile).ShouldBe(expected);

    [Fact]
    public void Percentile_matches_excel_between_ranks() =>
        // =PERCENTILE.INC({1,2,3,4}, 0.25) is 1.75.
        new Distribution([1m, 2m, 3m, 4m]).Percentile(25m).ShouldBe(1.75m);

    [Fact]
    public void Percentiles_are_exact_decimals() =>
        new Distribution([0.1m, 0.2m]).Percentile(10m).ShouldBe(0.11m);

    [Fact]
    public void Percentiles_of_negative_values()
    {
        var distribution = new Distribution([-10m, -30m, -20m]);

        distribution.Percentile(25m).ShouldBe(-25m);
        distribution.Median.ShouldBe(-20m);
    }

    [Theory]
    [MemberData(nameof(Percentiles))]
    public void Every_percentile_of_a_single_value_is_that_value(decimal percentile) =>
        new Distribution([1_234.5m]).Percentile(percentile).ShouldBe(1_234.5m);

    [Fact]
    public void A_single_value_is_also_the_lowest_highest_mean_and_median()
    {
        var distribution = new Distribution([1_234.5m]);

        distribution.Lowest.ShouldBe(1_234.5m);
        distribution.Highest.ShouldBe(1_234.5m);
        distribution.Mean.ShouldBe(1_234.5m);
        distribution.Median.ShouldBe(1_234.5m);
    }

    [Fact]
    public void Lowest_median_and_highest_are_the_0th_50th_and_100th_percentiles()
    {
        var distribution = new Distribution([7m, 3m, 9m, 1m, 4m, 8m]);

        distribution.Lowest.ShouldBe(distribution.Percentile(0m));
        distribution.Median.ShouldBe(distribution.Percentile(50m));
        distribution.Highest.ShouldBe(distribution.Percentile(100m));
    }

    [Fact]
    public void Percentiles_never_decrease_and_stay_within_the_values()
    {
        // Seeded, so deterministic.
        var random = new Random(3);
        var distribution = new Distribution(
            Enumerable.Range(0, 101).Select(_ => random.Next(-10_000, 10_000) / 10m));

        var previous = distribution.Lowest;
        for (var percentile = 0m; percentile <= 100m; percentile += 0.5m)
        {
            var value = distribution.Percentile(percentile);

            value.ShouldBeGreaterThanOrEqualTo(previous);
            value.ShouldBeLessThanOrEqualTo(distribution.Highest);
            previous = value;
        }
    }

    [Theory]
    [MemberData(nameof(PercentilesOutsideZeroToHundred))]
    public void Percentile_rejects_values_outside_0_to_100(decimal percentile) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new Distribution([1m, 2m]).Percentile(percentile));
}
