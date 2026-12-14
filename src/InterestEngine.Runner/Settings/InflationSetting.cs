using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// How prices rise and how the rates move with them, under a name: a range of inflation per year, and how every rate moves
/// along its path in the random futures (<see cref="Movement"/>). A settings file holds a list of them
/// (<see cref="SettingsFile.InflationSettings"/>), and every engine names the one it uses.
/// </summary>
/// <remarks>
/// The movement is here rather than with the other settings of the random futures, as it describes the economy, not the
/// calculation, and comes from the same history as the range. The persistence moves the interest rates too, as the engine
/// has one persistence for every rate.
/// </remarks>
public sealed class InflationSetting : ISettings
{
    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <summary>The name, unique among the inflation settings of a file; <i>Dutch history</i> unless set.</summary>
    public string Name { get; set; } = "Dutch history";

    /// <summary>
    /// Inflation per year, as a range: what the Dutch history of every year suggests unless set (see
    /// <see cref="RateSuggestions.Inflation"/>). The loan, which only uses it for amounts in today's money, takes the
    /// expected rate.
    /// </summary>
    public RateSetting Inflation { get; set; } = HistoryDefaults.Inflation();

    /// <summary>How the rates move in the random futures: as the euro countries' history suggests unless set.</summary>
    public MovementKind Movement { get; set; } = MovementKind.Default;

    /// <summary>
    /// How strongly interest follows inflation, from −1 to 1, for <see cref="MovementKind.Custom"/>; that of
    /// <see cref="RateMovement.Default"/> unless set.
    /// </summary>
    public decimal Correlation { get; set; } = RateMovement.Default.Correlation;

    /// <summary>
    /// How much of a rate's distance from the middle of its range is left a year later, from 0 to 1, for
    /// <see cref="MovementKind.Custom"/>; that of <see cref="RateMovement.Default"/> unless set.
    /// </summary>
    public decimal Persistence { get; set; } = RateMovement.Default.Persistence;

    /// <summary>
    /// Checks the setting: the range, and the movement, with its correlation and persistence when it's
    /// <see cref="MovementKind.Custom"/>. The name is checked by the file, which knows the others
    /// (<see cref="SettingsFile.Check"/>).
    /// </summary>
    /// <returns>The problems; none when every engine can use the setting.</returns>
    public IReadOnlyList<SettingsIssue> Check()
    {
        var issues = new List<SettingsIssue>();
        if (Inflation is null)
        {
            issues.Add(new SettingsIssue(nameof(Inflation), IssueKind.Required));
        }
        else
        {
            issues.AddRange(Inflation.Check(nameof(Inflation)));
        }

        Checks.Defined(issues, nameof(Movement), Movement);
        if (Movement == MovementKind.Custom)
        {
            Checks.Between(issues, nameof(Correlation), Correlation, -1m, 1m);
            Checks.Between(issues, nameof(Persistence), Persistence, 0m, 1m);
        }

        return issues;
    }
}
