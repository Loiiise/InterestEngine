namespace InterestEngine.Core;

/// <summary>
/// Runs one engine per <see cref="Scenario"/>, side by side, and returns the four results of every period.
/// </summary>
/// <typeparam name="TResult">The result of one period of the engine that runs each scenario.</typeparam>
public class ScenarioInterestEngine<TResult> : IInterestEngine<ScenarioResult<TResult>>
    where TResult : PeriodResult
{
    private readonly IInterestEngine<TResult> _minimum;
    private readonly IInterestEngine<TResult> _maximum;
    private readonly IInterestEngine<TResult> _average;
    private readonly IInterestEngine<TResult> _random;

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
        ArgumentNullException.ThrowIfNull(createEngine);

        var source = randomSource ?? new SystemRandomSource();
        _minimum = createEngine(new ScenarioRateSelector(Scenario.Minimum, source));
        _maximum = createEngine(new ScenarioRateSelector(Scenario.Maximum, source));
        _average = createEngine(new ScenarioRateSelector(Scenario.Average, source));
        _random = createEngine(new ScenarioRateSelector(Scenario.Random, source));
    }

    /// <inheritdoc />
    public Period Period => _minimum.Period;

    /// <inheritdoc />
    public ScenarioResult<TResult> CalculateFinal(decimal startingAmount, int periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    public ScenarioResult<TResult> CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    public IReadOnlyList<ScenarioResult<TResult>> CalculatePeriods(decimal startingAmount, int periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    public IReadOnlyList<ScenarioResult<TResult>> CalculatePeriods(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    public IInterestSimulation<ScenarioResult<TResult>> StartSimulation(decimal startingAmount) =>
        new Simulation(
            _minimum.StartSimulation(startingAmount),
            _maximum.StartSimulation(startingAmount),
            _average.StartSimulation(startingAmount),
            _random.StartSimulation(startingAmount));

    /// <summary>Runs the simulations of the four scenarios in lock-step.</summary>
    private sealed class Simulation(
        IInterestSimulation<TResult> minimum,
        IInterestSimulation<TResult> maximum,
        IInterestSimulation<TResult> average,
        IInterestSimulation<TResult> random)
        : IInterestSimulation<ScenarioResult<TResult>>
    {
        private readonly List<ScenarioResult<TResult>> _results = [];

        public int PeriodsCompleted => _results.Count;

        public IReadOnlyList<ScenarioResult<TResult>> Results => _results;

        public void Adjust(decimal amount)
        {
            minimum.Adjust(amount);
            maximum.Adjust(amount);
            average.Adjust(amount);
            random.Adjust(amount);
        }

        public ScenarioResult<TResult> Next(PeriodInput? input = null)
        {
            var result = new ScenarioResult<TResult>(
                minimum.Next(input),
                maximum.Next(input),
                average.Next(input),
                random.Next(input));
            _results.Add(result);
            return result;
        }
    }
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
