using InterestEngine.Data;
using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>Where the tax rules start: the newest Dutch figures.</summary>
internal static class TaxDefaults
{
    /// <summary>The newest Dutch version of the presets, as rules of their own.</summary>
    public static TaxSystemData Rules() =>
        TaxSystemPresets.Version(Country.Netherlands, TaxSystemPresets.Years(Country.Netherlands)[^1]).Rules;
}
