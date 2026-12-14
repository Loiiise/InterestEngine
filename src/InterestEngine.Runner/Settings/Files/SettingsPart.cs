namespace InterestEngine.Runner;

/// <summary>
/// A part of a settings file (<see cref="SettingsFile"/>): the shared settings, a list of settings, or the engines of one
/// kind. Every item of a part is exported and imported on its own (<see cref="SettingsItem"/>), so a file can hold some of
/// them, and an import can take some of what a file holds. The parts are listed in this order.
/// </summary>
public enum SettingsPart
{
    /// <summary>The settings every engine shares (<see cref="GeneralSettings"/>).</summary>
    General,

    /// <summary>The inflation settings (<see cref="InflationSetting"/>).</summary>
    InflationSettings,

    /// <summary>The tax settings (<see cref="TaxSetting"/>).</summary>
    TaxSettings,

    /// <summary>The compound interest pots (<see cref="CompoundInterestSettings"/>).</summary>
    CompoundInterest,

    /// <summary>The mortgages (<see cref="MortgageSettings"/>).</summary>
    Mortgage,

    /// <summary>The pensions (<see cref="PensionSettings"/>).</summary>
    Pension,

    /// <summary>The loans (<see cref="LoanSettings"/>).</summary>
    Loan,

    /// <summary>The plans (<see cref="PlanSettings"/>).</summary>
    Plan,
}

/// <summary>How the parts of a settings file meet the kinds of engine.</summary>
public static class SettingsParts
{
    /// <summary>The part of the engines of a kind.</summary>
    /// <param name="kind">The kind of engine.</param>
    /// <exception cref="ArgumentOutOfRangeException">The kind isn't a defined value.</exception>
    public static SettingsPart Of(EngineKind kind) => kind switch
    {
        EngineKind.CompoundInterest => SettingsPart.CompoundInterest,
        EngineKind.Mortgage => SettingsPart.Mortgage,
        EngineKind.Pension => SettingsPart.Pension,
        EngineKind.Loan => SettingsPart.Loan,
        EngineKind.Plan => SettingsPart.Plan,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind of engine is not a defined value."),
    };

    /// <summary>The kind of engine a part holds; <see langword="null"/> for a part that holds no engines.</summary>
    /// <param name="part">The part.</param>
    public static EngineKind? EngineOf(SettingsPart part) => part switch
    {
        SettingsPart.CompoundInterest => EngineKind.CompoundInterest,
        SettingsPart.Mortgage => EngineKind.Mortgage,
        SettingsPart.Pension => EngineKind.Pension,
        SettingsPart.Loan => EngineKind.Loan,
        SettingsPart.Plan => EngineKind.Plan,
        _ => null,
    };
}
