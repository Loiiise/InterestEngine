using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// Where the random runs of one figure at one moment lie: the 10th, 25th, 50th, 75th and 90th percentile, as Excel's
/// <c>PERCENTILE.INC</c> works them out (<see cref="Distribution.Percentile"/>). A page calls the median "most likely",
/// P25–P75 the "likely range" (half of the futures) and P10–P90 the "wide range" (8 in 10).
/// </summary>
/// <param name="P10">The 10th percentile.</param>
/// <param name="P25">The 25th percentile.</param>
/// <param name="Median">The 50th percentile.</param>
/// <param name="P75">The 75th percentile.</param>
/// <param name="P90">The 90th percentile.</param>
public readonly record struct Percentiles(decimal P10, decimal P25, decimal Median, decimal P75, decimal P90)
{
    /// <summary>The percentiles of a distribution over the runs.</summary>
    /// <param name="distribution">The values of the figure across the runs.</param>
    /// <exception cref="ArgumentNullException"><paramref name="distribution"/> is <see langword="null"/>.</exception>
    public static Percentiles Of(Distribution distribution)
    {
        ArgumentNullException.ThrowIfNull(distribution);
        return new Percentiles(
            distribution.Percentile(10m),
            distribution.Percentile(25m),
            distribution.Percentile(50m),
            distribution.Percentile(75m),
            distribution.Percentile(90m));
    }

    /// <summary>The percentiles of a single value, as a calculation with fixed rates has: all five are that value.</summary>
    /// <param name="value">The value.</param>
    public static Percentiles Single(decimal value) => new(value, value, value, value, value);
}

/// <summary>The percentiles of an amount, nominal and in money of the first year.</summary>
/// <param name="Nominal">The percentiles of the nominal amounts.</param>
/// <param name="Real">The percentiles of the real amounts.</param>
public sealed record AmountPercentiles(Percentiles Nominal, Percentiles Real)
{
    /// <summary>The percentiles of a single amount: all five are that amount.</summary>
    internal static AmountPercentiles Single(Amount amount) =>
        new(Percentiles.Single(amount.Nominal), Percentiles.Single(amount.Real));
}
