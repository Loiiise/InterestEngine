namespace InterestEngine.Core;

/// <summary>
/// Runs one engine per <see cref="Scenario"/>, side by side, and returns the results of every period:
/// <see cref="Scenario.Minimum"/>, <see cref="Scenario.Maximum"/> and <see cref="Scenario.Average"/> once, and
/// <see cref="Scenario.Random"/> once per random run.
/// </summary>
/// <typeparam name="TResult">The result of one period of the engine that runs each scenario.</typeparam>
/// <remarks>
/// <para>
/// Every random run draws from a source of its own, split off the random source when the run starts, in run order
/// (<see cref="IRandomSource.Split"/>). So a run doesn't depend on the other runs: the same seed gives the same runs,
/// more runs keep the earlier ones, and <see cref="CalculateRandomRuns(decimal, int)"/> gives the same runs one at a
/// time. Each calculation starts new runs, so a second calculation with the same engine gives other runs.
/// </para>
/// <para>
/// <see cref="CalculatePeriods(decimal, int)"/> keeps every run of every period: 1,000 runs of 360 monthly periods keep
/// 360,000 results, about 100 MB of <see cref="PeriodResult"/>s. <see cref="CalculateRandomRuns(decimal, int)"/> keeps
/// only the run it is calculating.
/// </para>
/// </remarks>
public class ScenarioInterestEngine<TResult> : IInterestEngine<ScenarioResult<TResult>>
    where TResult : PeriodResult
{
    private readonly IInterestEngine<TResult> _minimum;
    private readonly IInterestEngine<TResult> _maximum;
    private readonly IInterestEngine<TResult> _average;
    private readonly IInterestEngine<TResult> _random;
    private readonly int _randomRuns;

    /// <summary>Creates the engine.</summary>
    /// <param name="createEngine">
    /// Creates the engine for one scenario from the <see cref="ScenarioRateSelector"/> of that scenario. It is called
    /// once per scenario. The engine of <see cref="Scenario.Random"/> calculates every run as a separate simulation,
    /// so it must not keep the state of a calculation itself.
    /// </param>
    /// <param name="randomSource">
    /// The random numbers for <see cref="Scenario.Random"/>: every run draws from a source split off it. An unseeded
    /// <see cref="SystemRandomSource"/> when <see langword="null"/>.
    /// </param>
    /// <param name="randomOptions">
    /// How to calculate <see cref="Scenario.Random"/>: the number of runs and how the rates move; the defaults of
    /// <see cref="RandomScenarioOptions"/> when <see langword="null"/>.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="createEngine"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The number of runs in <paramref name="randomOptions"/> is less than 1.
    /// </exception>
    public ScenarioInterestEngine(
        Func<IRateSelector, IInterestEngine<TResult>> createEngine,
        IRandomSource? randomSource = null,
        RandomScenarioOptions? randomOptions = null)
    {
        ArgumentNullException.ThrowIfNull(createEngine);

        var options = randomOptions ?? new RandomScenarioOptions();
        if (options.Runs < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(randomOptions),
                options.Runs,
                "At least one random run is required.");
        }

        var source = randomSource ?? new SystemRandomSource();
        _minimum = createEngine(new ScenarioRateSelector(Scenario.Minimum, source));
        _maximum = createEngine(new ScenarioRateSelector(Scenario.Maximum, source));
        _average = createEngine(new ScenarioRateSelector(Scenario.Average, source));
        _random = createEngine(new ScenarioRateSelector(Scenario.Random, source, options.Movement));
        _randomRuns = options.Runs;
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

    /// <summary>
    /// Calculates the random runs one at a time, as the sequence is enumerated, and returns the result of every period of
    /// each run. They are the runs <see cref="CalculatePeriods(decimal, int)"/> gives, without keeping them all at once:
    /// only the run being calculated is held, however many runs there are.
    /// </summary>
    /// <param name="startingAmount">The balance at the start of the first period.</param>
    /// <param name="periods">The number of periods to calculate.</param>
    /// <returns>
    /// One list per run, in run order, with the result of every period. A run starts when it is enumerated, from the next
    /// source split off the random source, so enumerate the sequence once: enumerating it again gives other runs.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="periods"/> is less than 1. It is checked straight away, before anything is enumerated.
    /// </exception>
    public IEnumerable<IReadOnlyList<TResult>> CalculateRandomRuns(decimal startingAmount, int periods)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(periods, 1);
        return RandomRuns(() => _random.CalculatePeriods(startingAmount, periods));
    }

    /// <summary>
    /// Calculates the random runs one at a time, one period per input, as the sequence is enumerated, and returns the
    /// result of every period of each run. They are the runs
    /// <see cref="CalculatePeriods(decimal, IReadOnlyList{PeriodInput})"/> gives, without keeping them all at once: only
    /// the run being calculated is held, however many runs there are.
    /// </summary>
    /// <param name="startingAmount">The balance at the start of the first period.</param>
    /// <param name="periods">The changes for each period, one input per period. Every run gets the same inputs.</param>
    /// <returns>
    /// One list per run, in run order, with the result of every period. A run starts when it is enumerated, from the next
    /// source split off the random source, so enumerate the sequence once: enumerating it again gives other runs.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="periods"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="periods"/> is empty. Both are checked straight away, before anything is enumerated.
    /// </exception>
    public IEnumerable<IReadOnlyList<TResult>> CalculateRandomRuns(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods)
    {
        ArgumentNullException.ThrowIfNull(periods);
        if (periods.Count == 0)
        {
            throw new ArgumentException("At least one period is required.", nameof(periods));
        }

        return RandomRuns(() => _random.CalculatePeriods(startingAmount, periods));
    }

    /// <inheritdoc />
    public IInterestSimulation<ScenarioResult<TResult>> StartSimulation(decimal startingAmount)
    {
        // Every simulation starts its rate path, and so splits off its random source, here: in run order.
        var randomRuns = new IInterestSimulation<TResult>[_randomRuns];
        for (var run = 0; run < randomRuns.Length; run++)
        {
            randomRuns[run] = _random.StartSimulation(startingAmount);
        }

        return new Simulation(
            _minimum.StartSimulation(startingAmount),
            _maximum.StartSimulation(startingAmount),
            _average.StartSimulation(startingAmount),
            randomRuns);
    }

    /// <summary>
    /// Calculates the runs in order, each when it is enumerated. Each calculation of the random scenario's engine starts
    /// a path, and so splits off the next source, just like the runs of <see cref="StartSimulation"/>.
    /// </summary>
    private IEnumerable<IReadOnlyList<TResult>> RandomRuns(Func<IReadOnlyList<TResult>> calculateRun)
    {
        for (var run = 0; run < _randomRuns; run++)
        {
            yield return calculateRun();
        }
    }

    /// <summary>Runs the simulations of the four scenarios, and of every random run, in lock-step.</summary>
    private sealed class Simulation(
        IInterestSimulation<TResult> minimum,
        IInterestSimulation<TResult> maximum,
        IInterestSimulation<TResult> average,
        IInterestSimulation<TResult>[] randomRuns)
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
            foreach (var run in randomRuns)
            {
                run.Adjust(amount);
            }
        }

        public ScenarioResult<TResult> Next(PeriodInput? input = null)
        {
            var result = new ScenarioResult<TResult>(
                minimum.Next(input),
                maximum.Next(input),
                average.Next(input),
                // Each run draws from a source of its own, so stepping them in turn doesn't change their results.
                new RandomRuns<TResult>(Array.ConvertAll(randomRuns, run => run.Next(input))));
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
/// <param name="randomOptions">
/// How to calculate <see cref="Scenario.Random"/>: the number of runs and how the rates move; the defaults of
/// <see cref="RandomScenarioOptions"/> when <see langword="null"/>.
/// </param>
public sealed class ScenarioInterestEngine(
    InterestEngineOptions options,
    IRandomSource? randomSource = null,
    RandomScenarioOptions? randomOptions = null)
    : ScenarioInterestEngine<PeriodResult>(
        selector => new StandardInterestEngine(options, selector),
        randomSource,
        randomOptions);
