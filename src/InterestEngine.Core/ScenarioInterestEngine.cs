namespace InterestEngine.Core;

/// <summary>
/// Runs one engine per <see cref="Scenario"/>, side by side, and returns the results of every period:
/// <see cref="Scenario.Minimum"/>, <see cref="Scenario.Maximum"/> and <see cref="Scenario.Average"/> once, and
/// <see cref="Scenario.Random"/> once per random run.
/// </summary>
/// <typeparam name="TResult">The result of one period of the engine that runs each scenario.</typeparam>
/// <remarks>
/// The random runs draw from one random source, taking turns every period, so the same seed and number of runs give
/// the same results. Every run of every period is kept: 1,000 runs of 360 monthly periods keep 360,000 results, about
/// 100 MB of <see cref="PeriodResult"/>s.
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
    /// The random numbers for <see cref="Scenario.Random"/>; an unseeded <see cref="SystemRandomSource"/> when
    /// <see langword="null"/>.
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

    /// <inheritdoc />
    public IInterestSimulation<ScenarioResult<TResult>> StartSimulation(decimal startingAmount)
    {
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
                // The runs take turns in a fixed order, so a seeded random source gives the same results every time.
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
