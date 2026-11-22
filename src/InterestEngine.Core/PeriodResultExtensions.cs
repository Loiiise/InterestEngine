namespace InterestEngine.Core;

/// <summary>Facts worked out from the results of a calculation, and summaries of several of them.</summary>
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

    /// <summary>
    /// Summarizes the results of consecutive periods into one result of the same type that covers them all, as if they
    /// were one longer period. Money that moves in the periods is summed, balances and other figures of a moment come
    /// from the first or the last period, and the rates are compounded over the whole span: Π(1 + rate) - 1, not per
    /// year.
    /// </summary>
    /// <remarks>
    /// <para>The figures of every result combine as follows; each result type documents its own figures on its
    /// override of <c>Combine</c>:</para>
    /// <list type="bullet">
    /// <item><see cref="PeriodResult.OpeningBalance"/> is the first period's.</item>
    /// <item><see cref="PeriodResult.Adjustment"/>, <see cref="PeriodResult.Interest"/> and the engine's other money
    /// that moves in a period (contributions, payments, taxes, incomes, …) are summed, nominal and real alike.</item>
    /// <item><see cref="PeriodResult.ClosingBalance"/>, <see cref="PeriodResult.PriceIndex"/>, every running total and
    /// the engine's other figures of a moment (a home value, a deferred tax, …) are the last period's.</item>
    /// <item><see cref="PeriodResult.InterestRate"/> and <see cref="PeriodResult.InflationRate"/> are the rates of the
    /// periods compounded, Π(1 + rate) - 1, and <see cref="PeriodResult.RealInterestRate"/> follows from them by the
    /// Fisher equation. They are the rates of the summary's own span, not per year: a year of months at 5 % a year
    /// gives 5 %, and thirty years give about 332 %. The interest rate is time-weighted: what one unit that stayed in
    /// all along grew by, whenever money came in or went out.</item>
    /// <item><see cref="PeriodResult.PeriodNumber"/> is the last period, <see cref="PeriodResult.PeriodCount"/> the
    /// number of periods, and <see cref="PeriodResult.FirstPeriodNumber"/> the first.</item>
    /// </list>
    /// <para>
    /// So opening balance + adjustment + interest = closing balance holds for a summary too, and for a summary from the
    /// first period on, every summed figure equals the running total of the last period. The results may themselves be
    /// summaries: summarizing the years of a calculation gives the same result as summarizing its periods. A single
    /// result is its own summary. The years of a monthly calculation are
    /// <c>results.Chunk(12).Select(year =&gt; year.Summarize())</c>.
    /// </para>
    /// <para>
    /// A summary is a report: it isn't meant to be handed back to an engine as the result of a period.
    /// </para>
    /// </remarks>
    /// <typeparam name="TResult">The type of the results.</typeparam>
    /// <param name="results">The results of consecutive periods of one calculation, in order.</param>
    /// <returns>One result that covers all the periods of <paramref name="results"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="results"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="results"/> is empty or contains <see langword="null"/>; holds results of different types; or holds
    /// results that aren't consecutive periods, each starting right after the one before, such as the random runs of one
    /// period, or that don't come from the same calculation, such as mortgages with different loan parts.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// The type of the results derives from <see cref="PeriodResult"/> without combining its own figures.
    /// </exception>
    public static TResult Summarize<TResult>(this IEnumerable<TResult> results)
        where TResult : PeriodResult
    {
        ArgumentNullException.ThrowIfNull(results);

        using var enumerator = results.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            throw new ArgumentException("At least one result is required.", nameof(results));
        }

        var summary = enumerator.Current ?? throw new ArgumentException("A result is null.", nameof(results));
        var type = summary.GetType();

        while (enumerator.MoveNext())
        {
            var next = enumerator.Current ?? throw new ArgumentException("A result is null.", nameof(results));
            if (next.GetType() != type)
            {
                throw new ArgumentException(
                    $"The results are of different types: {type.Name} and {next.GetType().Name}.",
                    nameof(results));
            }

            if (next.FirstPeriodNumber != summary.PeriodNumber + 1)
            {
                throw new ArgumentException(
                    $"The results must be consecutive periods of one calculation, but period {next.FirstPeriodNumber} "
                        + $"doesn't follow period {summary.PeriodNumber}.",
                    nameof(results));
            }

            // A derived type that doesn't override Combine gets a plain PeriodResult back, without its own figures.
            var combined = PeriodResult.CombineInOrder(summary, next);
            if (combined.GetType() != type)
            {
                throw new NotSupportedException(
                    $"{type.Name} derives from {nameof(PeriodResult)} without combining its own figures, so its results "
                        + "can't be summarized.");
            }

            summary = (TResult)combined;
        }

        return summary;
    }

    /// <summary>
    /// Summarizes the scenario results of consecutive periods into one scenario result that covers them all: every
    /// scenario and every random run is summarized along its own path, as
    /// <see cref="Summarize{TResult}(IEnumerable{TResult})"/> does. Its rates are compounded over the whole span,
    /// Π(1 + rate) - 1, not per year.
    /// </summary>
    /// <remarks>
    /// Because every random run is summarized on its own, a distribution over the summary's
    /// <see cref="ScenarioResult{TResult}.RandomRuns"/> is one over whole runs: the median of the total taxes paid over
    /// thirty years, say, which can't be read from the distributions of the separate periods.
    /// </remarks>
    /// <typeparam name="TResult">The type of the result of one scenario.</typeparam>
    /// <param name="results">The scenario results of consecutive periods of one calculation, in order.</param>
    /// <returns>One scenario result that covers all the periods of <paramref name="results"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="results"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="results"/> is empty or contains <see langword="null"/>; its results have different numbers of
    /// random runs; or the results of a scenario or a run can't be summarized, as
    /// <see cref="Summarize{TResult}(IEnumerable{TResult})"/> describes.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// The type of the results derives from <see cref="PeriodResult"/> without combining its own figures.
    /// </exception>
    public static ScenarioResult<TResult> Summarize<TResult>(this IEnumerable<ScenarioResult<TResult>> results)
        where TResult : PeriodResult
    {
        ArgumentNullException.ThrowIfNull(results);

        ScenarioResult<TResult>[] periods = [.. results];
        if (periods.Length == 0)
        {
            throw new ArgumentException("At least one result is required.", nameof(results));
        }

        if (Array.Exists(periods, period => period is null))
        {
            throw new ArgumentException("A result is null.", nameof(results));
        }

        var runs = periods[0].RandomRuns.Count;
        if (Array.Exists(periods, period => period.RandomRuns.Count != runs))
        {
            throw new ArgumentException("The results have different numbers of random runs.", nameof(results));
        }

        return new ScenarioResult<TResult>(
            periods.Select(period => period.Minimum).Summarize(),
            periods.Select(period => period.Maximum).Summarize(),
            periods.Select(period => period.Average).Summarize(),
            new RandomRuns<TResult>(
                Enumerable.Range(0, runs).Select(run => periods.Select(period => period.RandomRuns[run]).Summarize())));
    }
}
