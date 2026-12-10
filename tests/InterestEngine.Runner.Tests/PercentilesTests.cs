namespace InterestEngine.Runner.Tests;

// The median and the edges of every band a page shows for a figure: the standard ones always, others when asked.
public class PercentilesTests
{
    /// <summary>1 to 11: the percentile p lies at rank 1 + p / 10, so every edge is easy to work out by hand.</summary>
    private static readonly Distribution OneToEleven = new([1m, 2m, 3m, 4m, 5m, 6m, 7m, 8m, 9m, 10m, 11m]);

    [Fact]
    public void The_percentiles_are_the_distributions_10th_25th_50th_75th_and_90th()
    {
        Percentiles.Of(OneToEleven).ShouldBe(new Percentiles(2m, 3.5m, 6m, 8.5m, 10m));
    }

    [Fact]
    public void They_interpolate_the_way_the_library_does()
    {
        var distribution = new Distribution([3m, 1m, 4m, 1m, 5m, 9m, 2m, 6m]);

        Percentiles.Of(distribution).ShouldBe(Expect.PercentilesOf(distribution));
    }

    [Fact]
    public void A_single_value_is_all_five() => Percentiles.Single(12.5m).ShouldBe(new Percentiles(12.5m, 12.5m, 12.5m, 12.5m, 12.5m));

    [Fact]
    public void Without_bands_asked_for_the_standard_bands_are_measured()
    {
        var percentiles = Percentiles.Of(OneToEleven);

        percentiles.Bands.ShouldBe([new BandEdges(Band.Likely, 3.5m, 8.5m), new BandEdges(Band.Wide, 2m, 10m)]);
        percentiles[Band.Likely].ShouldBe(new BandEdges(Band.Likely, 3.5m, 8.5m));
        percentiles[Band.Wide].ShouldBe(new BandEdges(Band.Wide, 2m, 10m));
    }

    [Fact]
    public void The_five_percentiles_made_by_hand_are_the_standard_bands() =>
        new Percentiles(2m, 3.5m, 6m, 8.5m, 10m).Bands
            .ShouldBe([new BandEdges(Band.Likely, 3.5m, 8.5m), new BandEdges(Band.Wide, 2m, 10m)]);

    [Fact]
    public void A_band_asked_for_is_measured_besides_the_standard_ones()
    {
        var percentiles = Percentiles.Of(OneToEleven, [Band.Of(90m)]);

        percentiles.Median.ShouldBe(6m);
        percentiles.Bands.ShouldBe([
            new BandEdges(Band.Likely, 3.5m, 8.5m),
            new BandEdges(Band.Wide, 2m, 10m),
            new BandEdges(Band.Of(90m), 1.5m, 10.5m),
        ]);
        (percentiles.P10, percentiles.P25, percentiles.P75, percentiles.P90).ShouldBe((2m, 3.5m, 8.5m, 10m));
    }

    [Fact]
    public void Every_band_asked_for_has_the_distributions_percentiles_at_its_edges()
    {
        var distribution = new Distribution(Enumerable.Range(1, 2_000).Select(run => (decimal)(run * 7_919 % 2_003)));

        var percentiles = Percentiles.Of(distribution, [.. Band.Fan, Band.Of(99.9m), Band.Of(68m)]);

        percentiles.Median.ShouldBe(distribution.Percentile(50m));
        percentiles.Bands.Select(edges => edges.Band)
            .ShouldBe([Band.Of(50m), Band.Of(68m), Band.Of(80m), Band.Of(90m), Band.Of(95m), Band.Of(98m), Band.Of(99m), Band.Of(99.9m)]);
        foreach (var edges in percentiles.Bands)
        {
            edges.Low.ShouldBe(distribution.Percentile(edges.Band.Lower));
            edges.High.ShouldBe(distribution.Percentile(edges.Band.Upper));
        }
    }

    [Fact]
    public void The_bands_go_from_the_narrowest_to_the_widest_and_a_band_asked_twice_counts_once() =>
        Percentiles.Of(OneToEleven, [Band.Of(95m), Band.Of(68m), Band.Of(95m), Band.Likely]).Bands.Select(edges => edges.Band)
            .ShouldBe([Band.Of(50m), Band.Of(68m), Band.Of(80m), Band.Of(95m)]);

    [Fact]
    public void A_band_that_isnt_measured_has_no_edges() =>
        Test.Throws<KeyNotFoundException>(() => _ = Percentiles.Of(OneToEleven)[Band.Of(95m)]);

    [Fact]
    public void A_band_that_wasnt_made_with_its_coverage_is_refused()
    {
        Test.Throws<ArgumentException>(() => Percentiles.Of(OneToEleven, [default]));
        Test.Throws<ArgumentException>(() => Percentiles.Single(1m, [default]));
    }

