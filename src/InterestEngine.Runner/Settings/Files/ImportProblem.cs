namespace InterestEngine.Runner;

/// <summary>Why a settings file, or a part of one, can't be imported (<see cref="SettingsImport"/>).</summary>
public enum ImportProblem
{
    /// <summary>
    /// Larger than a settings file can be (<see cref="SettingsFile.MaximumLength"/>), or a link that unpacks to more.
    /// </summary>
    TooLarge,

    /// <summary>Not JSON, not a settings file of this site, or a link that can't be unpacked.</summary>
    NotSettings,

    /// <summary>
    /// Written by a later version of the site than this one reads (<see cref="RunnerJson.CurrentVersion"/>): the whole file,
    /// or one part.
    /// </summary>
    LaterVersion,

    /// <summary>
    /// A part that doesn't read as the settings it should hold: another page's settings, a value of the wrong kind, nothing
    /// (<c>null</c>) where a value is needed, presets of one's own whose names can't be used, or tax rules named by where
    /// they came from that this site doesn't have.
    /// </summary>
    Damaged,
}
