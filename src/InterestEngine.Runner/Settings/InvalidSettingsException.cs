namespace InterestEngine.Runner;

/// <summary>Thrown when settings with problems are calculated. A page checks first (see <see cref="IEngineSettings.Check"/>).</summary>
public sealed class InvalidSettingsException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="issues">The problems <see cref="IEngineSettings.Check"/> found.</param>
    public InvalidSettingsException(IReadOnlyList<SettingsIssue> issues)
        : base("The settings have problems; see Issues.")
    {
        Issues = issues;
    }

    /// <summary>The problems found.</summary>
    public IReadOnlyList<SettingsIssue> Issues { get; }
}
