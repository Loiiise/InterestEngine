namespace InterestEngine.Data.Rates;

/// <summary>
/// One kind of rate of one country, year by year: the history of, say, Dutch inflation. A year may be missing, as a gap,
/// when its figures weren't complete.
/// </summary>
/// <remarks>
/// <see cref="RateHistory"/> gives the series of the files; a series can also be made from figures of one's own, to
/// summarize them or estimate how they moved (<see cref="MovementEstimate"/>).
/// </remarks>
public sealed class RateSeries
{
    /// <summary>Makes a series from its yearly rates.</summary>
    /// <param name="country">The country the rates are of.</param>
    /// <param name="kind">The kind of rate.</param>
    /// <param name="years">The yearly rates, oldest first; years may be missing, but none may come twice.</param>
    /// <param name="knownOn">The date the figures were known on.</param>
    /// <param name="sources">Where the figures come from.</param>
    /// <param name="notes">What the series is, and what it approximates.</param>
    /// <exception cref="ArgumentNullException">A list or one of its items is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="country"/> or <paramref name="kind"/> is not a defined value, or a rate is −100 % or below.
    /// </exception>
    /// <exception cref="ArgumentException">There are no years, or they aren't oldest first, or a year comes twice.</exception>
    public RateSeries(
        Country country,
        RateKind kind,
        IEnumerable<YearRate> years,
        DateOnly knownOn,
        IEnumerable<Source> sources,
        IEnumerable<LocalizedText> notes) =>
        throw new NotImplementedException();

    /// <summary>The country the rates are of.</summary>
    public Country Country => throw new NotImplementedException();

    /// <summary>The kind of rate.</summary>
    public RateKind Kind => throw new NotImplementedException();

    /// <summary>The yearly rates, oldest first; a missing year is a gap.</summary>
    public IReadOnlyList<YearRate> Years => throw new NotImplementedException();

    /// <summary>The first year with a rate.</summary>
    public int FirstYear => throw new NotImplementedException();

    /// <summary>The last year with a rate.</summary>
    public int LastYear => throw new NotImplementedException();

    /// <summary>The date the figures were known on.</summary>
    public DateOnly KnownOn => throw new NotImplementedException();

    /// <summary>Where the figures come from.</summary>
    public IReadOnlyList<Source> Sources => throw new NotImplementedException();

    /// <summary>What the series is, and what it approximates, in English and in Dutch.</summary>
    public IReadOnlyList<LocalizedText> Notes => throw new NotImplementedException();

    /// <summary>The rate of a calendar year.</summary>
    /// <param name="year">The calendar year.</param>
    /// <returns>The rate; <see langword="null"/> in a gap, and before or after the series.</returns>
    public decimal? In(int year) => throw new NotImplementedException();

    /// <summary>Summarizes the years from <paramref name="fromYear"/> to <paramref name="toYear"/>, both included.</summary>
    /// <param name="fromYear">The first year to count; the first of the series when <see langword="null"/>.</param>
    /// <param name="toYear">The last year to count; the last of the series when <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="toYear"/> comes before <paramref name="fromYear"/>, or the span holds fewer than two years with a
    /// rate.
    /// </exception>
    public RateSummary Summarize(int? fromYear = null, int? toYear = null) => throw new NotImplementedException();
}
