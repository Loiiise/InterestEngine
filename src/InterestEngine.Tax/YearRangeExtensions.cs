namespace InterestEngine.Tax;

/// <summary>Facts about an <see cref="IYearRange"/>.</summary>
public static class YearRangeExtensions
{
    /// <summary>
    /// Whether it applies in a calendar year: from <see cref="IYearRange.FromYear"/> up to and including
    /// <see cref="IYearRange.UntilYear"/>, where a missing year is no limit.
    /// </summary>
    /// <param name="range">The range.</param>
    /// <param name="year">The calendar year.</param>
    /// <exception cref="ArgumentNullException"><paramref name="range"/> is <see langword="null"/>.</exception>
    public static bool AppliesIn(this IYearRange range, int year)
    {
        ArgumentNullException.ThrowIfNull(range);
        return (range.FromYear is not { } from || year >= from) && (range.UntilYear is not { } until || year <= until);
    }

    /// <summary>Whether two ranges share a calendar year.</summary>
    internal static bool Overlaps(this IYearRange range, IYearRange other) =>
        (range.FromYear ?? int.MinValue) <= (other.UntilYear ?? int.MaxValue)
        && (other.FromYear ?? int.MinValue) <= (range.UntilYear ?? int.MaxValue);
}
