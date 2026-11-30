using InterestEngine.Core;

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
    private readonly YearRate[] _years;
    private readonly Dictionary<int, decimal> _rates;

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
        IEnumerable<LocalizedText> notes)
    {
        if (!Enum.IsDefined(country))
        {
            throw new ArgumentOutOfRangeException(nameof(country), country, "The country is not a defined value.");
        }

        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind of rate is not a defined value.");
        }

        _years = Copy(years, nameof(years));
        Sources = Copy(sources, nameof(sources));
        Notes = Copy(notes, nameof(notes));
        if (_years.Length == 0)
        {
            throw new ArgumentException("A series needs at least one year.", nameof(years));
        }

        for (var index = 0; index < _years.Length; index++)
        {
            var year = _years[index];
            if (index > 0 && year.Year <= _years[index - 1].Year)
            {
                throw new ArgumentException($"The years aren't oldest first, or {year.Year} comes twice.", nameof(years));
            }

            if (year.Rate <= -1m)
            {
                throw new ArgumentOutOfRangeException(nameof(years), year.Rate, $"The rate of {year.Year} is −100 % or below.");
            }
        }

        _rates = _years.ToDictionary(year => year.Year, year => year.Rate);
        Country = country;
        Kind = kind;
        KnownOn = knownOn;
    }

    /// <summary>The country the rates are of.</summary>
    public Country Country { get; }

    /// <summary>The kind of rate.</summary>
    public RateKind Kind { get; }

    /// <summary>The yearly rates, oldest first; a missing year is a gap.</summary>
    public IReadOnlyList<YearRate> Years => _years;

    /// <summary>The first year with a rate.</summary>
    public int FirstYear => _years[0].Year;

    /// <summary>The last year with a rate.</summary>
    public int LastYear => _years[^1].Year;

    /// <summary>The date the figures were known on.</summary>
    public DateOnly KnownOn { get; }

    /// <summary>Where the figures come from.</summary>
    public IReadOnlyList<Source> Sources { get; }

    /// <summary>What the series is, and what it approximates, in English and in Dutch.</summary>
    public IReadOnlyList<LocalizedText> Notes { get; }

    /// <summary>The rate of a calendar year.</summary>
    /// <param name="year">The calendar year.</param>
    /// <returns>The rate; <see langword="null"/> in a gap, and before or after the series.</returns>
    public decimal? In(int year) => _rates.TryGetValue(year, out var rate) ? rate : null;

    /// <summary>Summarizes the years from <paramref name="fromYear"/> to <paramref name="toYear"/>, both included.</summary>
    /// <param name="fromYear">The first year to count; the first of the series when <see langword="null"/>.</param>
    /// <param name="toYear">The last year to count; the last of the series when <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="toYear"/> comes before <paramref name="fromYear"/>, or the span holds fewer than two years with a
    /// rate.
    /// </exception>
    public RateSummary Summarize(int? fromYear = null, int? toYear = null)
    {
        if (toYear < fromYear)
        {
            throw new ArgumentOutOfRangeException(nameof(toYear), toYear, "The span ends before it starts.");
        }

        var first = fromYear ?? FirstYear;
        var last = toYear ?? LastYear;
        var years = Array.FindAll(_years, year => year.Year >= first && year.Year <= last);
        if (years.Length < 2)
        {
            throw new ArgumentOutOfRangeException(
                fromYear is null ? nameof(toYear) : nameof(fromYear),
                $"From {first} to {last} the series has fewer than two years with a rate.");
        }

        var rates = Array.ConvertAll(years, year => year.Rate);
        var distribution = new Distribution(rates);
        var average = rates.Sum() / rates.Length;
        var variance = rates.Sum(rate => (rate - average) * (rate - average)) / (rates.Length - 1);
        var growth = rates.Aggregate(1m, (product, rate) => product * (1 + rate));
        var percentile10 = distribution.Percentile(10m);
        var percentile90 = distribution.Percentile(90m);

        // A range is every value equally likely: its 10th and 90th percentiles lie an eighth of their distance inside its
        // ends.
        var margin = (percentile90 - percentile10) / 8;
        return new RateSummary
        {
            FromYear = years[0].Year,
            ToYear = years[^1].Year,
            Count = years.Length,
            Average = average,
            Compounded = DecimalPower.Root(growth, rates.Length) - 1,
            StandardDeviation = variance == 0m ? 0m : DecimalPower.Root(variance, 2),
            Lowest = distribution.Lowest,
            Highest = distribution.Highest,
            Percentile10 = percentile10,
            Median = distribution.Median,
            Percentile90 = percentile90,
            SuggestedRange = Rate.Range(percentile10 - margin, percentile90 + margin),
        };
    }

    /// <summary>A copy of a list, without missing items.</summary>
    /// <exception cref="ArgumentNullException">The list or one of its items is <see langword="null"/>.</exception>
    private static T[] Copy<T>(IEnumerable<T> items, string name)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(items, name);
        T[] copy = [.. items];
        return Array.IndexOf(copy, null) >= 0 ? throw new ArgumentNullException(name, "An item is missing.") : copy;
    }
}
