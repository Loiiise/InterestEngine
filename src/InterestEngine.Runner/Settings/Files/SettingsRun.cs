namespace InterestEngine.Runner;

/// <summary>
/// One combination of an engine, a tax setting and an inflation setting of a settings file (<see cref="SettingsFile.Runs"/>),
/// ready to check and calculate.
/// </summary>
/// <param name="Engine">The engine's name.</param>
/// <param name="Path">The engine's place in the file, such as <c>engines.mortgage[1]</c>, for issues to name.</param>
/// <param name="Settings">
/// A copy of the engine's settings with the shared settings, the inflation setting and the tax setting copied in
/// (<see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/>).
/// </param>
/// <param name="TaxSetting">
/// The name of the tax setting of the run; <see langword="null"/> for the loan, and for an engine that names none the file
/// has when the run takes each engine's own.
/// </param>
/// <param name="InflationSetting">
/// The name of the inflation setting of the run; <see langword="null"/> for an engine that names none the file has when the
/// run takes each engine's own.
/// </param>
public sealed record SettingsRun(string Engine, string Path, IEngineSettings Settings, string? TaxSetting, string? InflationSetting);
