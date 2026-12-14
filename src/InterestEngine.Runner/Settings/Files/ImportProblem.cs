namespace InterestEngine.Runner;

/// <summary>Why a settings file, or an item of one, can't be imported (<see cref="SettingsImport"/>).</summary>
public enum ImportProblem
{
    /// <summary>
    /// Larger than a settings file can be (<see cref="SettingsFile.MaximumLength"/>), or a link that unpacks to more.
    /// </summary>
    TooLarge,

    /// <summary>Not JSON, not a settings file of this site, or a link that can't be unpacked.</summary>
    NotSettings,

    /// <summary>
    /// Written by a later version of the program than this one reads (<see cref="RunnerJson.CurrentVersion"/>): the whole
    /// file, or one item.
    /// </summary>
    LaterVersion,

    /// <summary>
    /// An item that doesn't read as the settings it should hold: another kind of engine, an item without a name, a value of
    /// the wrong kind, nothing (<c>null</c>) where a value is needed, or tax rules left out that the program can't rebuild
    /// from their figures. In a file of version 1 also presets of one's own whose names can't be used.
    /// </summary>
    Damaged,
}
