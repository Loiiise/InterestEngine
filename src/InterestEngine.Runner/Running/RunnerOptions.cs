namespace InterestEngine.Runner;

/// <summary>How a calculation shares the thread with the page it runs in.</summary>
public sealed record RunnerOptions
{
    /// <summary>
    /// How long the runner calculates before it hands control back, between runs, so the page keeps drawing and Cancel
    /// responds. WebAssembly in a browser has one thread. 40 ms unless set.
    /// </summary>
    public TimeSpan YieldInterval { get; init; } = TimeSpan.FromMilliseconds(40);

    /// <summary>
    /// How often a progress report carries a provisional report of the runs done so far: <see cref="TimeSpan.Zero"/> after
    /// every run, <see cref="Timeout.InfiniteTimeSpan"/> never. A second unless set.
    /// </summary>
    public TimeSpan ProvisionalInterval { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Whether the settings must also keep to the limits against typing errors before they are calculated (see
    /// <see cref="IEngineSettings.Check"/>). On unless set, as the website wants; a front end that warns about a long
    /// calculation instead, such as the console app, turns it off. The engines' own rules are checked either way.
    /// </summary>
    public bool CheckLimits { get; init; } = true;

    /// <summary>
    /// The bands to measure besides the standard ones (<see cref="Band.Standard"/>), such as <c>Band.Of(95m)</c>: every
    /// report's percentiles then hold them too (<see cref="ScenarioReport{TResult}.MeasuredBands"/>). None unless set; a band
    /// named twice counts once. They change what's measured, not what's calculated, so they aren't settings. The settings'
    /// random runs must be enough for them (<see cref="Band.RunsNeeded"/>), or the calculation is refused as settings with
    /// problems are.
    /// </summary>
    public IReadOnlyList<Band> Bands { get; init; } = [];
}
