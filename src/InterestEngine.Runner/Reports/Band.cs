using System.Globalization;

namespace InterestEngine.Runner;

/// <summary>
/// A band of the random runs: the middle share of them, from one percentile to its mirror image, as many runs above it as
/// below it. A band of 95 % runs from P2.5 to P97.5. Its share is its <see cref="Coverage"/>.
/// </summary>
/// <remarks>
/// <para>
/// Bands are centred on the median, so they nest inside each other: the equal-tailed interval that ensembles and Monte
/// Carlo results are reported with, and what the GUM's Monte Carlo supplement (JCGM 101) calls the probabilistically
/// symmetric coverage interval. It describes how the outcomes spread under the ranges given; it isn't a confidence
/// interval.
/// </para>
/// <para>
/// An edge rests on the runs beyond it, so a band needs <see cref="RunsBeyondEachEdge"/> runs beyond each edge
/// (<see cref="RunsNeeded"/>): the number of runs below an edge is binomial, and ten on each side is the usual condition
/// for treating it as roughly normal. A band of 100 % isn't one: it would be the lowest and the highest run, which only
/// grow apart as more runs are calculated.
/// </para>
/// </remarks>
public readonly record struct Band : IComparable<Band>
{
    /// <summary>The fewest runs that must lie beyond each edge of a band.</summary>
    public const int RunsBeyondEachEdge = 10;

    /// <summary>The coverage in tenths of a percent: 950 is 95 %.</summary>
    private readonly int _tenths;

    private Band(int tenths) => _tenths = tenths;

    /// <summary>The middle half of the runs, from P25 to P75: a page's "likely range".</summary>
    public static Band Likely { get; } = new(500);

    /// <summary>The middle 80 % of the runs, from P10 to P90: a page's "wide range", 8 in 10.</summary>
    public static Band Wide { get; } = new(800);

    /// <summary>The bands every report measures: <see cref="Likely"/> and <see cref="Wide"/>.</summary>
    public static IReadOnlyList<Band> Standard { get; } = [Likely, Wide];

    /// <summary>
    /// The bands of a fan chart, widening step by step from the middle to the far tails: 50 %, 80 %, 90 %, 95 %, 98 % and
    /// 99 %. They need 2,000 runs, for the 99 %.
    /// </summary>
    public static IReadOnlyList<Band> Fan { get; } = [Likely, Wide, new(900), new(950), new(980), new(990)];

    /// <summary>The share of the runs inside the band, in percent as percentiles are: 95 for the middle 95 %.</summary>
    public decimal Coverage => _tenths / 10m;

    /// <summary>The percentile at the band's low edge: (100 − <see cref="Coverage"/>) / 2, so 2.5 for 95 %.</summary>
    public decimal Lower => (1_000 - _tenths) / 20m;

    /// <summary>The percentile at the band's high edge: (100 + <see cref="Coverage"/>) / 2, so 97.5 for 95 %.</summary>
    public decimal Upper => (1_000 + _tenths) / 20m;

    /// <summary>
    /// The fewest runs that put <see cref="RunsBeyondEachEdge"/> runs beyond each edge: 2,000 / (100 − <see cref="Coverage"/>),
    /// rounded up. 100 for 80 %, 400 for 95 %, 2,000 for 99 %.
    /// </summary>
    public int RunsNeeded
    {
        get
        {
            // Beyond the low edge lie (1,000 − tenths) / 2,000 of the runs; ten of them take 20,000 / (1,000 − tenths) runs.
            var outside = 1_000 - _tenths;
            return ((RunsBeyondEachEdge * 2_000) + outside - 1) / outside;
        }
    }

    /// <summary>The band with a coverage: <c>Band.Of(95m)</c> is the middle 95 %, from P2.5 to P97.5.</summary>
    /// <param name="coverage">The share of the runs inside it, in percent: above 0 and below 100, in steps of 0.1.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="coverage"/> isn't above 0 and below 100, or has more than one decimal.
    /// </exception>
    public static Band Of(decimal coverage)
    {
        if (coverage is <= 0m or >= 100m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(coverage), coverage, "A band holds more than none and less than all of the runs: above 0 and below 100.");
        }

        var tenths = coverage * 10m;
        if (tenths != decimal.Truncate(tenths))
        {
            throw new ArgumentOutOfRangeException(nameof(coverage), coverage, "A band goes in steps of 0.1, like 95 or 99.9.");
        }

        return new Band((int)tenths);
    }

    /// <summary>
    /// The fewest runs a calculation needs for the <see cref="Standard"/> bands and the bands asked for: what the widest of
    /// them needs, and never fewer than the standard bands' 100.
    /// </summary>
    /// <param name="bands">The bands asked for besides the standard ones; none when <see langword="null"/>.</param>
    /// <exception cref="ArgumentException">A band wasn't made with <see cref="Of"/>.</exception>
    public static int FewestRuns(IEnumerable<Band>? bands = null)
    {
        var fewest = Wide.RunsNeeded;
        foreach (var band in bands ?? [])
        {
            band.ThrowIfNotMade(nameof(bands));
            fewest = Math.Max(fewest, band.RunsNeeded);
        }

        return fewest;
    }

    /// <summary>Orders bands from the narrowest to the widest, as they nest.</summary>
    /// <param name="other">The band to compare with.</param>
    public int CompareTo(Band other) => _tenths.CompareTo(other._tenths);

    /// <summary>The coverage with a percent sign, without trailing zeros: <c>95%</c>, <c>99.9%</c>.</summary>
    public override string ToString() => $"{Coverage.ToString("0.#", CultureInfo.InvariantCulture)}%";

    /// <summary>
    /// The bands a report measures: the <see cref="Standard"/> ones and those asked for, each once, from the narrowest to
    /// the widest.
    /// </summary>
    /// <param name="bands">The bands asked for besides the standard ones; none when <see langword="null"/>.</param>
    /// <exception cref="ArgumentException">A band wasn't made with <see cref="Of"/>.</exception>
    internal static IReadOnlyList<Band> Measured(IEnumerable<Band>? bands)
    {
        if (bands is null)
        {
            return Standard;
        }

        var measured = new SortedSet<Band>(Standard);
        foreach (var band in bands)
        {
            band.ThrowIfNotMade(nameof(bands));
            measured.Add(band);
        }

        return measured.Count == Standard.Count ? Standard : [.. measured];
    }

    /// <summary>Refuses the default band, which holds none of the runs: every band is made with <see cref="Of"/>.</summary>
    /// <param name="parameter">The parameter the band came in.</param>
    /// <exception cref="ArgumentException">The band wasn't made with <see cref="Of"/>.</exception>
    internal void ThrowIfNotMade(string parameter)
    {
        if (_tenths == 0)
        {
            throw new ArgumentException($"A band is made with {nameof(Band)}.{nameof(Of)}, with a coverage above 0 and below 100.", parameter);
        }
    }
}

/// <summary>The two edges of a band: the values at its low and its high percentile.</summary>
/// <param name="Band">The band.</param>
/// <param name="Low">The value at <see cref="Band.Lower"/>.</param>
/// <param name="High">The value at <see cref="Band.Upper"/>.</param>
public readonly record struct BandEdges(Band Band, decimal Low, decimal High);
