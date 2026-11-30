using InterestEngine.Data.Rates;

namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// The years every country's rate history covers, series by series: inflation from 1999 and interest rates from 2003 (or
/// later, in the country's euro years), to <see cref="LastYear"/>, with the years missing in between. Why each series
/// starts where it does is in docs/rates.md.
/// </summary>
internal static class RateCoverage
{
    /// <summary>The date every file's figures were known on: the day they were downloaded.</summary>
    public static readonly DateOnly KnownOn = new(2026, 11, 30);

    /// <summary>The last complete year, the last of every series.</summary>
    public const int LastYear = 2025;

    /// <summary>The first year of every series of every country with a history.</summary>
    public static readonly IReadOnlyDictionary<Country, IReadOnlyDictionary<RateKind, int>> FirstYears =
        new Dictionary<Country, IReadOnlyDictionary<RateKind, int>>
        {
            [Country.EuropeanUnion] = AllFrom(1999, 2003),
            [Country.Netherlands] = Without(AllFrom(1999, 2003), RateKind.ConsumerCredit),
        };

    /// <summary>The years missing inside a series, between its first and last year.</summary>
    public static readonly IReadOnlyDictionary<(Country Country, RateKind Kind), int[]> Gaps =
        new Dictionary<(Country, RateKind), int[]>();

    /// <summary>Every series, as a country and a kind.</summary>
    public static IEnumerable<(Country Country, RateKind Kind)> All =>
        FirstYears.SelectMany(country => country.Value.Keys.Select(kind => (country.Key, kind)));

    /// <summary>The years a series covers, oldest first.</summary>
    public static IReadOnlyList<int> Years(Country country, RateKind kind)
    {
        var gaps = Gaps.GetValueOrDefault((country, kind), []);
        var first = FirstYears[country][kind];
        return [.. Enumerable.Range(first, LastYear - first + 1).Where(year => !gaps.Contains(year))];
    }

    private static Dictionary<RateKind, int> AllFrom(int inflation, int interest) =>
        Enum.GetValues<RateKind>().ToDictionary(kind => kind, kind => kind == RateKind.Inflation ? inflation : interest);

    private static Dictionary<RateKind, int> Without(Dictionary<RateKind, int> kinds, RateKind kind)
    {
        kinds.Remove(kind);
        return kinds;
    }
}
