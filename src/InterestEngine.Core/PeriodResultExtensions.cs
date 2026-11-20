namespace InterestEngine.Core;

/// <summary>Facts worked out from the results of a calculation so far.</summary>
public static class PeriodResultExtensions
{
    /// <summary>
    /// The inflation over the year before the one the next period falls in: the price index at the start of that year
    /// divided by the one at the start of the year before, minus 1. It is 0 in the first year.
    /// </summary>
    /// <remarks>
    /// It is the figure <see cref="InterestEngineBase{TResult}"/> gives a period as
    /// <see cref="PeriodContext.PreviousYearInflationRate"/>, for engines that run their own loop, such as an engine made
    /// of other engines. The years are counted from the first period, <see cref="PeriodExtensions.PeriodsPerYear"/>
    /// periods each.
    /// </remarks>
    /// <param name="results">The results of every period calculated so far, in order.</param>
    /// <param name="period">The length of one period of the calculation.</param>
    /// <exception cref="ArgumentNullException"><paramref name="results"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is not a defined value.</exception>
    public static decimal PreviousYearInflationRate(this IReadOnlyList<PeriodResult> results, Period period)
    {
        ArgumentNullException.ThrowIfNull(results);
        var periodsPerYear = period.PeriodsPerYear();

        var yearsCompleted = results.Count / periodsPerYear;
        return yearsCompleted == 0
            ? 0m
            : PriceIndexAfter(yearsCompleted) / PriceIndexAfter(yearsCompleted - 1) - 1m;

        // The price index after a number of whole years: 1 at the start of the calculation.
        decimal PriceIndexAfter(int years) => years == 0 ? 1m : results[years * periodsPerYear - 1].PriceIndex;
    }
}
