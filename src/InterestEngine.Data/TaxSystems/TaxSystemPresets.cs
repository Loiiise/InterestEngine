using InterestEngine.Tax;

namespace InterestEngine.Data.TaxSystems;

/// <summary>
/// The ready-made tax systems: one file per country, with a version for every year whose figures were published.
/// </summary>
/// <remarks>
/// <para>
/// A version is a snapshot: the figures of its year, with the changes already decided for later years, as known on
/// <see cref="TaxSystemVersion.KnownOn"/>. Its amounts are read in money of the first year of a calculation and follow
/// <see cref="TaxSystem.AmountsIndexation"/> from there, as in every <see cref="TaxSystem"/>. That is why the versions are
/// kept apart instead of joined into one long timeline: the figures of 2025 in money of 2025 followed by those of 2026 in
/// money of 2026, indexed again on top, would count the rise in prices twice. A year in which nothing changed needs no
/// version of its own.
/// </para>
/// <para>
/// Amounts from before a country used the euro are converted at its fixed conversion rate, which is exact.
/// </para>
/// <para>
/// The files are part of the assembly, so nothing is fetched. A country's file is read the first time it is asked for, and
/// every version is built into a <see cref="TaxSystem"/> once: <see cref="For"/> returns the same instance every time.
/// </para>
/// </remarks>
public static class TaxSystemPresets
{
    private const string ResourcePrefix = "InterestEngine.Data.TaxSystems.Countries.";

    /// <summary>The countries whose file is part of the assembly, in the order of <see cref="Country"/>.</summary>
    private static readonly Lazy<Country[]> WithFigures = new(() =>
    {
        var names = typeof(TaxSystemPresets).Assembly.GetManifestResourceNames().ToHashSet(StringComparer.Ordinal);
        return [.. Enum.GetValues<Country>().Where(country => names.Contains(ResourceName(country)))];
    });

    /// <summary>Every country's versions, read from its file the first time they are asked for.</summary>
    private static readonly Dictionary<Country, Lazy<Preset[]>> Files =
        Enum.GetValues<Country>().ToDictionary(country => country, country => new Lazy<Preset[]>(() => Read(country)));

    /// <summary>The countries with figures, in the order of <see cref="Country"/>.</summary>
    public static IReadOnlyList<Country> Countries => WithFigures.Value;

    /// <summary>The calendar years with a version of a country's figures, oldest first; none for a country without figures.</summary>
    /// <param name="country">The country.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="country"/> is not a defined value.</exception>
    public static IReadOnlyList<int> Years(Country country)
    {
        Defined(country);
        return WithFigures.Value.Contains(country) ? [.. Files[country].Value.Select(preset => preset.Year)] : [];
    }

    /// <summary>
    /// The tax system of a country that is in force in a calendar year: the newest version from that year or before it. A
    /// year after the newest version gets the newest, whose rules already hold the changes decided for later years.
    /// </summary>
    /// <param name="country">The country.</param>
    /// <param name="year">The calendar year.</param>
    /// <returns>The same instance for every call that finds the same version.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="country"/> is not a defined value, or <paramref name="year"/> comes before the oldest version: using
    /// later figures for it would mislead.
    /// </exception>
    /// <exception cref="ArgumentException">There are no figures for <paramref name="country"/>.</exception>
    public static TaxSystem For(Country country, int year) => Find(country, year).System;

    /// <summary>The newest tax system of a country: the version of its latest figures.</summary>
    /// <param name="country">The country.</param>
    /// <returns>The same instance as <see cref="For"/> gives for the year of that version.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="country"/> is not a defined value.</exception>
    /// <exception cref="ArgumentException">There are no figures for <paramref name="country"/>.</exception>
    public static TaxSystem Newest(Country country) => Figures(country)[^1].System;

    /// <summary>
    /// The version <see cref="For"/> finds for a calendar year, described: the year of its figures, when they were known,
    /// its sources and notes, and its rules as plain values.
    /// </summary>
    /// <param name="country">The country.</param>
    /// <param name="year">The calendar year.</param>
    /// <returns>
    /// A description with rules of its own: every call gets a fresh copy, so they can be edited without changing the preset.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="country"/> is not a defined value, or <paramref name="year"/> comes before the oldest version.
    /// </exception>
    /// <exception cref="ArgumentException">There are no figures for <paramref name="country"/>.</exception>
    public static TaxSystemVersion Version(Country country, int year) => Find(country, year).Describe(country);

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

    /// <summary>A country's versions, oldest first.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="country"/> is not a defined value.</exception>
    /// <exception cref="ArgumentException">There are no figures for <paramref name="country"/>.</exception>
    private static Preset[] Figures(Country country)
    {
        Defined(country);
        if (!WithFigures.Value.Contains(country))
        {
            throw new ArgumentException($"There are no figures for {country}.", nameof(country));
        }

        return Files[country].Value;
    }

    /// <summary>The version in force in a calendar year: the newest from that year or before it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="country"/> is not a defined value, or <paramref name="year"/> comes before the oldest version.
    /// </exception>
    /// <exception cref="ArgumentException">There are no figures for <paramref name="country"/>.</exception>
    private static Preset Find(Country country, int year)
    {
        var presets = Figures(country);
        return Array.FindLast(presets, preset => preset.Year <= year)
            ?? throw new ArgumentOutOfRangeException(
                nameof(year),
                year,
                $"There are no figures for {country} from before {presets[0].Year}.");
    }

    /// <summary>Reads a country's file and checks that it is the right one, with its versions oldest first.</summary>
    /// <exception cref="InvalidOperationException">The file is missing, belongs to another country, or isn't in order.</exception>
    private static Preset[] Read(Country country)
    {
        using var stream = typeof(TaxSystemPresets).Assembly.GetManifestResourceStream(ResourceName(country))
            ?? throw new InvalidOperationException($"There is no file for {country}.");
        var file = TaxSystemFile.Read(stream);
        if (file.Country != country)
        {
            throw new InvalidOperationException($"The file of {country} holds the figures of {file.Country}.");
        }

        if (file.Versions is not { Count: > 0 } versions || versions.Contains(null!))
        {
            throw new InvalidOperationException($"The file of {country} has a version missing.");
        }

        for (var index = 1; index < versions.Count; index++)
        {
            if (versions[index].Year <= versions[index - 1].Year)
            {
                throw new InvalidOperationException($"The versions in the file of {country} aren't oldest first.");
            }
        }

        return [.. versions.Select(version => new Preset(version))];
    }

    /// <summary>
    /// One version as the presets keep it: the rules as read, which are never handed out, and the system built from them
    /// once, the first time it is asked for.
    /// </summary>
    private sealed class Preset(TaxSystemFileVersion version)
    {
        private readonly Lazy<TaxSystem> _system = new(() =>
            (version.Rules ?? throw new InvalidOperationException($"The version of {version.Year} has no rules.")).ToTaxSystem());

        /// <summary>The calendar year of the figures.</summary>
        public int Year => version.Year;

        /// <summary>The system, the same instance every time.</summary>
        public TaxSystem System => _system.Value;

        /// <summary>The version described, with a copy of the rules of its own.</summary>
        public TaxSystemVersion Describe(Country country) => new()
        {
            Country = country,
            Year = version.Year,
            KnownOn = version.KnownOn,
            Sources = [.. version.Sources ?? []],
            Notes = [.. version.Notes ?? []],
            LeftOut = [.. version.LeftOut ?? []],
            Rules = version.Rules.Copy(),
        };
    }
}
