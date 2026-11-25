namespace InterestEngine.Runner;

/// <summary>Calculates the compound interest page.</summary>
/// <remarks>
/// <para>
/// With fixed rates it calculates one path with the plain calculator. With a range it calculates the minimum, maximum
/// and average scenarios in full, then the random runs one at a time
/// (<see cref="Core.ScenarioInterestEngine{TResult}.CalculateRandomRuns(decimal, int)"/>), seeded with
/// <see cref="ScenarioSettings.Seed"/>: the runs of the library's scenario calculator. It keeps the first run in full and
/// only the recorded figures of the others.
/// </para>
/// <para>
/// It hands control back every <see cref="RunnerOptions.YieldInterval"/>, reports progress after every run, and stops at
/// the next run when cancelled.
/// </para>
/// </remarks>
public static class CompoundInterestRunner
{
    /// <summary>Calculates the settings.</summary>
    /// <param name="settings">The settings; they are copied, so they may change while it runs.</param>
    /// <param name="progress">Receives the progress after every run; may be <see langword="null"/>.</param>
    /// <param name="options">How to share the thread; the defaults of <see cref="RunnerOptions"/> when <see langword="null"/>.</param>
    /// <param name="cancellationToken">Stops the calculation at the next run.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidSettingsException">The settings have problems; no engine is called.</exception>
    /// <exception cref="OperationCanceledException">The calculation was cancelled.</exception>
    public static Task<CompoundInterestReport> RunAsync(
        CompoundInterestSettings settings,
        IProgress<RunProgress<CompoundInterestReport>>? progress = null,
        RunnerOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}

/// <summary>Calculates the loan page, the way <see cref="CompoundInterestRunner"/> does.</summary>
public static class LoanRunner
{
    /// <summary>Calculates the settings.</summary>
    /// <param name="settings">The settings; they are copied, so they may change while it runs.</param>
    /// <param name="progress">Receives the progress after every run; may be <see langword="null"/>.</param>
    /// <param name="options">How to share the thread; the defaults of <see cref="RunnerOptions"/> when <see langword="null"/>.</param>
    /// <param name="cancellationToken">Stops the calculation at the next run.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidSettingsException">The settings have problems; no engine is called.</exception>
    /// <exception cref="OperationCanceledException">The calculation was cancelled.</exception>
    public static Task<LoanReport> RunAsync(
        LoanSettings settings,
        IProgress<RunProgress<LoanReport>>? progress = null,
        RunnerOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}

/// <summary>Calculates the mortgage page, the way <see cref="CompoundInterestRunner"/> does.</summary>
public static class MortgageRunner
{
    /// <summary>Calculates the settings.</summary>
    /// <param name="settings">The settings; they are copied, so they may change while it runs.</param>
    /// <param name="progress">Receives the progress after every run; may be <see langword="null"/>.</param>
    /// <param name="options">How to share the thread; the defaults of <see cref="RunnerOptions"/> when <see langword="null"/>.</param>
    /// <param name="cancellationToken">Stops the calculation at the next run.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidSettingsException">The settings have problems; no engine is called.</exception>
    /// <exception cref="OperationCanceledException">The calculation was cancelled.</exception>
    public static Task<MortgageReport> RunAsync(
        MortgageSettings settings,
        IProgress<RunProgress<MortgageReport>>? progress = null,
        RunnerOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}

/// <summary>Calculates the pension page, the way <see cref="CompoundInterestRunner"/> does.</summary>
public static class PensionRunner
{
    /// <summary>Calculates the settings.</summary>
    /// <param name="settings">The settings; they are copied, so they may change while it runs.</param>
    /// <param name="progress">Receives the progress after every run; may be <see langword="null"/>.</param>
    /// <param name="options">How to share the thread; the defaults of <see cref="RunnerOptions"/> when <see langword="null"/>.</param>
    /// <param name="cancellationToken">Stops the calculation at the next run.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidSettingsException">The settings have problems; no engine is called.</exception>
    /// <exception cref="OperationCanceledException">The calculation was cancelled.</exception>
    public static Task<PensionReport> RunAsync(
        PensionSettings settings,
        IProgress<RunProgress<PensionReport>>? progress = null,
        RunnerOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
