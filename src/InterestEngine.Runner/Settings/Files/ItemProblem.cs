namespace InterestEngine.Runner;

/// <summary>
/// An item of a settings file that can't be imported (<see cref="SettingsImport.Problems"/>), or a whole list when the list
/// itself can't be read.
/// </summary>
/// <param name="Part">The part it belongs to.</param>
/// <param name="Name">Its name, when it could be read; <see langword="null"/> otherwise, and for a whole list.</param>
/// <param name="Index">Its place in its list, from 0; <see langword="null"/> for the shared settings and for a whole list.</param>
/// <param name="Problem">Why it can't be imported.</param>
public sealed record ItemProblem(SettingsPart Part, string? Name, int? Index, ImportProblem Problem);
