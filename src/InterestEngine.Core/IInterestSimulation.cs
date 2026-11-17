namespace InterestEngine.Core;

/// <summary>
/// A step-by-step calculation: calculate a period, adjust the balance, calculate the next period, and so on.
/// </summary>
/// <typeparam name="TResult">The result of one period.</typeparam>
/// <remarks>A simulation is not thread-safe.</remarks>
public interface IInterestSimulation<TResult>
{
    /// <summary>The number of periods calculated so far.</summary>
    int PeriodsCompleted { get; }

    /// <summary>The results of the periods calculated so far, in order.</summary>
    IReadOnlyList<TResult> Results { get; }

    /// <summary>
    /// Deposits (positive) or withdraws (negative) an amount before the next period's interest. It is reported as part
    /// of the next period's <see cref="PeriodResult.Adjustment"/>, and several calls add up. In a scenario simulation
    /// the amount applies to every scenario and every random run.
    /// </summary>
    /// <param name="amount">The amount to deposit or withdraw.</param>
    void Adjust(decimal amount);

    /// <summary>Calculates the next period.</summary>
    /// <param name="input">Changes for this period, or <see langword="null"/> for none.</param>
    /// <exception cref="ArgumentException">A rate is a range that the engine's rate selector does not accept.</exception>
    TResult Next(PeriodInput? input = null);
}