    [Fact]
    public void A_single_value_is_every_edge_of_every_band()
    {
        var percentiles = Percentiles.Single(12.5m, [Band.Of(99m)]);

        percentiles.Median.ShouldBe(12.5m);
        percentiles.Bands.ShouldBe([
            new BandEdges(Band.Likely, 12.5m, 12.5m),
            new BandEdges(Band.Wide, 12.5m, 12.5m),
            new BandEdges(Band.Of(99m), 12.5m, 12.5m),
        ]);
    }

    [Fact]
    public void Percentiles_are_made_from_the_median_and_the_edges_of_every_band()
    {
        var percentiles = new Percentiles(6m, [
            new BandEdges(Band.Of(90m), 1.5m, 10.5m),
            new BandEdges(Band.Wide, 2m, 10m),
            new BandEdges(Band.Likely, 3.5m, 8.5m),
        ]);

        percentiles.ShouldBe(Percentiles.Of(OneToEleven, [Band.Of(90m)]));
        (percentiles.P10, percentiles.P25, percentiles.Median, percentiles.P75, percentiles.P90).ShouldBe((2m, 3.5m, 6m, 8.5m, 10m));
    }

    [Fact]
    public void Percentiles_without_a_standard_band_are_refused() =>
        Test.Throws<ArgumentException>(() => new Percentiles(6m, [new BandEdges(Band.Likely, 3.5m, 8.5m), new BandEdges(Band.Of(90m), 1.5m, 10.5m)]));

    [Fact]
    public void Percentiles_with_a_band_twice_are_refused() =>
        Test.Throws<ArgumentException>(() => new Percentiles(6m, [
            new BandEdges(Band.Likely, 3.5m, 8.5m),
            new BandEdges(Band.Wide, 2m, 10m),
            new BandEdges(Band.Wide, 2m, 10m),
        ]));

    [Fact]
    public void Percentiles_with_a_band_that_wasnt_made_with_its_coverage_are_refused() =>
        Test.Throws<ArgumentException>(() => new Percentiles(6m, [
            new BandEdges(Band.Likely, 3.5m, 8.5m),
            new BandEdges(Band.Wide, 2m, 10m),
            new BandEdges(default, 1m, 11m),
        ]));

    [Fact]
    public void Percentiles_need_their_bands() =>
        Test.Throws<ArgumentNullException>(() => new Percentiles(6m, null!));

    [Fact]
    public void Percentiles_with_other_bands_differ()
    {
        var standard = Percentiles.Of(OneToEleven);
        var wider = Percentiles.Of(OneToEleven, [Band.Of(90m)]);

        wider.ShouldNotBe(standard);
        (wider == standard).ShouldBeFalse();
        (wider != standard).ShouldBeTrue();
        wider.ShouldBe(Percentiles.Of(OneToEleven, [Band.Of(90m)]));
        wider.GetHashCode().ShouldBe(Percentiles.Of(OneToEleven, [Band.Of(90m)]).GetHashCode());
    }

    [Fact]
    public void Percentiles_with_another_edge_differ() =>
        new Percentiles(6m, [new BandEdges(Band.Likely, 3.5m, 8.5m), new BandEdges(Band.Wide, 2m, 10m), new BandEdges(Band.Of(90m), 1.5m, 10.5m)])
            .ShouldNotBe(new Percentiles(6m, [new BandEdges(Band.Likely, 3.5m, 8.5m), new BandEdges(Band.Wide, 2m, 10m), new BandEdges(Band.Of(90m), 1.5m, 10.75m)]));

    [Fact]
    public void Turned_over_the_percentiles_are_those_of_the_negated_values()
    {
        decimal[] values = [3m, 1m, 4m, 1m, 5m, 9m, 2m, 6m, 5m, 3m, 5m];
        IReadOnlyList<Band> bands = [Band.Of(90m), Band.Of(95m)];

        Percentiles.Of(new Distribution(values), bands).Negated()
            .ShouldBe(Percentiles.Of(new Distribution(values.Select(value => -value)), bands));
    }

    [Fact]
    public void Turned_over_every_band_swaps_its_edges()
    {
        var negated = Percentiles.Of(OneToEleven, [Band.Of(90m)]).Negated();

        negated.Median.ShouldBe(-6m);
        negated.Bands.ShouldBe([
            new BandEdges(Band.Likely, -8.5m, -3.5m),
            new BandEdges(Band.Wide, -10m, -2m),
            new BandEdges(Band.Of(90m), -10.5m, -1.5m),
        ]);
        (negated.P10, negated.P90).ShouldBe((-10m, -2m));
    }

    [Fact]
    public void The_percentiles_are_written_with_every_band() =>
        Percentiles.Of(OneToEleven, [Band.Of(90m)]).ToString().ShouldBe("median 6, 50% 3.5 to 8.5, 80% 2 to 10, 90% 1.5 to 10.5");
}
