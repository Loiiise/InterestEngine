using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Pension;

namespace InterestEngine.Runner;

/// <summary>Calculates the compound interest page.</summary>
/// <remarks>
/// <para>
/// With fixed rates it calculates one path with the plain calculator. With a range it calculates the minimum, maximum
/// and average scenarios in full, then, when <see cref="ScenarioSettings.IncludeRandomRuns"/>, the random runs one at a
/// time (<see cref="ScenarioInterestEngine{TResult}.CalculateRandomRuns(decimal, int)"/>), seeded with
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
        ScenarioRunner.RunAsync(
            settings,
            copy =>
            {
                var engineOptions = copy.ToOptions();
                return new EngineCalculators<CompoundInterestPeriodResult>(
                    () => new CompoundInterestCalculator(engineOptions),
                    scenario => new CompoundInterestCalculator(engineOptions, new ScenarioRateSelector(scenario)),
                    () => new ScenarioCompoundInterestCalculator(
                        engineOptions,
                        copy.Scenarios.ToRandomSource(),
                        copy.Scenarios.ToRandomOptions()));
            },
            copy => copy.StartingAmount,
            copy => copy.Period,
            CompoundInterestReport.Figures,
            (copy, snapshot, scenarios) => new CompoundInterestReport { Settings = copy, Snapshot = snapshot, Scenarios = scenarios },
            progress,
            options,
            cancellationToken);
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
        ScenarioRunner.RunAsync(
            settings,
            copy =>
            {
                var engineOptions = copy.ToOptions();
                return new EngineCalculators<LoanPeriodResult>(
                    () => new LoanCalculator(engineOptions),
                    scenario => new LoanCalculator(engineOptions, new ScenarioRateSelector(scenario)),
                    () => new ScenarioLoanCalculator(engineOptions, copy.Scenarios.ToRandomSource(), copy.Scenarios.ToRandomOptions()));
            },
            copy => copy.Amount,
            copy => copy.Period,
            LoanReport.Figures,
            (copy, snapshot, scenarios) => new LoanReport { Settings = copy, Snapshot = snapshot, Scenarios = scenarios },
            progress,
            options,
            cancellationToken);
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
        ScenarioRunner.RunAsync(
            settings,
            copy =>
            {
                var engineOptions = copy.ToOptions();
                return new EngineCalculators<MortgagePeriodResult>(
                    () => new MortgageCalculator(engineOptions),
                    scenario => new MortgageCalculator(engineOptions, new ScenarioRateSelector(scenario)),
                    () => new ScenarioMortgageCalculator(engineOptions, copy.Scenarios.ToRandomSource(), copy.Scenarios.ToRandomOptions()));
            },
            copy => copy.Amount,
            _ => Period.Month,
            MortgageReport.Figures,
            (copy, snapshot, scenarios) => new MortgageReport { Settings = copy, Snapshot = snapshot, Scenarios = scenarios },
            progress,
            options,
            cancellationToken);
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
        ScenarioRunner.RunAsync(
            settings,
            copy =>
            {
                var engineOptions = copy.ToOptions();
                return new EngineCalculators<PensionPeriodResult>(
                    () => new PensionCalculator(engineOptions),
                    scenario => new PensionCalculator(engineOptions, new ScenarioRateSelector(scenario)),
                    () => new ScenarioPensionCalculator(engineOptions, copy.Scenarios.ToRandomSource(), copy.Scenarios.ToRandomOptions()));
            },
            copy => copy.StartingCapital,
            _ => Period.Year,
            PensionReport.Figures,
            (copy, snapshot, scenarios) => new PensionReport { Settings = copy, Snapshot = snapshot, Scenarios = scenarios },
            progress,
            options,
            cancellationToken);
}
