using InterestEngine.Core;

namespace InterestEngine.Data.Rates;

/// <summary>
/// Estimates from history how an interest rate moved with inflation, as the <see cref="RateMovement"/> of the random
/// scenario: how strongly it followed inflation (<see cref="RateMovement.Correlation"/>) and how slowly both changed
/// (<see cref="RateMovement.Persistence"/>).
/// </summary>
/// <remarks>
/// <para>
/// The random scenario gives each rate a hidden standard normal position that keeps a share of itself every year and takes
/// a fresh shock, partly shared with inflation, and places it in the rate's range by the normal distribution. The estimate
/// takes the same view of history:
/// </para>
/// <list type="number">
/// <item>It takes the years from the span where both series have a rate.</item>
/// <item>
/// It turns each series into positions: it ranks the rates of those years (ties share their average rank) and takes the
/// standard normal quantile of (rank − ½) / n, with <see cref="StandardNormal.InverseCdf"/>.
/// </item>
/// <item>
/// The persistence is the correlation of a position with the position of the year before, over every pair of consecutive
/// years of both series together, kept between 0 and 1.
/// </item>
/// <item>
/// The correlation is the correlation of the two series' shocks, a year's position minus the persistence times the
/// position of the year before, over the same pairs, kept between −1 and 1.
/// </item>
/// </list>
/// <para>
/// A correlation that can't be worked out, as of a series that doesn't vary, counts as 0. Both are rounded to four
/// decimals.
/// </para>
/// </remarks>
public static class MovementEstimate
{
    /// <summary>The fewest pairs of consecutive years an estimate takes.</summary>
    private const int FewestPairs = 3;

    /// <summary>How an interest rate moved with inflation over a span of years.</summary>
    /// <param name="inflation">The inflation, a series of <see cref="RateKind.Inflation"/>.</param>
    /// <param name="interest">The interest rate, a series of any other kind.</param>
    /// <param name="fromYear">The first year to count; every year from the start when <see langword="null"/>.</param>
    /// <param name="toYear">The last year to count; every year to the end when <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">A series is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="inflation"/> isn't inflation, or <paramref name="interest"/> is.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="toYear"/> comes before <paramref name="fromYear"/>, or there are fewer than three pairs of
    /// consecutive years in which both series have a rate.
    /// </exception>
    public static RateMovement Of(RateSeries inflation, RateSeries interest, int? fromYear = null, int? toYear = null)
    {
        ArgumentNullException.ThrowIfNull(inflation);
        ArgumentNullException.ThrowIfNull(interest);
        return Estimate([(inflation, interest)], fromYear, toYear);
    }

    /// <summary>
    /// How interest rates moved with inflation, from several pairs of series together: every pair turns its own years into
    /// positions, and then every pair of consecutive years of all of them counts the same.
    /// </summary>
    /// <param name="pairs">Each an inflation series and an interest rate, as <see cref="Of"/> takes them.</param>
    /// <param name="fromYear">The first year to count; every year from the start when <see langword="null"/>.</param>
    /// <param name="toYear">The last year to count; every year to the end when <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="pairs"/> or a series in it is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A pair's inflation isn't inflation, or its interest rate is.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="toYear"/> comes before <paramref name="fromYear"/>, or all pairs together have fewer than three
    /// pairs of consecutive years.
    /// </exception>
    public static RateMovement Pooled(
        IEnumerable<(RateSeries Inflation, RateSeries Interest)> pairs,
        int? fromYear = null,
        int? toYear = null)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        (RateSeries Inflation, RateSeries Interest)[] all = [.. pairs];
        foreach (var (inflation, interest) in all)
        {
            ArgumentNullException.ThrowIfNull(inflation, nameof(pairs));
            ArgumentNullException.ThrowIfNull(interest, nameof(pairs));
        }

