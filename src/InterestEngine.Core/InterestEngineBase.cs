namespace InterestEngine.Core;

/// <summary>
/// Base class for engines that follow a single scenario. It runs the periods, picks each period's rates with an
/// <see cref="IRateSelector"/>, and works out the real values from the inflation.
/// </summary>
/// <typeparam name="TResult">The result of one period.</typeparam>
/// <remarks>
/// Specialised engines (a loan, a mortgage, a pension) derive from this class. They schedule their own deposits and
/// payments with <see cref="GetScheduledAdjustment"/> and shape their results with <see cref="CreateResult"/>.
/// Wrapped in a <see cref="ScenarioInterestEngine{TResult}"/>, such an engine runs once per scenario.
/// </remarks>
public abstract class InterestEngineBase<TResult> : IInterestEngine<TResult>
    where TResult : PeriodResult
{
    /// <summary>Creates the engine.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each period's value from a rate. Leave <see langword="null"/> to accept fixed rates only.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The period in <paramref name="options"/> is not a defined value.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A rate in <paramref name="options"/> is a range and no <paramref name="rateSelector"/> is given.
    /// </exception>
    protected InterestEngineBase(InterestEngineOptions options, IRateSelector? rateSelector = null)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc />
    public Period Period => throw new NotImplementedException();

    /// <inheritdoc />
    public TResult CalculateFinal(decimal startingAmount, int periods) => throw new NotImplementedException();

    /// <inheritdoc />
    public TResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public IReadOnlyList<TResult> CalculatePeriods(decimal startingAmount, int periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public IReadOnlyList<TResult> CalculatePeriods(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public IInterestSimulation<TResult> StartSimulation(decimal startingAmount) => throw new NotImplementedException();

    /// <summary>
    /// Schedules deposits or payments for a period, on top of the ones passed in. Called once per period, after the
    /// period's rates are picked and before anything is calculated. The default schedules nothing.
    /// </summary>
    /// <param name="context">What is known about the period.</param>
    protected virtual PeriodAdjustment GetScheduledAdjustment(PeriodContext context) => PeriodAdjustment.None;

    /// <summary>Turns the calculated figures of a period into this engine's result.</summary>
    /// <param name="result">The figures of the period.</param>
    protected abstract TResult CreateResult(PeriodResult result);
}
