namespace InterestEngine.Runner;

/// <summary>
/// What every settings object the browser remembers has: the version of its format, written into its JSON
/// (<see cref="RunnerJson"/>), so a later format can be told apart.
/// </summary>
public interface ISettings
{
    /// <summary>The version of the settings format, written into the JSON (<see cref="RunnerJson.CurrentVersion"/>).</summary>
    int Version { get; set; }
}
