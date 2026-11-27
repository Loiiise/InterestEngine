using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// A figure of a period's result that a report keeps across the random runs, such as the closing balance. The runner
/// records it at every recorded period of every run, because a run is dropped once it is calculated.
/// </summary>
/// <typeparam name="TResult">The engine's result of one period.</typeparam>
/// <param name="Name">A name that is unique within the report, such as <c>balance</c>.</param>
/// <param name="Value">Picks the amount from a result.</param>
public sealed record Figure<TResult>(string Name, Func<TResult, Amount> Value)
    where TResult : PeriodResult;
