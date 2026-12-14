namespace InterestEngine.ConsoleApp;

/// <summary>
/// A command that can't be used as typed: the message says what is wrong and how to put it right, and the program exits
/// with <see cref="ExitCodes.Usage"/>.
/// </summary>
internal class UsageException(string message) : Exception(message);

/// <summary>
/// A flag that was given but wouldn't count in a run, as its settings leave nothing for it to do. A command with one run
/// is refused; with more, the runs it doesn't count in run without it, and only a flag that counts in none is refused.
/// </summary>
/// <param name="flag">The flag, like <c>--yearly</c>.</param>
/// <param name="message">Why it wouldn't count, and what to do.</param>
internal sealed class NotCountedException(string flag, string message) : UsageException(message)
{
    /// <summary>The flag that wouldn't count.</summary>
    public string Flag { get; } = flag;
}

/// <summary>
/// Settings that can't run, found before anything runs, such as an engine that names no tax setting: each line says
/// where and what to do, and the program exits with <see cref="ExitCodes.Settings"/>.
/// </summary>
/// <param name="lines">The problems, a line each.</param>
internal sealed class SettingsRefusedException(IReadOnlyList<string> lines) : Exception(string.Join('\n', lines))
{
    /// <summary>The problems, a line each.</summary>
    public IReadOnlyList<string> Lines { get; } = lines;
}
