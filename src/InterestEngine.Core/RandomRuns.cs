using System.Collections;

namespace InterestEngine.Core;

/// <summary>
/// The results of one period in every random run of <see cref="Scenario.Random"/>, in the order of the runs.
/// </summary>
/// <typeparam name="TResult">The result of one period of the engine that runs each scenario.</typeparam>
/// <remarks>
/// Each run is a complete, consistent path; <see cref="Distribution(Func{TResult, decimal})"/> describes a figure
/// across the runs. Two instances are equal when they hold equal results in the same order.
/// </remarks>
public sealed class RandomRuns<TResult> : IReadOnlyList<TResult>, IEquatable<RandomRuns<TResult>>
    where TResult : PeriodResult
{
    private readonly TResult[] _runs;

    /// <summary>Creates the results of a period from the result of every run.</summary>
    /// <param name="runs">The result of every run, in order. They are copied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="runs"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="runs"/> is empty or contains <see langword="null"/>.
    /// </exception>
    public RandomRuns(IEnumerable<TResult> runs)
    {
        ArgumentNullException.ThrowIfNull(runs);

        TResult[] copy = [.. runs];
        if (copy.Length == 0)
        {
            throw new ArgumentException("At least one run is required.", nameof(runs));
        }

        if (Array.Exists(copy, run => run is null))
        {
            throw new ArgumentException("A run is null.", nameof(runs));
        }

        _runs = copy;
    }

    /// <inheritdoc />
    public int Count => _runs.Length;

    /// <inheritdoc />
    public TResult this[int index] => _runs[index];

    /// <summary>The values one figure took across the runs.</summary>
    /// <param name="figure">
    /// Picks the figure from the result of a run, for example <c>result =&gt; result.ClosingBalance.Real</c>.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="figure"/> is <see langword="null"/>.</exception>
    public Distribution Distribution(Func<TResult, decimal> figure)
    {
        ArgumentNullException.ThrowIfNull(figure);
        return new Distribution(_runs.Select(figure));
    }

    /// <inheritdoc />
    public IEnumerator<TResult> GetEnumerator() => ((IEnumerable<TResult>)_runs).GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public bool Equals(RandomRuns<TResult>? other) =>
        other is not null && (ReferenceEquals(this, other) || _runs.SequenceEqual(other._runs));

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is RandomRuns<TResult> other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var run in _runs)
        {
            hash.Add(run);
        }

        return hash.ToHashCode();
    }
}