        return Estimate(all, fromYear, toYear);
    }

    /// <summary>The estimate over the consecutive years of every pair of series.</summary>
    private static RateMovement Estimate(IReadOnlyList<(RateSeries Inflation, RateSeries Interest)> pairs, int? fromYear, int? toYear)
    {
        if (toYear < fromYear)
        {
            throw new ArgumentOutOfRangeException(nameof(toYear), toYear, "The span ends before it starts.");
        }

        // Each step from one year to the next, as positions: inflation's and the interest rate's, before and after.
        var steps = new List<(double InflationBefore, double InflationAfter, double InterestBefore, double InterestAfter)>();
        foreach (var (inflation, interest) in pairs)
        {
            if (inflation.Kind != RateKind.Inflation)
            {
                throw new ArgumentException($"The inflation is a series of {inflation.Kind}.", nameof(pairs));
            }

            if (interest.Kind == RateKind.Inflation)
            {
                throw new ArgumentException("The interest rate is a series of inflation.", nameof(pairs));
            }

            int[] years =
            [
                .. inflation.Years.Select(year => year.Year)
                    .Where(year => year >= (fromYear ?? int.MinValue) && year <= (toYear ?? int.MaxValue) && interest.In(year) is not null),
            ];
            var inflationPositions = Positions([.. years.Select(year => inflation.In(year)!.Value)]);
            var interestPositions = Positions([.. years.Select(year => interest.In(year)!.Value)]);
            for (var index = 1; index < years.Length; index++)
            {
                if (years[index] == years[index - 1] + 1)
                {
                    steps.Add((inflationPositions[index - 1], inflationPositions[index], interestPositions[index - 1], interestPositions[index]));
                }
            }
        }

        if (steps.Count < FewestPairs)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pairs),
                steps.Count,
                $"There are fewer than {FewestPairs} pairs of consecutive years in which both rates are known.");
        }

        // Persistence: how much of a position is left a year later, both rates' steps together.
        double[] before = [.. steps.Select(step => step.InflationBefore), .. steps.Select(step => step.InterestBefore)];
        double[] after = [.. steps.Select(step => step.InflationAfter), .. steps.Select(step => step.InterestAfter)];
        var persistence = Math.Clamp(Correlation(before, after), 0, 1);

        // Correlation: how much of its fresh shock the interest rate shares with inflation.
        double[] inflationShocks = [.. steps.Select(step => step.InflationAfter - persistence * step.InflationBefore)];
        double[] interestShocks = [.. steps.Select(step => step.InterestAfter - persistence * step.InterestBefore)];
        var correlation = Math.Clamp(Correlation(inflationShocks, interestShocks), -1, 1);

        return new RateMovement { Correlation = Rounded(correlation), Persistence = Rounded(persistence) };
    }

    /// <summary>
    /// The rates as positions: the standard normal quantile of (rank − ½) / n, ties sharing their average rank.
    /// </summary>
    private static double[] Positions(decimal[] rates)
    {
        var order = Enumerable.Range(0, rates.Length).OrderBy(index => rates[index]).ToArray();
        var positions = new double[rates.Length];
        for (var start = 0; start < order.Length;)
        {
            var end = start;
            while (end + 1 < order.Length && rates[order[end + 1]] == rates[order[start]])
            {
                end++;
            }

            // Ranks start at 1: the tied values from start to end share the average of their ranks.
            var rank = (start + end) / 2.0 + 1;
            var position = StandardNormal.InverseCdf((rank - 0.5) / rates.Length);
            for (var index = start; index <= end; index++)
            {
                positions[order[index]] = position;
            }

            start = end + 1;
        }

        return positions;
    }

    /// <summary>The Pearson correlation of two lists of the same length; 0 when either doesn't vary.</summary>
    private static double Correlation(double[] first, double[] second)
    {
        var firstMean = first.Average();
        var secondMean = second.Average();
        double products = 0, firstSquares = 0, secondSquares = 0;
        for (var index = 0; index < first.Length; index++)
        {
            var a = first[index] - firstMean;
            var b = second[index] - secondMean;
            products += a * b;
            firstSquares += a * a;
            secondSquares += b * b;
        }

        return firstSquares <= 0 || secondSquares <= 0 ? 0 : products / Math.Sqrt(firstSquares * secondSquares);
    }

    /// <summary>A value rounded to four decimals.</summary>
    private static decimal Rounded(double value) => Math.Round((decimal)value, 4, MidpointRounding.AwayFromZero);
}
