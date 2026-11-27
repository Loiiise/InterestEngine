namespace InterestEngine.Runner;

/// <summary>How far a calculation is: reported after every random run.</summary>
/// <typeparam name="TReport">The engine's report.</typeparam>
/// <param name="RunsDone">The random runs calculated so far.</param>
/// <param name="TotalRuns">All the random runs.</param>
/// <param name="Elapsed">The time since the calculation started.</param>
/// <param name="Provisional">
/// A report of the runs done so far, when <see cref="RunnerOptions.ProvisionalInterval"/> has passed since the last one;
/// <see langword="null"/> otherwise. Its runs are the first runs of the final report, so it only sharpens.
/// </param>
public sealed record RunProgress<TReport>(int RunsDone, int TotalRuns, TimeSpan Elapsed, TReport? Provisional)
    where TReport : class
{
    /// <summary>The share of the runs done, from 0 to 1.</summary>
    public double Fraction => TotalRuns == 0 ? 1d : (double)RunsDone / TotalRuns;

    /// <summary>The time still to go, from the pace so far; <see langword="null"/> before the first run.</summary>
    public TimeSpan? Remaining => RunsDone == 0 ? null : Elapsed * ((double)(TotalRuns - RunsDone) / RunsDone);
}
