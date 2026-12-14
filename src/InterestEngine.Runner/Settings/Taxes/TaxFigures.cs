using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// The figures a tax setting can be based on: every country's versions, which come from InterestEngine.Data and are never
/// stored, and blank rules. It picks them for a tax setting, brings unchanged rules in line with them, and undoes changes.
/// </summary>
/// <remarks>
/// The countries' figures always come from the program itself, so a correction or a newer year reaches every visitor; a tax
/// setting keeps its rules as values too, so a settings file runs the rules it was written with.
/// </remarks>
public static class TaxFigures
{
    /// <summary>
    /// Every choice of figures, in the order a page lists them: each country with figures, its newest first and then each
    /// year from the newest back; then blank rules.
    /// </summary>
    public static IReadOnlyList<TaxChoice> Choices => throw new NotImplementedException();

    /// <summary>The rules of a choice of figures, as values of their own.</summary>
    /// <param name="choice">The figures.</param>
    /// <returns>A copy for every call, so editing it changes nothing else.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="choice"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The choice names no figures: a country without them, a year before its first figures, or a kind that isn't defined.
    /// </exception>
    public static TaxSystemData RulesOf(TaxChoice choice) => throw new NotImplementedException();

    /// <summary>Picks figures for a tax setting: their rules replace its rules, which are then unchanged again.</summary>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no figures.</exception>
    public static void Pick(TaxSetting setting, TaxChoice choice) => throw new NotImplementedException();

    /// <summary>
    /// Brings rules that weren't changed in line with their figures, as when the program gets newer figures or a correction.
    /// Changed rules stay as they are. When the figures are gone, the rules stay too, and count as changed.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="setting"/> is <see langword="null"/>.</exception>
    public static void Refresh(TaxSetting setting) => throw new NotImplementedException();

    /// <summary>Undoes the changes: the rules of the figures replace those of the setting.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="setting"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no figures.</exception>
    public static void Revert(TaxSetting setting) => throw new NotImplementedException();

    /// <summary>
    /// Whether the rules of a tax setting are those its figures give now: <see langword="false"/> when they differ or the
    /// figures are gone.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="setting"/> is <see langword="null"/>.</exception>
    public static bool FollowsFigures(TaxSetting setting) => throw new NotImplementedException();
}
