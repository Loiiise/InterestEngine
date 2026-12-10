using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// How a calculation with a range goes beyond its three scenarios: whether it takes random runs ("random futures") at
/// all, how many, from which seed, and how the rates move.
/// </summary>
/// <remarks>
/// The three scenarios alone are quick: the middle of every range, and every rate at its worst or its best every period.
/// The random runs show what is likely between those edges, and take far longer, so a page asks for them
/// (<see cref="IncludeRandomRuns"/>).
/// </remarks>
public sealed class ScenarioSettings
{
    /// <summary>The most random runs a page accepts.</summary>
    public const int MaximumRuns = 100_000;

    /// <summary>The seed a page starts with.</summary>
    public const int DefaultSeed = 42;

    /// <summary>
    /// Whether a calculation with a range also takes the random runs, after the three scenarios. Off unless set: without
    /// them, the scenarios are the whole calculation, and the other settings here aren't used.
    /// </summary>
    public bool IncludeRandomRuns { get; set; }

    /// <summary>
    /// The number of random runs, from 100 to <see cref="MaximumRuns"/>; 1,000 unless set. A hundred put ten runs beyond
    /// each edge of the standard bands; a wider band asked for takes more (<see cref="Band.RunsNeeded"/>).
    /// </summary>
    public int Runs { get; set; } = RandomScenarioOptions.DefaultRuns;

    /// <summary>
    /// The seed of the random runs. The same seed gives the same runs, so settings can be compared run by run; a page
    /// picks a new one on request.
    /// </summary>
    public int Seed { get; set; } = DefaultSeed;

    /// <summary>How the rates move from period to period; <see cref="MovementKind.Default"/> unless set.</summary>
    public MovementKind Movement { get; set; } = MovementKind.Default;

    /// <summary>The correlation of a <see cref="MovementKind.Custom"/> movement, from −1 to 1.</summary>
    public decimal Correlation { get; set; } = RateMovement.Default.Correlation;

    /// <summary>The persistence of a <see cref="MovementKind.Custom"/> movement, from 0 to 1.</summary>
    public decimal Persistence { get; set; } = RateMovement.Default.Persistence;

    /// <summary>
    /// The engine's <see cref="RandomScenarioOptions"/>: the runs, and <see cref="RateMovement.Default"/>,
    /// <see cref="RateMovement.Independent"/> or the custom correlation and persistence.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A custom value is out of range; <see cref="Check"/> reports it first.</exception>
    public RandomScenarioOptions ToRandomOptions() => new()
    {
        Runs = Runs,
        Movement = Movement switch
        {
            MovementKind.Default => RateMovement.Default,
            MovementKind.Independent => RateMovement.Independent,
            MovementKind.Custom => new RateMovement { Correlation = Correlation, Persistence = Persistence },
            _ => throw new ArgumentOutOfRangeException(nameof(Movement), Movement, "The movement is not a defined value."),
        },
    };

    /// <summary>A new random source seeded with <see cref="Seed"/>, for one calculation.</summary>
    public IRandomSource ToRandomSource() => new SystemRandomSource(Seed);

    /// <summary>
    /// Checks the runs and, for a custom movement, the correlation (−1 to 1) and the persistence (0 to 1). There must be
    /// enough runs for the bands (<see cref="Band.FewestRuns"/>: at least 100, more for a band wider than 80 %), and at most
    /// <see cref="MaximumRuns"/> with the limits. Without random runs nothing here is used, so nothing is checked.
    /// </summary>
    /// <param name="field">The path of the scenario settings, such as <c>Scenarios</c>.</param>
    /// <param name="limits">Whether to check <see cref="MaximumRuns"/>, a limit against typing errors; see <see cref="IEngineSettings.Check"/>.</param>
    /// <param name="bands">The bands to measure besides the standard ones; see <see cref="RunnerOptions.Bands"/>.</param>
    /// <exception cref="ArgumentException">A band wasn't made with <see cref="Band.Of"/>.</exception>
    public IReadOnlyList<SettingsIssue> Check(string field, bool limits = true, IReadOnlyList<Band>? bands = null)
    {
        var issues = new List<SettingsIssue>();
        var fewest = Band.FewestRuns(bands);
        if (!IncludeRandomRuns)
        {
            return issues;
        }

        CheckRuns(issues, $"{field}.{nameof(Runs)}", Runs, fewest, limits);
        Checks.Defined(issues, $"{field}.{nameof(Movement)}", Movement);
        if (Movement == MovementKind.Custom)
        {
            Checks.Between(issues, $"{field}.{nameof(Correlation)}", Correlation, -1m, 1m);
            Checks.Between(issues, $"{field}.{nameof(Persistence)}", Persistence, 0m, 1m);
        }

        return issues;
    }

    /// <summary>
    /// Checks a number of random runs: at least <paramref name="fewest"/> for the bands (a rule, so always checked), and at
    /// most <see cref="MaximumRuns"/> with the limits.
    /// </summary>
    /// <param name="issues">The list to add a problem to.</param>
    /// <param name="field">The path of the runs, such as <c>Scenarios.Runs</c>.</param>
    /// <param name="runs">The number of runs.</param>
    /// <param name="fewest">The fewest runs the bands need (<see cref="Band.FewestRuns"/>).</param>
    /// <param name="limits">Whether to check <see cref="MaximumRuns"/>.</param>
    internal static void CheckRuns(List<SettingsIssue> issues, string field, int runs, int fewest, bool limits)
    {
        if (runs < fewest)
        {
            issues.Add(new SettingsIssue(field, IssueKind.TooFewRunsForBands, fewest));
        }
        else if (limits)
        {
            Checks.AtMost(issues, field, runs, MaximumRuns);
        }
    }
}

/// <summary>How the random rates move from period to period (see <see cref="RateMovement"/>).</summary>
public enum MovementKind
{
    /// <summary>As rates moved in the euro countries: <see cref="RateMovement.Default"/>.</summary>
    Default,

    /// <summary>Fresh, independent values every period: <see cref="RateMovement.Independent"/>.</summary>
    Independent,

    /// <summary>A correlation and a persistence of one's own.</summary>
    Custom,
}
