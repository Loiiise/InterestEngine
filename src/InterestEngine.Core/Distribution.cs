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
    /// <summary>Creates the distribution of a list of values.</summary>
    /// <param name="values">The values, in any order. They are copied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="values"/> is empty.</exception>
    public Distribution(IEnumerable<decimal> values) => throw new NotImplementedException();

    /// <summary>The number of values.</summary>
    public int Count => throw new NotImplementedException();

    /// <summary>The values, from lowest to highest.</summary>
    public IReadOnlyList<decimal> Values => throw new NotImplementedException();

    /// <summary>The lowest value: the 0th percentile.</summary>
    /// <remarks>
    /// The lowest run, not <see cref="Scenario.Minimum"/>: that scenario takes the least favourable rate in every
    /// period and usually lies far below every run.
    /// </remarks>
    public decimal Lowest => throw new NotImplementedException();

    /// <summary>The highest value: the 100th percentile.</summary>
    /// <remarks>
    /// The highest run, not <see cref="Scenario.Maximum"/>: that scenario takes the most favourable rate in every
    /// period and usually lies far above every run.
    /// </remarks>
    public decimal Highest => throw new NotImplementedException();

    /// <summary>The arithmetic mean of the values.</summary>
    public decimal Mean => throw new NotImplementedException();

    /// <summary>The middle value: the 50th percentile.</summary>
    public decimal Median => throw new NotImplementedException();

    /// <summary>
    /// The value at a percentile, interpolated linearly between the two nearest values: the method of Excel's
    /// PERCENTILE.INC and NumPy's default. The 0th percentile is the lowest value, the 100th the highest.
    /// </summary>
    /// <param name="percentile">The percentile, from 0 to 100: <c>10</c> is P10.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="percentile"/> is below 0 or above 100.</exception>
    public decimal Percentile(decimal percentile) => throw new NotImplementedException();
}
