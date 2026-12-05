namespace InterestEngine.Runner;

/// <summary>
/// A part of a settings file (<see cref="SettingsFile"/>): the Settings page, or the settings of one page. Each part is
/// exported and imported on its own, so a file can hold some of them, and an import can take some of what a file holds.
/// The parts are listed in this order.
/// </summary>
public enum SettingsPart
{
    /// <summary>
    /// The Settings page: the shared settings (<see cref="GeneralSettings"/>) and the presets of one's own
    /// (<see cref="OwnTaxPresets"/>). They go together, as the tax rules can come from a preset by its name.
    /// </summary>
    SettingsPage,

    /// <summary>The compound interest page (<see cref="CompoundInterestSettings"/>).</summary>
    CompoundInterest,

    /// <summary>The mortgage page (<see cref="MortgageSettings"/>).</summary>
    Mortgage,

    /// <summary>The pension page (<see cref="PensionSettings"/>).</summary>
    Pension,

    /// <summary>The loan page (<see cref="LoanSettings"/>).</summary>
    Loan,

    /// <summary>The plan page (<see cref="PlanSettings"/>).</summary>
    Plan,
}
