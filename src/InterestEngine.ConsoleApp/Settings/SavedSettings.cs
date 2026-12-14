using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// The settings a run ran, as a website settings file (<c>--save-settings</c>): the shared settings and the engine's page,
/// the way the website's Export page writes them. Its Export page imports the file, and <c>--settings</c> reads it to the
/// same settings.
/// </summary>
internal static class SavedSettings
{
    /// <summary>The file's JSON.</summary>
    /// <param name="runs">The runs of the command.</param>
    /// <param name="started">When the command started: the file's export date.</param>
    public static string Json(IReadOnlyList<RunPlan> runs, DateTimeOffset started) => File(runs, started).ToJson();

    /// <summary>
    /// The file: the shared settings of what ran (the start year and the random futures) with the inflation history of where
    /// the runs started, every engine that ran, and the inflation and tax settings they ran with, each holding the values
    /// that ran. An engine that ran with several settings is in it once, naming the ones of its first run.
    /// </summary>
    public static SettingsFile File(IReadOnlyList<RunPlan> runs, DateTimeOffset started) => throw new NotImplementedException();
}
