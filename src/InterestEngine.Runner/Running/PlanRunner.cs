namespace InterestEngine.Runner;

/// <summary>Calculates the plan page, the way <see cref="CompoundInterestRunner"/> calculates an engine page.</summary>
/// <remarks>
/// With fixed rates it calculates one path with the plan calculator. With a range it calculates the minimum, maximum and
/// average scenarios in full, then the random runs one at a time, seeded with <see cref="ScenarioSettings.Seed"/>: the runs
/// of <see cref="Plan.ScenarioPlanCalculator"/>. Of every run it keeps net worth at the recorded periods, the month each
/// milestone is reached in, and the run's total taxes.
/// </remarks>
public static class PlanRunner
{
    /// <summary>Calculates the settings.</summary>
    /// <param name="settings">The settings; they are copied, so they may change while it runs.</param>
    /// <param name="progress">Receives the progress after every run; may be <see langword="null"/>.</param>
    /// <param name="options">How to share the thread; the defaults of <see cref="RunnerOptions"/> when <see langword="null"/>.</param>
    /// <param name="cancellationToken">Stops the calculation at the next run.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidSettingsException">The settings have problems; no engine is called.</exception>
    /// <exception cref="OperationCanceledException">The calculation was cancelled.</exception>
    public static Task<PlanReport> RunAsync(
        PlanSettings settings,
        IProgress<RunProgress<PlanReport>>? progress = null,
        RunnerOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
