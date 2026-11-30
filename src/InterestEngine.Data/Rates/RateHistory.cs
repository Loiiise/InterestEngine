using InterestEngine.Core;

namespace InterestEngine.Data.Rates;

/// <summary>
/// The rates of the past: for every country a series of each kind of rate it has figures for, year by year. Inflation
/// comes from Eurostat (the HICP, from 1999), the interest rates from the ECB's MFI interest rate statistics (harmonised
/// from 2003, in the country's euro years). <see cref="Country.EuropeanUnion"/> holds the euro area as a whole.
/// </summary>
/// <remarks>
/// The files are part of the assembly, so nothing is fetched. A country's file is read the first time it is asked for,
/// and every series is built once: <see cref="Series"/> returns the same instance every time.
/// </remarks>
public static class RateHistory
{
    private const string ResourcePrefix = "InterestEngine.Data.Rates.Countries.";

    /// <summary>The countries whose file is part of the assembly, in the order of <see cref="Country"/>.</summary>
    private static readonly Lazy<Country[]> WithHistory = new(() =>
    {
        var names = typeof(RateHistory).Assembly.GetManifestResourceNames().ToHashSet(StringComparer.Ordinal);
        return [.. Enum.GetValues<Country>().Where(country => names.Contains(ResourceName(country)))];
    });

    /// <summary>Every country's series by kind, read from its file the first time they are asked for.</summary>
    private static readonly Dictionary<Country, Lazy<SortedDictionary<RateKind, RateSeries>>> Files =
        Enum.GetValues<Country>().ToDictionary(
            country => country,
            country => new Lazy<SortedDictionary<RateKind, RateSeries>>(() => Read(country)));

    /// <summary>The countries with a history, in the order of <see cref="Country"/>.</summary>
    public static IReadOnlyList<Country> Countries => WithHistory.Value;

    /// <summary>The kinds of rates a country has a series of, in the order of <see cref="RateKind"/>.</summary>
    /// <param name="country">The country.</param>
    /// <returns>The kinds; none for a country without a history.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="country"/> is not a defined value.</exception>
    public static IReadOnlyList<RateKind> Kinds(Country country)
    {
        Defined(country);
        return WithHistory.Value.Contains(country) ? [.. Files[country].Value.Keys] : [];
    }

    /// <summary>A country's series of one kind of rate.</summary>
    /// <param name="country">The country.</param>
    /// <param name="kind">The kind of rate.</param>
    /// <returns>The same instance every time.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="country"/> or <paramref name="kind"/> is not a defined value.
    /// </exception>
    /// <exception cref="ArgumentException">The country has no series of that kind.</exception>
    public static RateSeries Series(Country country, RateKind kind)
    {
        Defined(country);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind of rate is not a defined value.");
        }

        if (!WithHistory.Value.Contains(country))
        {
            throw new ArgumentException($"There is no rate history for {country}.", nameof(country));
        }

        return Files[country].Value.TryGetValue(kind, out var series)
            ? series
            : throw new ArgumentException($"There is no series of {kind} for {country}.", nameof(kind));
    }

    /// <summary>
    /// How one of a country's interest rates moved with its inflation (see <see cref="MovementEstimate.Of"/>).
    /// </summary>
    /// <param name="country">The country.</param>
    /// <param name="interest">The kind of interest rate; not <see cref="RateKind.Inflation"/>.</param>
    /// <param name="fromYear">The first year to count; every year from the start when <see langword="null"/>.</param>
    /// <param name="toYear">The last year to count; every year to the end when <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="country"/> or <paramref name="interest"/> is not a defined value, <paramref name="toYear"/> comes
    /// before <paramref name="fromYear"/>, or there are fewer than three pairs of consecutive years with both rates.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="interest"/> is inflation, or the country has no series of inflation or of that kind.
    /// </exception>
    public static RateMovement Movement(Country country, RateKind interest, int? fromYear = null, int? toYear = null)
    {
        Defined(country);
        if (interest == RateKind.Inflation)
        {
            throw new ArgumentException("Inflation has no movement against itself.", nameof(interest));
        }

        var rate = Series(country, interest);
        return MovementEstimate.Of(Series(country, RateKind.Inflation), rate, fromYear, toYear);
    }

    /// <summary>
    /// How interest rates moved with inflation in every country with a history together: every interest rate of every
    /// country paired with that country's inflation (see <see cref="MovementEstimate.Pooled"/>). The euro area as a whole
    /// (<see cref="Country.EuropeanUnion"/>) is left out, as its rates are averages of the countries' own.
    /// </summary>
    /// <param name="fromYear">The first year to count; every year from the start when <see langword="null"/>.</param>
    /// <param name="toYear">The last year to count; every year to the end when <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="toYear"/> comes before <paramref name="fromYear"/>, or there are fewer than three pairs of
    /// consecutive years.
    /// </exception>
    public static RateMovement Movement(int? fromYear = null, int? toYear = null) =>
        MovementEstimate.Pooled(
            from country in WithHistory.Value
            where country != Country.EuropeanUnion
            let series = Files[country].Value
            where series.ContainsKey(RateKind.Inflation)
            from interest in series
            where interest.Key != RateKind.Inflation
            select (series[RateKind.Inflation], interest.Value),
            fromYear,
            toYear);

    /// <summary>The name of a country's file in the assembly.</summary>
    private static string ResourceName(Country country) => $"{ResourcePrefix}{country}.json";

    /// <exception cref="ArgumentOutOfRangeException"><paramref name="country"/> is not a defined value.</exception>
    private static void Defined(Country country)
    {
        if (!Enum.IsDefined(country))
        {
            throw new ArgumentOutOfRangeException(nameof(country), country, "The country is not a defined value.");
        }
    }

    /// <summary>Reads a country's file and checks that it is the right one, with every kind at most once.</summary>
    /// <exception cref="InvalidOperationException">
    /// The file is missing, belongs to another country, has a series missing, or has a kind twice.
    /// </exception>
    private static SortedDictionary<RateKind, RateSeries> Read(Country country)
    {
        using var stream = typeof(RateHistory).Assembly.GetManifestResourceStream(ResourceName(country))
            ?? throw new InvalidOperationException($"There is no rate file for {country}.");
        var file = RateHistoryFile.Read(stream);
        if (file.Country != country)
        {
            throw new InvalidOperationException($"The rate file of {country} holds the rates of {file.Country}.");
        }

        var series = new SortedDictionary<RateKind, RateSeries>();
        foreach (var item in file.Series ?? [])
        {
            if (item is null)
            {
                throw new InvalidOperationException($"The rate file of {country} has a series missing.");
            }

            if (!series.TryAdd(item.Kind, new RateSeries(country, item.Kind, item.Years, file.KnownOn, item.Sources, item.Notes)))
            {
                throw new InvalidOperationException($"The rate file of {country} has two series of {item.Kind}.");
            }
        }

        return series;
    }
}
