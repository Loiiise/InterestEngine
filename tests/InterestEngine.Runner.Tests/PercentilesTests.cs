namespace InterestEngine.Runner.Tests;

// The five percentiles a page shows for a figure.
public class PercentilesTests
{
    [Fact]
    public void The_percentiles_are_the_distributions_10th_25th_50th_75th_and_90th()
    {
        var distribution = new Distribution([1m, 2m, 3m, 4m, 5m, 6m, 7m, 8m, 9m, 10m, 11m]);

        Percentiles.Of(distribution).ShouldBe(new Percentiles(2m, 3.5m, 6m, 8.5m, 10m));
    }

    [Fact]
    public void They_interpolate_the_way_the_library_does()
    {
        var distribution = new Distribution([3m, 1m, 4m, 1m, 5m, 9m, 2m, 6m]);

        Percentiles.Of(distribution).ShouldBe(Expect.PercentilesOf(distribution));
    }

    [Fact]
    public void A_single_value_is_all_five() => Percentiles.Single(12.5m).ShouldBe(new Percentiles(12.5m, 12.5m, 12.5m, 12.5m, 12.5m));
}
