using InterestEngine.Core;
using InterestEngine.Runner;

namespace InterestEngine.Web.Pages.Engines;

/// <summary>How the outcomes of a calculation spread, which decides how a page draws and words them.</summary>
public enum SpreadKind
{
    /// <summary>Fixed rates: one outcome.</summary>
    None,

    /// <summary>
    /// A range without random futures: the expected case (every rate in the middle of its range), between the worst and
    /// the best case (every rate at an edge, every period).
    /// </summary>
    Cases,

    /// <summary>A range with random futures: the most likely outcome, in the likely range and the wide range.</summary>
    Futures,
}

/// <summary>One figure at one moment, as a page shows it: the value it leads with, and the range around it.</summary>
/// <param name="Mid">The most likely value across the futures, the expected case, or the one outcome.</param>
/// <param name="Low">The low end: P10 across the futures, or the lower of the worst and best case.</param>
/// <param name="High">The high end: P90 across the futures, or the higher of the worst and best case.</param>
/// <param name="LikelyLow">P25 across the futures; <see langword="null"/> without them.</param>
/// <param name="LikelyHigh">P75 across the futures; <see langword="null"/> without them.</param>
public readonly record struct Spread(decimal Mid, decimal Low, decimal High, decimal? LikelyLow = null, decimal? LikelyHigh = null)
{
    /// <summary>A single value, without a range.</summary>
    public static Spread Single(decimal value) => new(value, value, value);

    /// <summary>The expected case between two others, whichever of them is lower.</summary>
    public static Spread Between(decimal mid, decimal one, decimal other) => new(mid, Math.Min(one, other), Math.Max(one, other));

    /// <summary>The percentiles across the futures.</summary>
    public static Spread Of(Percentiles percentiles) =>
        new(percentiles.Median, percentiles.P10, percentiles.P90, percentiles.P25, percentiles.P75);
}

/// <summary>Picks a figure's spread from a scenario report, whatever kind of spread it has.</summary>
public static class Spreads
{
    /// <summary>The kind of spread of a report.</summary>
    public static SpreadKind KindOf<TResult>(ScenarioReport<TResult> scenarios)
        where TResult : PeriodResult =>
        !scenarios.HasRanges ? SpreadKind.None
        : scenarios.HasRandomRuns ? SpreadKind.Futures
        : SpreadKind.Cases;

    /// <summary>A figure's spread at every recorded period, nominal or real, with a starting value in front when given.</summary>
    public static IReadOnlyList<Spread> Of<TResult>(ScenarioReport<TResult> scenarios, Figure<TResult> figure, bool real, decimal? start = null)
        where TResult : PeriodResult
    {
        var bands = scenarios.Bands(figure);
        var points = scenarios.RecordedPeriods.Select((period, index) => At(scenarios, figure, bands[index], period, real));
        return start is { } first ? [Spread.Single(first), .. points] : [.. points];
    }

    /// <summary>A figure's spread at the last period.</summary>
    public static Spread AtEnd<TResult>(ScenarioReport<TResult> scenarios, Figure<TResult> figure, bool real)
        where TResult : PeriodResult =>
        At(scenarios, figure, scenarios.RecordedPeriods[^1], real);

    /// <summary>A figure's spread at a recorded period.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The period isn't recorded.</exception>
    public static Spread At<TResult>(ScenarioReport<TResult> scenarios, Figure<TResult> figure, int period, bool real)
        where TResult : PeriodResult
    {
        for (var index = 0; index < scenarios.RecordedPeriods.Count; index++)
        {
            if (scenarios.RecordedPeriods[index] == period)
            {
                return At(scenarios, figure, scenarios.Bands(figure)[index], period, real);
            }
        }

        throw new ArgumentOutOfRangeException(nameof(period), period, "The period isn't recorded.");
    }

    /// <summary>A value along the worst and best case, such as a sum over each path, around the expected value.</summary>
    public static Spread OfCases<TResult>(ScenarioReport<TResult> scenarios, decimal expected, Func<IReadOnlyList<TResult>, decimal> value)
        where TResult : PeriodResult =>
        scenarios is { Minimum: { } minimum, Maximum: { } maximum }
            ? Spread.Between(expected, value(minimum), value(maximum))
            : Spread.Single(expected);

    private static Spread At<TResult>(ScenarioReport<TResult> scenarios, Figure<TResult> figure, AmountPercentiles band, int period, bool real)
        where TResult : PeriodResult
    {
        var percentiles = Paths.Pick(band, real);
        if (scenarios.HasRandomRuns)
        {
            return Spread.Of(percentiles);
        }

        // Without random futures the band is the expected case, and the range runs between the worst and the best case.
        return scenarios is { Minimum: { } minimum, Maximum: { } maximum }
            ? Spread.Between(percentiles.Median, Paths.Pick(figure.Value(minimum[period - 1]), real), Paths.Pick(figure.Value(maximum[period - 1]), real))
            : Spread.Single(percentiles.Median);
    }
}
