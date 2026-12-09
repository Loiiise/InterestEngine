namespace InterestEngine.ConsoleApp;

/// <summary>
/// The names of a run's files: the stamp of the time it started, the program's name, the run's name and what each file
/// holds, such as <c>2026-12-07-1432-interestengine-mortgage-minimum.csv</c>.
/// </summary>
internal static class RunNames
{
    /// <summary>
    /// The longest name: a file name can have 255 characters, and the longest a run makes adds 35 for the prefix with a
    /// number (<c>2026-12-07-1432-999-interestengine-</c>) and 21 for the longest ending (<c>-accounts-minimum.csv</c>).
    /// </summary>
    public const int LongestName = 199;

    /// <summary>The longest path, folder included, that Excel on Windows opens; a longer one gets a warning.</summary>
    public const int LongestPath = 218;

    /// <summary>
    /// Why a name can't be used, or <see langword="null"/> when it can: it uses the letters A to Z and a to z, the digits,
    /// '-' and '_', starts with a letter or digit, isn't a device name Windows keeps, and has at most
    /// <see cref="LongestName"/> characters.
    /// </summary>
    public static string? Problem(string name) => throw new NotImplementedException();

    /// <summary>The stamp of a run that starts at a local time: <c>2026-12-07-1432</c>, to the minute and without a colon.</summary>
    public static string Stamp(DateTime localTime) => throw new NotImplementedException();
}
