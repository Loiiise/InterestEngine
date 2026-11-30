using InterestEngine.Data.Rates;

namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// The years every country's rate history covers, series by series: inflation from 1999 and interest rates from 2003 (or
/// later, in the country's euro years), to <see cref="LastYear"/> unless the ECB stopped publishing a series earlier,
/// with the years missing in between. Why each series starts and ends where it does is in docs/rates.md.
/// </summary>
internal static class RateCoverage
{
    /// <summary>The date every file's figures were known on: the day they were downloaded.</summary>
    public static readonly DateOnly KnownOn = new(2026, 11, 30);

    /// <summary>The last complete year, the last of every series that the ECB still publishes.</summary>
    public const int LastYear = 2025;

    /// <summary>The first year of every series of every country with a history.</summary>
    public static readonly IReadOnlyDictionary<Country, IReadOnlyDictionary<RateKind, int>> FirstYears =
        new Dictionary<Country, IReadOnlyDictionary<RateKind, int>>
        {
            [Country.Austria] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2015,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2003,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Belgium] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2007,
                [RateKind.MortgageVariable] = 2007,
                [RateKind.MortgageFixed1To5Years] = 2007,
                [RateKind.MortgageFixed5To10Years] = 2007,
                [RateKind.MortgageFixedOver10Years] = 2007,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Bulgaria] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
            },
            [Country.Croatia] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
            },
            [Country.Cyprus] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2008,
                [RateKind.MortgageVariable] = 2008,
                [RateKind.ConsumerCredit] = 2009,
            },
            [Country.Estonia] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2011,
                [RateKind.MortgageVariable] = 2011,
                [RateKind.MortgageFixed1To5Years] = 2012,
                [RateKind.MortgageFixed5To10Years] = 2013,
                [RateKind.MortgageFixedOver10Years] = 2014,
                [RateKind.ConsumerCredit] = 2011,
            },
            [Country.EuropeanUnion] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2003,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Finland] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2003,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.France] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2003,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Germany] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2003,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Greece] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2003,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Ireland] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2018,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2018,
                [RateKind.MortgageFixed5To10Years] = 2018,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Italy] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2003,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Latvia] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2014,
                [RateKind.MortgageVariable] = 2014,
                [RateKind.MortgageFixed1To5Years] = 2014,
                [RateKind.MortgageFixed5To10Years] = 2016,
                [RateKind.ConsumerCredit] = 2014,
            },
            [Country.Lithuania] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2015,
                [RateKind.MortgageVariable] = 2015,
                [RateKind.MortgageFixed1To5Years] = 2015,
                [RateKind.MortgageFixed5To10Years] = 2015,
                [RateKind.MortgageFixedOver10Years] = 2015,
                [RateKind.ConsumerCredit] = 2015,
            },
            [Country.Luxembourg] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2012,
                [RateKind.MortgageFixed5To10Years] = 2012,
                [RateKind.MortgageFixedOver10Years] = 2009,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Malta] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2008,
                [RateKind.MortgageVariable] = 2008,
                [RateKind.MortgageFixed1To5Years] = 2014,
                [RateKind.ConsumerCredit] = 2018,
            },
            [Country.Netherlands] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2003,
            },
            [Country.Portugal] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2004,
                [RateKind.ConsumerCredit] = 2003,
            },
            [Country.Slovakia] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2009,
                [RateKind.MortgageVariable] = 2009,
                [RateKind.MortgageFixed1To5Years] = 2009,
                [RateKind.MortgageFixed5To10Years] = 2009,
                [RateKind.MortgageFixedOver10Years] = 2009,
                [RateKind.ConsumerCredit] = 2009,
            },
            [Country.Slovenia] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2007,
                [RateKind.MortgageVariable] = 2007,
                [RateKind.MortgageFixed1To5Years] = 2007,
                [RateKind.MortgageFixed5To10Years] = 2007,
                [RateKind.MortgageFixedOver10Years] = 2007,
                [RateKind.ConsumerCredit] = 2007,
            },
            [Country.Spain] = new Dictionary<RateKind, int>
            {
                [RateKind.Inflation] = 1999,
                [RateKind.Savings] = 2003,
                [RateKind.MortgageVariable] = 2003,
                [RateKind.MortgageFixed1To5Years] = 2003,
                [RateKind.MortgageFixed5To10Years] = 2003,
                [RateKind.MortgageFixedOver10Years] = 2003,
                [RateKind.ConsumerCredit] = 2003,
            },
        };

    /// <summary>The years missing inside a series, between its first and last year.</summary>
    public static readonly IReadOnlyDictionary<(Country Country, RateKind Kind), int[]> Gaps =
        new Dictionary<(Country, RateKind), int[]>
        {
            [(Country.Estonia, RateKind.MortgageFixedOver10Years)] = [2016, 2017, 2018, 2019, 2020, 2024],
            [(Country.Finland, RateKind.ConsumerCredit)] = [2018],
            [(Country.Greece, RateKind.MortgageFixed1To5Years)] = [2012, 2013, 2014, 2015, 2016, 2017, 2018, 2019, 2020, 2021, 2022],
            [(Country.Greece, RateKind.MortgageFixed5To10Years)] = [2011, 2012, 2013, 2014, 2015, 2016, 2017, 2018, 2019, 2020, 2021],
            [(Country.Greece, RateKind.MortgageFixedOver10Years)] = [2010, 2011, 2012, 2013, 2014, 2015, 2016, 2017, 2018, 2019, 2020, 2021],
            [(Country.Greece, RateKind.ConsumerCredit)] = [2015],
            [(Country.Latvia, RateKind.MortgageFixed5To10Years)] = [2018],
            [(Country.Luxembourg, RateKind.MortgageVariable)] = [2013],
            [(Country.Luxembourg, RateKind.MortgageFixed1To5Years)] = [2013],
            [(Country.Luxembourg, RateKind.MortgageFixed5To10Years)] = [2013],
            [(Country.Luxembourg, RateKind.MortgageFixedOver10Years)] = [2013],
            [(Country.Luxembourg, RateKind.ConsumerCredit)] = [2005, 2013],
            [(Country.Malta, RateKind.MortgageFixed1To5Years)] = [2017],
            [(Country.Portugal, RateKind.MortgageFixed1To5Years)] = [2006, 2007, 2008, 2009, 2010, 2011],
            [(Country.Portugal, RateKind.MortgageFixed5To10Years)] = [2006, 2007, 2008, 2009, 2010, 2011],
            [(Country.Portugal, RateKind.MortgageFixedOver10Years)] = [2006, 2007, 2008, 2009, 2010, 2011, 2013],
        };

    /// <summary>The last year of the series that end before <see cref="LastYear"/>.</summary>
    public static readonly IReadOnlyDictionary<(Country Country, RateKind Kind), int> LastYears =
        new Dictionary<(Country, RateKind), int>
        {
            [(Country.Luxembourg, RateKind.MortgageFixed1To5Years)] = 2022,
            [(Country.Luxembourg, RateKind.MortgageFixed5To10Years)] = 2023,
            [(Country.Malta, RateKind.Savings)] = 2023,
        };

    /// <summary>Every series, as a country and a kind.</summary>
    public static IEnumerable<(Country Country, RateKind Kind)> All =>
        FirstYears.SelectMany(country => country.Value.Keys.Select(kind => (country.Key, kind)));

    /// <summary>The last year of a series.</summary>
    public static int LastYearOf(Country country, RateKind kind) => LastYears.GetValueOrDefault((country, kind), LastYear);

    /// <summary>The years a series covers, oldest first.</summary>
    public static IReadOnlyList<int> Years(Country country, RateKind kind)
    {
        var gaps = Gaps.GetValueOrDefault((country, kind), []);
        var first = FirstYears[country][kind];
        return [.. Enumerable.Range(first, LastYearOf(country, kind) - first + 1).Where(year => !gaps.Contains(year))];
    }

    private static Dictionary<RateKind, int> AllFrom(int inflation, int interest) =>
        Enum.GetValues<RateKind>().ToDictionary(kind => kind, kind => kind == RateKind.Inflation ? inflation : interest);

    private static Dictionary<RateKind, int> Without(Dictionary<RateKind, int> kinds, RateKind kind)
    {
        kinds.Remove(kind);
        return kinds;
    }
}
