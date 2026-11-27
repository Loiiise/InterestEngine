using InterestEngine.Data;
using InterestEngine.Data.TaxSystems;
using InterestEngine.Tax;

namespace InterestEngine.Runner;

/// <summary>
/// The tax systems a page can choose. For now only the Dutch preset, which can be read but not edited; tax rules of
/// one's own come in a later issue.
/// </summary>
public enum TaxPreset
{
    /// <summary>
    /// The Dutch taxes, with the newest figures and the changes already decided:
    /// <see cref="TaxSystemPresets.Newest"/> of <see cref="Country.Netherlands"/>.
    /// </summary>
    Netherlands,
}

/// <summary>Turns a <see cref="TaxPreset"/> into its <see cref="TaxSystem"/>.</summary>
public static class TaxPresets
{
    /// <summary>The tax system of the preset.</summary>
    /// <param name="preset">The preset.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="preset"/> isn't a defined value.</exception>
    public static TaxSystem ToTaxSystem(this TaxPreset preset) => preset switch
    {
        TaxPreset.Netherlands => TaxSystemPresets.Newest(Country.Netherlands),
        _ => throw new ArgumentOutOfRangeException(nameof(preset), preset, "The tax preset is not a defined value."),
    };
}
