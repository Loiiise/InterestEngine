namespace InterestEngine.Core;

/// <summary>
/// How the random interest rate and inflation of <see cref="Scenario.Random"/> move from period to period: how
/// strongly they move together, and how slowly they change.
/// </summary>
/// <remarks>
/// Whatever the movement, each period's rate stays uniformly distributed over its range, so a range means the same
/// with every movement; only how the rates depend on each other and on earlier periods changes.
/// </remarks>
public sealed record RateMovement
{
    /// <summary>
    /// Fresh, independent values every period: the random scenario as it was before rates could move together.
    /// </summary>
    public static RateMovement Independent { get; } = new();

    /// <summary>
    /// As interest rates moved with inflation in the euro countries from 2003: interest follows inflation a little and
    /// both keep part of where they were for a year or two, a <see cref="Correlation"/> of 0.2 and a
    /// <see cref="Persistence"/> of 0.6.
    /// </summary>
    /// <remarks>
    /// The values are the estimate of InterestEngine.Data's rate history, pooled over every interest rate of every euro
    /// country with that country's inflation (<c>RateHistory.Movement()</c>), rounded to 0.05: a correlation of 0.196 and
    /// a persistence of 0.578 with the figures up to 2025. A test there checks that they still match.
    /// </remarks>
    public static RateMovement Default { get; } = new() { Correlation = 0.2m, Persistence = 0.6m };

    /// <summary>
    /// How strongly the interest rate follows inflation, from -1 to 1. At 0 they move independently; at 1 the interest
    /// rate takes the same relative position in its range as inflation in every period, and at -1 the mirrored one.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below -1 or above 1.</exception>
    public decimal Correlation
    {
        get;
        init => field = value is >= -1m and <= 1m
            ? value
            : throw new ArgumentOutOfRangeException(
                nameof(Correlation),
                value,
                "The correlation is not between -1 and 1.");
    }

    /// <summary>
    /// How much of a rate's distance from the middle of its range is left a year later, from 0 to 1. At 0 every period
    /// draws fresh values; at 1 each run draws its values once and keeps them. Being per year, it makes monthly and
    /// yearly engines behave alike. A distance halves in ln 0.5 / ln persistence years: about 3 years at 0.8, and 16 months at 0.6.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 0 or above 1.</exception>
    public decimal Persistence
    {
        get;
        init => field = value is >= 0m and <= 1m
            ? value
            : throw new ArgumentOutOfRangeException(
                nameof(Persistence),
                value,
                "The persistence is not between 0 and 1.");
    }
}
