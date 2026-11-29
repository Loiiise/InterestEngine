namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// The years each country's file covers: a version for every year from the first year its complete figures can be
/// established to <see cref="LastYear"/>. Why each starts where it does is in docs/data.md.
/// </summary>
internal static class Coverage
{
    /// <summary>The last year with figures, the newest version of every country.</summary>
    public const int LastYear = 2026;

    /// <summary>The first year of every country with figures.</summary>
    public static readonly IReadOnlyDictionary<Country, int> FirstYears = new Dictionary<Country, int>
    {
        [Country.Austria] = 2005,
        [Country.Belgium] = 1999,
        [Country.Bulgaria] = 2026,
        [Country.Croatia] = 2023,
        [Country.Cyprus] = 2008,
        [Country.Estonia] = 2011,
        [Country.EuropeanUnion] = 1999,
        [Country.Finland] = 2000,
        [Country.France] = 1999,
        [Country.Germany] = 2000,
        [Country.Greece] = 2001,
        [Country.Ireland] = 2000,
        [Country.Italy] = 1999,
        [Country.Latvia] = 2014,
        [Country.Lithuania] = 2015,
        [Country.Luxembourg] = 1999,
        [Country.Malta] = 2008,
        [Country.Netherlands] = 2001,
        [Country.Portugal] = 2000,
        [Country.Slovakia] = 2009,
        [Country.Slovenia] = 2007,
        [Country.Spain] = 1999,
    };

    /// <summary>Every year a country covers, oldest first.</summary>
    public static IReadOnlyList<int> Years(Country country) =>
        [.. Enumerable.Range(FirstYears[country], LastYear - FirstYears[country] + 1)];
}
