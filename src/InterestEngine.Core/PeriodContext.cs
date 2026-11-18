namespace InterestEngine.Core;

/// <summary>
/// What a specialised engine knows about a period when
/// <see cref="InterestEngineBase{TResult}.GetScheduledAdjustment(PeriodContext)"/> is called:
/// the rates and the adjustments passed in are known, nothing has been calculated yet.
/// </summary>
public sealed record PeriodContext
{
    /// <summary>The number of the period, starting at 1.</summary>
    public required int PeriodNumber { get; init; }

    /// <summary>The nominal balance at the start of the period, before any adjustments.</summary>
    public required decimal OpeningBalance { get; init; }

    /// <summary>The interest rate that will be applied in this period.</summary>
    public required decimal InterestRate { get; init; }

    /// <summary>The inflation that will be applied in this period.</summary>
    public required decimal InflationRate { get; init; }

    /// <summary>
    /// The deposits and withdrawals passed in for this period, before the engine schedules its own: at the start, the
    /// amounts given to <see cref="IInterestSimulation{TResult}.Adjust"/> plus
    /// <see cref="PeriodInput.AdjustmentAtStart"/>; at the end, <see cref="PeriodInput.AdjustmentAtEnd"/>.
    /// </summary>
    public PeriodAdjustment PassedInAdjustment { get; init; }

    /// <summary>The result of the previous period in the same scenario, or <see langword="null"/> for the first.</summary>
    public PeriodResult? Previous { get; init; }
}
