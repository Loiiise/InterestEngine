using InterestEngine.Runner;

namespace InterestEngine.Web.Components;

/// <summary>How a piece of an item's status reads: plainly, as a warning that it replaces something, or as why it can't.</summary>
public enum Tone
{
    Plain,
    Replaces,
    Cant,
}

/// <summary>
/// An item in the lists of the Export page (<see cref="ItemTree"/>): its name, what it holds or would do, whether it's
/// ticked, and whether it's locked, as a setting that goes with a ticked engine, or off, as one that can't be imported.
/// </summary>
/// <param name="Item">The item.</param>
/// <param name="Name">Its name as shown.</param>
/// <param name="Status">What it holds or would do, in pieces joined by "·".</param>
/// <param name="Ticked">Whether it's ticked.</param>
/// <param name="Lock">Why it's ticked whatever its own box says, such as "goes with Mortgage 2"; <see langword="null"/> when it isn't.</param>
/// <param name="Off">Whether it can't be ticked at all.</param>
public sealed record ItemRow(SettingsItem? Item, string Name, IReadOnlyList<(string Text, Tone Tone)> Status, bool Ticked, string? Lock = null, bool Off = false)
{
    /// <summary>Whether it goes in the file or the import, ticked or locked.</summary>
    public bool In => !Off && (Ticked || Lock is not null);
}

/// <summary>A part of a settings file in the lists of the Export page, with its items.</summary>
/// <param name="Part">The part.</param>
/// <param name="Name">Its name as shown, such as Prices or Mortgage.</param>
/// <param name="Items">Its items, in the order of the file.</param>
/// <param name="Single">Whether it is one item without a list, as the shared settings are: no arrow, no count.</param>
public sealed record PartRow(SettingsPart Part, string Name, IReadOnlyList<ItemRow> Items, bool Single = false);
