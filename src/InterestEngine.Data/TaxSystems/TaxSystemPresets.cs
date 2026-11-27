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
public static partial class TaxSystemPresets
{
    /// <summary>The countries with figures, in the order of <see cref="Country"/>.</summary>
    public static IReadOnlyList<Country> Countries => throw new NotImplementedException();

    /// <summary>The calendar years with a version of a country's figures, oldest first; none for a country without figures.</summary>
    /// <param name="country">The country.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="country"/> is not a defined value.</exception>
    public static IReadOnlyList<int> Years(Country country) => throw new NotImplementedException();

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
    public static TaxSystem For(Country country, int year) =>
        country == Country.Netherlands && year >= 2026 ? Netherlands2026 : throw new NotImplementedException();

    /// <summary>The newest tax system of a country: the version of its latest figures.</summary>
    /// <param name="country">The country.</param>
    /// <returns>The same instance as <see cref="For"/> gives for the year of that version.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="country"/> is not a defined value.</exception>
    /// <exception cref="ArgumentException">There are no figures for <paramref name="country"/>.</exception>
    public static TaxSystem Newest(Country country) =>
        country == Country.Netherlands ? Netherlands2026 : throw new NotImplementedException();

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
    public static TaxSystemVersion Version(Country country, int year) => throw new NotImplementedException();
}
