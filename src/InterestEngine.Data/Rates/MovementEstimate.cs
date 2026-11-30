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
    public static RateMovement Of(RateSeries inflation, RateSeries interest, int? fromYear = null, int? toYear = null) =>
        throw new NotImplementedException();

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
        int? toYear = null) =>
        throw new NotImplementedException();
}
