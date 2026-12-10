using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// What a calculation gives a page, for any engine: the paths of the scenarios in full, one random run as an example,
/// and the percentile bands of the figures the engine's report records.
/// </summary>
/// <typeparam name="TResult">The engine's result of one period.</typeparam>
/// <remarks>
/// With fixed rates there is one path, <see cref="Average"/>, and every band is that path's value. With a range there are
/// the three scenarios, calculated in full, and, when the settings include them, the random runs, calculated one at a
/// time: the same runs as the library's scenario calculator with the same seed. Without random runs every band is the
/// average scenario's value, and the range is the one between <see cref="Minimum"/> and <see cref="Maximum"/>.
/// </remarks>
public sealed class ScenarioReport<TResult>
    where TResult : PeriodResult
{
    /// <summary>Whether any rate was a range, so there are scenarios.</summary>
    public bool HasRanges { get; internal init; }

    /// <summary>
    /// Whether the bands come from random runs. Without them, every band is the average scenario's value (with fixed rates
    /// the one path's).
    /// </summary>
    public bool HasRandomRuns => Runs > 0;

    /// <summary>The number of random runs; 0 with fixed rates, and without random runs.</summary>
    public int Runs { get; internal init; }

    /// <summary>The seed of the random runs.</summary>
    public int Seed { get; internal init; }

    /// <summary>Every period of the average scenario: every rate in the middle of its range. With fixed rates, the one path.</summary>
    public IReadOnlyList<TResult> Average { get; internal init; } = [];

    /// <summary>Every period of the minimum scenario; <see langword="null"/> with fixed rates.</summary>
    public IReadOnlyList<TResult>? Minimum { get; internal init; }

    /// <summary>Every period of the maximum scenario; <see langword="null"/> with fixed rates.</summary>
    public IReadOnlyList<TResult>? Maximum { get; internal init; }

    /// <summary>
    /// Every period of the first random run, one possible path to show; <see langword="null"/> with fixed rates, and
    /// without random runs.
    /// </summary>
    public IReadOnlyList<TResult>? ExampleRun { get; internal init; }

    /// <summary>
    /// The period numbers at which the bands are recorded: every period for a yearly engine and for monthly calculations
    /// of ten years or less, and every year end otherwise. The last period is always one of them.
    /// </summary>
    public IReadOnlyList<int> RecordedPeriods { get; internal init; } = [];

    /// <summary>
    /// The bands the percentiles hold, from the narrowest to the widest: the standard ones (<see cref="Band.Standard"/>) and
    /// those asked for in <see cref="RunnerOptions.Bands"/>.
    /// </summary>
    public IReadOnlyList<Band> MeasuredBands { get; internal init; } = Band.Standard;

    /// <summary>The bands of every recorded figure, by name, one per recorded period. The runner fills it.</summary>
    internal IReadOnlyDictionary<string, IReadOnlyList<AmountPercentiles>> BandsByFigure { get; init; } =
        new Dictionary<string, IReadOnlyList<AmountPercentiles>>();

    /// <summary>
    /// The percentiles of a figure at every recorded period, in the order of <see cref="RecordedPeriods"/>: over the random
    /// runs, or all five the average scenario's value without them.
    /// </summary>
    /// <param name="figure">One of the figures the engine's report records.</param>
    /// <exception cref="ArgumentNullException"><paramref name="figure"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException">The figure isn't recorded.</exception>
    public IReadOnlyList<AmountPercentiles> Bands(Figure<TResult> figure)
    {
        ArgumentNullException.ThrowIfNull(figure);
        return BandsByFigure.TryGetValue(figure.Name, out var bands)
            ? bands
            : throw new KeyNotFoundException($"The report doesn't record the figure '{figure.Name}'.");
    }

    /// <summary>The percentiles of a figure at the last period.</summary>
    /// <param name="figure">One of the figures the engine's report records.</param>
    /// <exception cref="ArgumentNullException"><paramref name="figure"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException">The figure isn't recorded.</exception>
    public AmountPercentiles AtEnd(Figure<TResult> figure) => Bands(figure)[^1];

    /// <summary>The percentiles of a figure at a recorded period; <see langword="null"/> when that period isn't recorded.</summary>
    internal AmountPercentiles? At(Figure<TResult> figure, int period)
    {
        for (var index = 0; index < RecordedPeriods.Count; index++)
        {
            if (RecordedPeriods[index] == period)
            {
                return Bands(figure)[index];
            }
        }

        return null;
    }

    /// <summary>
    /// The rows of a yearly table: a monthly path summarized per year (<see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/>
    /// on every 12 months, the last year possibly shorter), and a yearly path as it is.
    /// </summary>
    /// <param name="path">One of the paths of the report.</param>
    /// <param name="period">The period of the engine's results.</param>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<TResult> Yearly(IReadOnlyList<TResult> path, Period period)
    {
        ArgumentNullException.ThrowIfNull(path);
        var perYear = period.PeriodsPerYear();
        return perYear == 1 ? path : [.. path.Chunk(perYear).Select(year => year.Summarize())];
    }
}
