namespace InterestEngine.Runner;

/// <summary>
/// One item of a settings file (<see cref="SettingsFile.Items"/>): the shared settings, or an item of a list (an inflation
/// setting, a tax setting, or an engine), by its name. What an export or an import picks.
/// </summary>
/// <param name="Part">The part it belongs to.</param>
/// <param name="Name">Its name, as the file has it; <see langword="null"/> for <see cref="SettingsPart.General"/>.</param>
public readonly record struct SettingsItem(SettingsPart Part, string? Name)
{
    /// <summary>The shared settings.</summary>
    public static SettingsItem General { get; } = new(SettingsPart.General, null);

    /// <summary>An inflation setting.</summary>
    /// <param name="name">Its name.</param>
    public static SettingsItem Inflation(string name) => new(SettingsPart.InflationSettings, name);

    /// <summary>A tax setting.</summary>
    /// <param name="name">Its name.</param>
    public static SettingsItem Tax(string name) => new(SettingsPart.TaxSettings, name);

    /// <summary>An engine.</summary>
    /// <param name="kind">Its kind.</param>
    /// <param name="name">Its name.</param>
    public static SettingsItem Engine(EngineKind kind, string name) => new(SettingsParts.Of(kind), name);

    /// <summary>An engine, by its settings.</summary>
    /// <param name="engine">Its settings.</param>
    /// <exception cref="ArgumentNullException"><paramref name="engine"/> is <see langword="null"/>.</exception>
    public static SettingsItem Engine(IEngineSettings engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        return Engine(engine.Engine, engine.Name);
    }
}
