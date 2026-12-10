using System.Globalization;
using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// Where the random runs of one figure at one moment lie: the median and the edges of every band measured (see
/// <see cref="Band"/>), as Excel's <c>PERCENTILE.INC</c> works them out (<see cref="Distribution.Percentile"/>). The
/// <see cref="Band.Standard"/> bands are always among them: a page calls the median "most likely", P25–P75 the "likely
/// range" (half of the futures) and P10–P90 the "wide range" (8 in 10).
/// </summary>
public sealed class Percentiles : IEquatable<Percentiles>
{
    /// <summary>Every band measured with its edges, from the narrowest to the widest, the standard ones among them.</summary>
    private readonly BandEdges[] _bands;

    /// <summary>The percentiles of the standard bands alone.</summary>
    /// <param name="p10">The 10th percentile.</param>
    /// <param name="p25">The 25th percentile.</param>
    /// <param name="median">The 50th percentile.</param>
    /// <param name="p75">The 75th percentile.</param>
    /// <param name="p90">The 90th percentile.</param>
    public Percentiles(decimal p10, decimal p25, decimal median, decimal p75, decimal p90)
        : this([new BandEdges(Band.Likely, p25, p75), new BandEdges(Band.Wide, p10, p90)], median)
    {
    }

    /// <summary>The median and the edges of every band.</summary>
    /// <param name="median">The 50th percentile.</param>
    /// <param name="bands">The edges of every band, in any order: each band once, the <see cref="Band.Standard"/> bands among them.</param>
    /// <exception cref="ArgumentNullException"><paramref name="bands"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// A band is there twice, a standard band is missing, or a band wasn't made with <see cref="Band.Of"/>.
    /// </exception>
    public Percentiles(decimal median, IEnumerable<BandEdges> bands)
        : this(Checked(bands), median)
    {
    }

    /// <summary>The median and the edges of every band, already checked and sorted.</summary>
    private Percentiles(BandEdges[] sortedBands, decimal median)
    {
        _bands = sortedBands;
        Median = median;
    }

    /// <summary>The 50th percentile: the value the bands centre on.</summary>
    public decimal Median { get; }

    /// <summary>The 10th percentile: the low edge of <see cref="Band.Wide"/>.</summary>
    public decimal P10 => this[Band.Wide].Low;

    /// <summary>The 25th percentile: the low edge of <see cref="Band.Likely"/>.</summary>
    public decimal P25 => this[Band.Likely].Low;

    /// <summary>The 75th percentile: the high edge of <see cref="Band.Likely"/>.</summary>
    public decimal P75 => this[Band.Likely].High;

    /// <summary>The 90th percentile: the high edge of <see cref="Band.Wide"/>.</summary>
    public decimal P90 => this[Band.Wide].High;

    /// <summary>Every band measured with its edges, from the narrowest to the widest.</summary>
    public IReadOnlyList<BandEdges> Bands => _bands;

    /// <summary>The edges of a band.</summary>
    /// <param name="band">One of the bands measured.</param>
    /// <exception cref="KeyNotFoundException">The band isn't measured.</exception>
    public BandEdges this[Band band]
    {
        get
        {
            foreach (var edges in _bands)
            {
                if (edges.Band == band)
                {
                    return edges;
                }
            }

            throw new KeyNotFoundException($"The band {band} isn't measured.");
        }
    }

    /// <summary>
    /// The percentiles of a distribution over the runs: the median and the edges of the standard bands and of the bands
    /// asked for.
    /// </summary>
    /// <param name="distribution">The values of the figure across the runs.</param>
    /// <param name="bands">The bands to measure besides the standard ones; a band asked twice counts once.</param>
    /// <exception cref="ArgumentNullException"><paramref name="distribution"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A band wasn't made with <see cref="Band.Of"/>.</exception>
    public static Percentiles Of(Distribution distribution, IEnumerable<Band>? bands = null)
    {
        ArgumentNullException.ThrowIfNull(distribution);
        return Of(distribution, Band.Measured(bands));
    }

    /// <summary>The percentiles of a single value, as a calculation with fixed rates has: every edge is that value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="bands">The bands to give besides the standard ones.</param>
    /// <exception cref="ArgumentException">A band wasn't made with <see cref="Band.Of"/>.</exception>
    public static Percentiles Single(decimal value, IEnumerable<Band>? bands = null) => Single(value, Band.Measured(bands));

