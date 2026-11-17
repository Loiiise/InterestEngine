namespace InterestEngine.Core;

/// <summary>
/// The values one figure took across the random runs of a period, such as every run's closing balance, and the
/// statistics that describe them.
/// </summary>
/// <remarks>
/// A percentile describes one figure in one period. The runs at the 10th percentile of two periods, or of two
/// figures, are usually different runs, so a line through the 10th percentile of every period is a band, not a path.
/// </remarks>
public sealed class Distribution
{
    private readonly decimal[] _values;

    /// <summary>Creates the distribution of a list of values.</summary>
    /// <param name="values">The values, in any order. They are copied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="values"/> is empty.</exception>
    public Distribution(IEnumerable<decimal> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        decimal[] sorted = [.. values];
        if (sorted.Length == 0)
        {
            throw new ArgumentException("At least one value is required.", nameof(values));
        }

        Array.Sort(sorted);
        _values = sorted;
        Values = Array.AsReadOnly(sorted);
        Mean = sorted.Sum() / sorted.Length;
    }

    /// <summary>The number of values.</summary>
    public int Count => _values.Length;

    /// <summary>The values, from lowest to highest.</summary>
    public IReadOnlyList<decimal> Values { get; }

    /// <summary>The lowest value: the 0th percentile.</summary>
    /// <remarks>
    /// The lowest run, not <see cref="Scenario.Minimum"/>: that scenario takes the least favourable rate in every
    /// period and usually lies far below every run.
    /// </remarks>
    public decimal Lowest => _values[0];

    /// <summary>The highest value: the 100th percentile.</summary>
    /// <remarks>
    /// The highest run, not <see cref="Scenario.Maximum"/>: that scenario takes the most favourable rate in every
    /// period and usually lies far above every run.
    /// </remarks>
    public decimal Highest => _values[^1];

    /// <summary>The arithmetic mean of the values.</summary>
    public decimal Mean { get; }

    /// <summary>The middle value: the 50th percentile.</summary>
    public decimal Median => Percentile(50m);

    /// <summary>
    /// The value at a percentile, interpolated linearly between the two nearest values: the method of Excel's
    /// PERCENTILE.INC and NumPy's default. The 0th percentile is the lowest value, the 100th the highest.
    /// </summary>
    /// <param name="percentile">The percentile, from 0 to 100: <c>10</c> is P10.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="percentile"/> is below 0 or above 100.</exception>
    public decimal Percentile(decimal percentile)
    {
        if (percentile is < 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(percentile),
                percentile,
                "The percentile is not between 0 and 100.");
        }

        // The value at rank (n - 1) * p / 100, counting from 0, or between the two values around that rank.
        var rank = (_values.Length - 1) * percentile / 100m;
        var below = (int)decimal.Floor(rank);
        var fraction = rank - below;
        return fraction == 0m ? _values[below] : _values[below] + (_values[below + 1] - _values[below]) * fraction;
    }
}
