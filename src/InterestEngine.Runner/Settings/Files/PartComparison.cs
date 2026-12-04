namespace InterestEngine.Runner;

/// <summary>
/// What importing one part of a file would do here (<see cref="SettingsFile.CompareWith"/>), for a page to show before
/// anything is imported. Settings are compared as the file writes them, so what a page takes from the Settings page doesn't
/// count.
/// </summary>
/// <param name="Part">The part.</param>
/// <param name="HoldsExample">
/// Whether the file holds the page's example, or for the Settings page the defaults without presets of one's own.
/// </param>
/// <param name="SameAsHere">Whether importing the part would change nothing here.</param>
/// <param name="ReplacesOwn">
/// Whether it would replace settings of one's own here: settings that are neither the example (or the defaults) nor the same
/// as the file's. For the Settings page this is about the shared settings; presets of one's own join those here instead,
/// and <paramref name="ReplacedPresets"/> names the ones a preset of the file replaces.
/// </param>
/// <param name="AddedPresets">
/// For the Settings page, the names of the file's presets of one's own that aren't here, in the file's order; empty for a
/// page.
/// </param>
/// <param name="ReplacedPresets">
/// For the Settings page, the names of the presets of one's own here that a different preset of the file with the same name
/// replaces, as they're named here, in the file's order; empty for a page.
/// </param>
public sealed record PartComparison(
    SettingsPart Part,
    bool HoldsExample,
    bool SameAsHere,
    bool ReplacesOwn,
    IReadOnlyList<string> AddedPresets,
    IReadOnlyList<string> ReplacedPresets);
