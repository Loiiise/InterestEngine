namespace InterestEngine.Runner;

/// <summary>
/// What importing one item of a file would do here (<see cref="SettingsFile.CompareWith"/>), for a page to show before
/// anything is imported. Items are compared as the file writes them, so what an engine takes from its settings doesn't
/// count, and items of a list meet those here by name.
/// </summary>
/// <param name="Item">The item.</param>
/// <param name="HoldsExample">
/// Whether the file holds the example: the defaults for the shared settings, and for an item of a list the defaults of its
/// kind, whatever its name and the settings it names.
/// </param>
/// <param name="SameAsHere">Whether importing the item would change nothing here.</param>
/// <param name="ReplacesOwn">
/// Whether it would replace an item of one's own here: one with the same name that is neither the example nor the same as
/// the file's.
/// </param>
/// <param name="IsNew">Whether there's no such item here, so importing it adds it.</param>
public sealed record ItemComparison(SettingsItem Item, bool HoldsExample, bool SameAsHere, bool ReplacesOwn, bool IsNew);
