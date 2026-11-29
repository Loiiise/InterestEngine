using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// The settings of a page that can pay taxes: the compound interest pot, the mortgage, the pension and the plan. Their
/// tax rules are a copy of those on the Settings page (<see cref="GeneralSettings.ApplyTo"/>), so a report's snapshot
/// holds the rules it was calculated with.
/// </summary>
public interface ITaxedSettings : IEngineSettings
{
    /// <summary>
    /// The tax rules, as plain values: the newest Dutch version of the presets unless set. They're used when the page is
    /// taxed, and checked only then.
    /// </summary>
    TaxSystemData TaxRules { get; set; }
}
