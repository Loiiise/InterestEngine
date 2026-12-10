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
    private readonly decimal _p10;
    private readonly decimal _p25;
    private readonly decimal _p75;
    private readonly decimal _p90;

    /// <summary>The percentiles of the standard bands alone.</summary>
    /// <param name="p10">The 10th percentile.</param>
    /// <param name="p25">The 25th percentile.</param>
    /// <param name="median">The 50th percentile.</param>
    /// <param name="p75">The 75th percentile.</param>
    /// <param name="p90">The 90th percentile.</param>
    public Percentiles(decimal p10, decimal p25, decimal median, decimal p75, decimal p90)
    {
        _p10 = p10;
        _p25 = p25;
        Median = median;
        _p75 = p75;
        _p90 = p90;
    }

    /// <summary>The median and the edges of every band.</summary>
    /// <param name="median">The 50th percentile.</param>
    /// <param name="bands">The edges of every band, in any order: each band once, the <see cref="Band.Standard"/> bands among them.</param>
    /// <exception cref="ArgumentNullException"><paramref name="bands"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// A band is there twice, a standard band is missing, or a band wasn't made with <see cref="Band.Of"/>.
    /// </exception>
    public Percentiles(decimal median, IEnumerable<BandEdges> bands) => throw new NotImplementedException();

    /// <summary>The 50th percentile: the value the bands centre on.</summary>
    public decimal Median { get; }

    /// <summary>The 10th percentile: the low edge of <see cref="Band.Wide"/>.</summary>
    public decimal P10 => _p10;

    /// <summary>The 25th percentile: the low edge of <see cref="Band.Likely"/>.</summary>
    public decimal P25 => _p25;

    /// <summary>The 75th percentile: the high edge of <see cref="Band.Likely"/>.</summary>
    public decimal P75 => _p75;

    /// <summary>The 90th percentile: the high edge of <see cref="Band.Wide"/>.</summary>
    public decimal P90 => _p90;

    /// <summary>Every band measured with its edges, from the narrowest to the widest.</summary>
    public IReadOnlyList<BandEdges> Bands => throw new NotImplementedException();

    /// <summary>The edges of a band.</summary>
    /// <param name="band">One of the bands measured.</param>
    /// <exception cref="KeyNotFoundException">The band isn't measured.</exception>
    public BandEdges this[Band band] => throw new NotImplementedException();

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
        if (bands is not null && bands.Any())
        {
            throw new NotImplementedException();
        }

        return new Percentiles(
            distribution.Percentile(10m),
            distribution.Percentile(25m),
            distribution.Percentile(50m),
            distribution.Percentile(75m),
            distribution.Percentile(90m));
    }

    /// <summary>The percentiles of a single value, as a calculation with fixed rates has: every edge is that value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="bands">The bands to give besides the standard ones.</param>
    /// <exception cref="ArgumentException">A band wasn't made with <see cref="Band.Of"/>.</exception>
    public static Percentiles Single(decimal value, IEnumerable<Band>? bands = null)
    {
        if (bands is not null && bands.Any())
        {
            throw new NotImplementedException();
        }

        return new(value, value, value, value, value);
    }

    /// <summary>
    /// The percentiles of the figure turned over, such as a debt written below zero: every value negated, and the edges of
    /// each band swapped, so P10 becomes minus P90. That's exact for <c>PERCENTILE.INC</c>: the percentile <i>p</i> of the
    /// negated values is minus the percentile 100 − <i>p</i> of the values.
    /// </summary>
    public Percentiles Negated() => throw new NotImplementedException();

    /// <summary>Whether two sets of percentiles hold the same bands with the same values.</summary>
    /// <param name="other">The other percentiles.</param>
    public bool Equals(Percentiles? other) =>
        other is not null
        && Median == other.Median
        && P10 == other.P10
        && P25 == other.P25
        && P75 == other.P75
        && P90 == other.P90;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Percentiles);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Median, P10, P25, P75, P90);

    /// <summary>The median and each band's edges, for messages: <c>median 6, 50% 3.5 to 8.5, 80% 2 to 10</c>.</summary>
    public override string ToString() => $"median {Median}, 50% {P25} to {P75}, 80% {P10} to {P90}";

    /// <summary>Whether two sets of percentiles are equal; see <see cref="Equals(Percentiles?)"/>.</summary>
    public static bool operator ==(Percentiles? left, Percentiles? right) => Equals(left, right);

    /// <summary>Whether two sets of percentiles differ; see <see cref="Equals(Percentiles?)"/>.</summary>
    public static bool operator !=(Percentiles? left, Percentiles? right) => !Equals(left, right);
}

/// <summary>The percentiles of an amount, nominal and in money of the first year.</summary>
/// <param name="Nominal">The percentiles of the nominal amounts.</param>
/// <param name="Real">The percentiles of the real amounts.</param>
public sealed record AmountPercentiles(Percentiles Nominal, Percentiles Real)
{
    /// <summary>The percentiles of a single amount: every edge is that amount.</summary>
    internal static AmountPercentiles Single(Amount amount, IEnumerable<Band>? bands = null) =>
        new(Percentiles.Single(amount.Nominal, bands), Percentiles.Single(amount.Real, bands));
}
