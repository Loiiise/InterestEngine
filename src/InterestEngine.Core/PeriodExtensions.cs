namespace InterestEngine.Core;

/// <summary>Facts about a <see cref="Period"/>.</summary>
public static class PeriodExtensions
{
    /// <summary>
    /// The number of periods in a year: 1 for <see cref="Period.Year"/>, 12 for <see cref="Period.Month"/>.
    /// </summary>
    /// <param name="period">The period.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is not a defined value.</exception>
    public static int PeriodsPerYear(this Period period) => period switch
    {
        Period.Year => 1,
        Period.Month => 12,
        _ => throw new ArgumentOutOfRangeException(nameof(period), period, "The period is not a defined value."),
    };

    /// <summary>
    /// The year of the calculation a period falls in, starting at 1: the years are counted from the first period,
    /// <see cref="PeriodsPerYear"/> periods each.
    /// </summary>
    /// <param name="period">The length of one period.</param>
    /// <param name="periodNumber">The number of the period, starting at 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="period"/> is not a defined value, or <paramref name="periodNumber"/> is less than 1.
    /// </exception>
    public static int YearOf(this Period period, int periodNumber) =>
        (periodNumber - 1) / PeriodsPerYearOf(period, periodNumber) + 1;

    /// <summary>Whether a period is the first of a year of the calculation.</summary>
    /// <param name="period">The length of one period.</param>
    /// <param name="periodNumber">The number of the period, starting at 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="period"/> is not a defined value, or <paramref name="periodNumber"/> is less than 1.
    /// </exception>
    public static bool IsFirstPeriodOfYear(this Period period, int periodNumber) =>
        (periodNumber - 1) % PeriodsPerYearOf(period, periodNumber) == 0;

    /// <summary>Whether a period is the last of a year of the calculation, so the year is complete after it.</summary>
    /// <param name="period">The length of one period.</param>
    /// <param name="periodNumber">The number of the period, starting at 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="period"/> is not a defined value, or <paramref name="periodNumber"/> is less than 1.
    /// </exception>
    public static bool IsLastPeriodOfYear(this Period period, int periodNumber) =>
        periodNumber % PeriodsPerYearOf(period, periodNumber) == 0;

    /// <summary>The number of periods in a year, once the period and the number of a period in it are checked.</summary>
    private static int PeriodsPerYearOf(Period period, int periodNumber)
    {
        var periodsPerYear = period.PeriodsPerYear();
        ArgumentOutOfRangeException.ThrowIfLessThan(periodNumber, 1);
        return periodsPerYear;
    }
}
