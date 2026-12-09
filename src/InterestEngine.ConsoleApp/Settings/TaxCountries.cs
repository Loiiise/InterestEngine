using System.Globalization;
using InterestEngine.Data;
using InterestEngine.Data.TaxSystems;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>A country's tax rules as <c>--tax</c> picked them: the country and the year of its figures.</summary>
internal sealed record TaxPick(Country Country, int Year, bool Newest = false)
{
    /// <summary>How the summary names it: Netherlands 2026.</summary>
    public string Name => $"{TaxCountries.NameOf(Country)} {Year.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>The rules of this pick, a copy of the website's preset.</summary>
    public TaxSystemData Rules() => new TaxPresetCatalog(new OwnTaxPresets()).RulesOf(TaxChoice.Of(Country, Year));

    /// <summary>
    /// The choice a settings file keeps: the newest rules when no year was given, so they follow the next year's, or the
    /// rules of the year.
    /// </summary>
    public TaxChoice Choice => Newest ? TaxChoice.Newest(Country) : TaxChoice.Of(Country, Year);
}

/// <summary>
/// The countries <c>--tax</c> names: by their two-letter code (the EU's own, with <c>gr</c> for Greece too), or by their
/// name in English with dashes, in any case.
/// </summary>
internal static class TaxCountries
{
    private static readonly (string Code, Country Country)[] Codes =
    [
        ("at", Country.Austria), ("be", Country.Belgium), ("bg", Country.Bulgaria), ("hr", Country.Croatia),
        ("cy", Country.Cyprus), ("ee", Country.Estonia), ("fi", Country.Finland), ("fr", Country.France),
        ("de", Country.Germany), ("gr", Country.Greece), ("el", Country.Greece), ("ie", Country.Ireland),
        ("it", Country.Italy), ("lv", Country.Latvia), ("lt", Country.Lithuania), ("lu", Country.Luxembourg),
        ("mt", Country.Malta), ("nl", Country.Netherlands), ("pt", Country.Portugal), ("sk", Country.Slovakia),
        ("si", Country.Slovenia), ("es", Country.Spain), ("eu", Country.EuropeanUnion),
    ];

    /// <summary>The country's name in words: Netherlands, European Union.</summary>
    public static string NameOf(Country country) => country == Country.EuropeanUnion ? "European Union" : country.ToString();

    /// <summary>The country's code: nl, eu.</summary>
    public static string CodeOf(Country country) => Codes.First(code => code.Country == country).Code;

    /// <summary>
    /// Reads <c>--tax</c>'s value: a country with its newest figures, or with those of a year (a year after the newest
    /// takes the newest, as the rules in force then are the newest known); <see langword="null"/> for <c>none</c>.
    /// </summary>
    /// <exception cref="UsageException">The country is unknown, or the year comes before its first figures.</exception>
    public static TaxPick? Read(string text)
    {
        if (string.Equals(text, "none", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var colon = text.IndexOf(':', StringComparison.Ordinal);
        var name = colon < 0 ? text : text[..colon];
        var country = Find(name) ?? throw new UsageException(
            $"'{name}' for --tax isn't a country with tax rules. Name one by its code: " +
            $"{string.Join(", ", Codes.Select(code => code.Code))}; or by its name, such as netherlands, germany or " +
            "european-union; or write none.");
        var years = TaxSystemPresets.Years(country);
        if (colon < 0)
        {
            return new TaxPick(country, years[^1], Newest: true);
        }

        var year = ValueReader.Year("--tax", text[(colon + 1)..]);
        if (year < years[0])
        {
            throw new UsageException(
                $"--tax {text}: the figures for {NameOf(country)} start in {years[0].ToString(CultureInfo.InvariantCulture)}. " +
                $"Pick that year or a later one, like --tax {name}:{years[0].ToString(CultureInfo.InvariantCulture)}.");
        }

        return new TaxPick(country, years.Last(known => known <= year));
    }

    /// <summary>The pick of the website's shared settings, as <c>--example</c> starts from.</summary>
    public static TaxPick? Of(TaxChoice choice) =>
        choice is { Kind: TaxChoiceKind.Country } && TaxSystemPresets.Years(choice.Country) is { Count: > 0 } years
            ? new TaxPick(choice.Country, choice.Year is { } year ? years.LastOrDefault(known => known <= year, years[0]) : years[^1], choice.Year is null)
            : null;

    private static Country? Find(string name)
    {
        foreach (var (code, country) in Codes)
        {
            if (string.Equals(code, name, StringComparison.OrdinalIgnoreCase))
            {
                return country;
            }
        }

        foreach (var country in TaxSystemPresets.Countries)
        {
            if (string.Equals(Names.Kebab(country.ToString()), name, StringComparison.OrdinalIgnoreCase))
            {
                return country;
            }
        }

        return null;
    }
}