    /// <summary>
    /// The percentiles of the figure turned over, such as a debt written below zero: every value negated, and the edges of
    /// each band swapped, so P10 becomes minus P90. That's exact for <c>PERCENTILE.INC</c>: the percentile <i>p</i> of the
    /// negated values is minus the percentile 100 − <i>p</i> of the values.
    /// </summary>
    public Percentiles Negated() =>
        new([.. _bands.Select(edges => edges with { Low = -edges.High, High = -edges.Low })], -Median);

    /// <summary>The percentiles of a distribution at the bands measured (<see cref="Band.Measured"/>).</summary>
    internal static Percentiles Of(Distribution distribution, IReadOnlyList<Band> measured) =>
        new(
            [.. measured.Select(band => new BandEdges(band, distribution.Percentile(band.Lower), distribution.Percentile(band.Upper)))],
            distribution.Percentile(50m));

    /// <summary>The percentiles of a single value at the bands measured (<see cref="Band.Measured"/>).</summary>
    internal static Percentiles Single(decimal value, IReadOnlyList<Band> measured) =>
        new([.. measured.Select(band => new BandEdges(band, value, value))], value);

    /// <summary>Whether two sets of percentiles hold the same bands with the same values.</summary>
    /// <param name="other">The other percentiles.</param>
    public bool Equals(Percentiles? other) =>
        other is not null && Median == other.Median && _bands.AsSpan().SequenceEqual(other._bands);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Percentiles);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Median);
        foreach (var edges in _bands)
        {
            hash.Add(edges);
        }

        return hash.ToHashCode();
    }

    /// <summary>The median and each band's edges, for messages: <c>median 6, 50% 3.5 to 8.5, 80% 2 to 10</c>.</summary>
    public override string ToString() =>
        string.Join(
            ", ",
            _bands.Select(edges => string.Create(CultureInfo.InvariantCulture, $"{edges.Band} {edges.Low} to {edges.High}"))
                .Prepend(string.Create(CultureInfo.InvariantCulture, $"median {Median}")));

    /// <summary>Whether two sets of percentiles are equal; see <see cref="Equals(Percentiles?)"/>.</summary>
    public static bool operator ==(Percentiles? left, Percentiles? right) => Equals(left, right);

    /// <summary>Whether two sets of percentiles differ; see <see cref="Equals(Percentiles?)"/>.</summary>
    public static bool operator !=(Percentiles? left, Percentiles? right) => !Equals(left, right);

    /// <summary>The edges of every band, checked and sorted: each band made with <see cref="Band.Of"/> and there once, the standard ones among them.</summary>
    private static BandEdges[] Checked(IEnumerable<BandEdges> bands)
    {
        ArgumentNullException.ThrowIfNull(bands);
        var sorted = bands.ToArray();
        foreach (var edges in sorted)
        {
            edges.Band.ThrowIfNotMade(nameof(bands));
        }

        Array.Sort(sorted, (left, right) => left.Band.CompareTo(right.Band));
        for (var index = 1; index < sorted.Length; index++)
        {
            if (sorted[index].Band == sorted[index - 1].Band)
            {
                throw new ArgumentException($"The band {sorted[index].Band} is there twice: each band has one pair of edges.", nameof(bands));
            }
        }

        foreach (var standard in Band.Standard)
        {
            if (!Array.Exists(sorted, edges => edges.Band == standard))
            {
                throw new ArgumentException($"The standard band {standard} is missing: every set of percentiles has it.", nameof(bands));
            }
        }

        return sorted;
    }
}

/// <summary>The percentiles of an amount, nominal and in money of the first year.</summary>
/// <param name="Nominal">The percentiles of the nominal amounts.</param>
/// <param name="Real">The percentiles of the real amounts.</param>
public sealed record AmountPercentiles(Percentiles Nominal, Percentiles Real)
{
    /// <summary>The percentiles of a single amount at the bands measured (<see cref="Band.Measured"/>): every edge is that amount.</summary>
    internal static AmountPercentiles Single(Amount amount, IReadOnlyList<Band> measured) =>
        new(Percentiles.Single(amount.Nominal, measured), Percentiles.Single(amount.Real, measured));
}
