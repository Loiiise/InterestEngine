namespace InterestEngine.Core;

/// <summary>
/// Runs one engine per <see cref="Scenario"/>, side by side, and returns the four results of every period.
/// </summary>
/// <typeparam name="TResult">The result of one period of the engine that runs each scenario.</typeparam>
public class ScenarioInterestEngine<TResult> : IInterestEngine<ScenarioResult<TResult>>
    where TResult : PeriodResult
{
    /// <summary>Creates the engine.</summary>
    /// <param name="createEngine">
    /// Creates the engine for one scenario from the <see cref="ScenarioRateSelector"/> of that scenario. It is called
    /// once per scenario.
    /// </param>
    /// <param name="randomSource">
    /// The random numbers for <see cref="Scenario.Random"/>; an unseeded <see cref="SystemRandomSource"/> when
    /// <see langword="null"/>.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="createEngine"/> is <see langword="null"/>.</exception>
    public ScenarioInterestEngine(
        Func<IRateSelector, IInterestEngine<TResult>> createEngine,
        IRandomSource? randomSource = null)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc />
    public Period Period => throw new NotImplementedException();

    /// <inheritdoc />
    public ScenarioResult<TResult> CalculateFinal(decimal startingAmount, int periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public ScenarioResult<TResult> CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public IReadOnlyList<ScenarioResult<TResult>> CalculatePeriods(decimal startingAmount, int periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public IReadOnlyList<ScenarioResult<TResult>> CalculatePeriods(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public IInterestSimulation<ScenarioResult<TResult>> StartSimulation(decimal startingAmount) =>
        throw new NotImplementedException();
}

/// <summary>
/// Calculates the four scenarios with a <see cref="StandardInterestEngine"/> each. Use it when a rate is a range.
/// </summary>
/// <param name="options">The configuration.</param>
/// <param name="randomSource">
/// The random numbers for <see cref="Scenario.Random"/>; an unseeded <see cref="SystemRandomSource"/> when
/// <see langword="null"/>.
/// </param>
public sealed class ScenarioInterestEngine(InterestEngineOptions options, IRandomSource? randomSource = null)
    : ScenarioInterestEngine<PeriodResult>(selector => new StandardInterestEngine(options, selector), randomSource);
