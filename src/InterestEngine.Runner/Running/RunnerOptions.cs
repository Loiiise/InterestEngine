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
}
