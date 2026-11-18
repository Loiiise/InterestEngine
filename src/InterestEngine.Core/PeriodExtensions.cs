namespace InterestEngine.Core;

/// <summary>Facts about a <see cref="Period"/>.</summary>
public static class PeriodExtensions
{
    /// <summary>
    /// The number of periods in a year: 1 for <see cref="Period.Year"/>, 12 for <see cref="Period.Month"/>.
    /// </summary>
    /// <param name="period">The period.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is not a defined value.</exception>
    public static int PeriodsPerYear(this Period period) => throw new NotImplementedException();
}
