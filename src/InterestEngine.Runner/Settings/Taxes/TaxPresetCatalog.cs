using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// Every set of tax rules a page can pick: the countries' versions, which come from InterestEngine.Data and are never
/// stored, blank rules, and presets of one's own, which the browser keeps (<see cref="Own"/>). Each entry says who made it
/// (<see cref="PresetOrigin"/>).
/// </summary>
/// <remarks>
/// The countries' figures always come from the site itself, so a correction or a newer year reaches every visitor; only
/// what a visitor made is stored. Names of one's own presets are compared without regard to case or the spaces around
/// them.
/// </remarks>
public sealed class TaxPresetCatalog
{
    /// <summary>The longest name a preset of one's own can have.</summary>
    public const int MaximumNameLength = 60;

    /// <summary>Creates a catalog with the presets of one's own the browser keeps.</summary>
    /// <param name="own">The presets of one's own; the catalog changes them in place.</param>
    /// <exception cref="ArgumentNullException"><paramref name="own"/> is <see langword="null"/>.</exception>
    public TaxPresetCatalog(OwnTaxPresets own)
    {
        ArgumentNullException.ThrowIfNull(own);
        Own = own;
    }

    /// <summary>The presets of one's own, for the browser to keep after every change.</summary>
    public OwnTaxPresets Own { get; }

    /// <summary>
    /// Every preset, in the order a page lists them: each country with figures, its newest first and then each year from
    /// the newest back; then blank rules; then the presets of one's own, in the order they were saved.
    /// </summary>
    public IReadOnlyList<TaxPresetEntry> Entries => throw new NotImplementedException();

    /// <summary>The rules of a preset, as values of their own.</summary>
    /// <param name="choice">The preset.</param>
    /// <returns>A copy for every call, so editing it changes nothing else.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="choice"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The choice names no preset: a country without figures, a year before its first figures, or a name of one's own
    /// that isn't there.
    /// </exception>
    public TaxSystemData RulesOf(TaxChoice choice) => throw new NotImplementedException();

    /// <summary>Picks a preset: its rules replace those of the settings, which are then unchanged again.</summary>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no preset.</exception>
    public void Pick(GeneralSettings settings, TaxChoice choice) => throw new NotImplementedException();

    /// <summary>
    /// Brings rules that weren't changed in line with their preset, as when the site gets newer figures or a correction.
    /// Changed rules stay as they are. When the preset is gone, such as one's own deleted in another window, the rules
    /// stay too, and count as changed.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    public void Refresh(GeneralSettings settings) => throw new NotImplementedException();

    /// <summary>Undoes the changes: the rules of the preset replace those of the settings.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no preset.</exception>
    public void Revert(GeneralSettings settings) => throw new NotImplementedException();

    /// <summary>
    /// Checks a name for a preset of one's own: it's needed, at most <see cref="MaximumNameLength"/> characters, and no
    /// other preset of one's own may have it.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="except">The name of a preset being renamed, which the new name may equal.</param>
    /// <returns>The problems, with the path <c>Name</c>; none for a good name.</returns>
    public IReadOnlyList<SettingsIssue> CheckName(string? name, string? except = null) => throw new NotImplementedException();

    /// <summary>
    /// Saves the rules of the settings as a preset of one's own, made from the preset they came from, and picks it.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="name">The name, without the spaces around it.</param>
    /// <param name="today">The date it is saved on.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The name breaks a rule of <see cref="CheckName"/>.</exception>
    public void SaveAs(GeneralSettings settings, string name, DateOnly today) => throw new NotImplementedException();

    /// <summary>Saves the rules of the settings over the preset of one's own they came from.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">
    /// The rules don't come from a preset of one's own, which is there: a country's figures are never overwritten.
    /// </exception>
    public void Save(GeneralSettings settings, DateOnly today) => throw new NotImplementedException();

    /// <summary>Renames a preset of one's own, also where the settings have picked it.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// No preset of one's own has <paramref name="name"/>, or <paramref name="newName"/> breaks a rule of
    /// <see cref="CheckName"/>.
    /// </exception>
    public void Rename(string name, string newName, GeneralSettings settings) => throw new NotImplementedException();

    /// <summary>
    /// Deletes a preset of one's own. Settings that had picked it keep its rules, as changed rules of the preset it was made
    /// from, or of blank rules, so nothing is lost before a page asks.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">No preset of one's own has <paramref name="name"/>.</exception>
    public void Delete(string name, GeneralSettings settings) => throw new NotImplementedException();
}

/// <summary>One set of tax rules the catalog lists: where its rules come from, and who made it.</summary>
/// <param name="Choice">The preset.</param>
/// <param name="Origin">Whether the site made it or a visitor did.</param>
public sealed record TaxPresetEntry(TaxChoice Choice, PresetOrigin Origin);

/// <summary>Who made a preset.</summary>
public enum PresetOrigin
{
    /// <summary>The site: a country's figures, or blank rules. Never stored, never overwritten.</summary>
    System,

    /// <summary>A visitor, who saved it under a name of their own. Kept in the browser.</summary>
    User,
}

/// <summary>A preset of one's own: tax rules saved under a name.</summary>
public sealed class OwnTaxPreset
{
    /// <summary>The name, unique among the presets of one's own.</summary>
    public string Name { get; set; } = "";

    /// <summary>The preset it was made from, for the page to show; <see langword="null"/> when it began blank.</summary>
    public TaxChoice? BasedOn { get; set; }

    /// <summary>The date it was last saved on.</summary>
    public DateOnly Saved { get; set; }

    /// <summary>The rules.</summary>
    public TaxSystemData Rules { get; set; } = new();
}

/// <summary>The presets of one's own, as the browser keeps them.</summary>
public sealed class OwnTaxPresets : ISettings
{
    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <summary>The presets, in the order they were saved.</summary>
    public List<OwnTaxPreset> Presets { get; set; } = [];
}
