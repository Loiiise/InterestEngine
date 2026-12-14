using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// The settings of a page that can pay taxes: the compound interest pot, the mortgage, the pension and the plan. Their
/// tax rules are a copy of those on the Settings page (<see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/>), so a report's snapshot
/// holds the rules it was calculated with.
/// </summary>
public interface ITaxedSettings : IEngineSettings
{
    /// <summary>
    /// The tax rules, as plain values: the newest Dutch version of the presets unless set. They're used when the page is
    /// taxed, and checked only then.
    /// </summary>
    TaxSystemData TaxRules { get; set; }

    /// <summary>
    /// The name of the tax setting it uses (<see cref="SettingsFile.TaxSettings"/>), also while it isn't taxed, so switching
    /// taxes on uses it; <see langword="null"/> when it names none. The rules come in with
    /// <see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/>.
    /// </summary>
    string? TaxSetting { get; set; }
}
