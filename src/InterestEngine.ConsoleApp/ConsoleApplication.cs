using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// The program: <c>interestengine &lt;engine&gt; &lt;values&gt; [flags]</c>. It reads the command, builds the engine's
/// settings from a base, the values and the flags, calculates them through the Runner, writes the tables as CSV files and
/// prints a summary; or it shows help or the version.
/// </summary>
internal static class ConsoleApplication
{
    /// <summary>Runs a command and returns the exit code (<see cref="ExitCodes"/>).</summary>
    /// <param name="args">The words after the program's name.</param>
    /// <param name="environment">The console, the folder, the clock and Ctrl+C.</param>
    public static Task<int> RunAsync(IReadOnlyList<string> args, ConsoleEnvironment environment) =>
        throw new NotImplementedException();

    /// <summary>The settings a command would calculate: its base, then its values, then its flags, after its refusals.</summary>
    /// <param name="args">The words after the program's name, starting with the engine.</param>
    /// <param name="environment">The environment, for this year and files to read.</param>
    /// <exception cref="UsageException">The command can't be used as typed.</exception>
    public static IEngineSettings SettingsOf(IReadOnlyList<string> args, ConsoleEnvironment environment) =>
        throw new NotImplementedException();
}
