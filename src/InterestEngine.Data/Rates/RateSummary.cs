using InterestEngine.Core;

namespace InterestEngine.Data.Rates;

/// <summary>
/// What a span of years of a <see cref="RateSeries"/> says: its average, its spread, its percentiles, and the range an
/// engine can take for it (<see cref="SuggestedRange"/>). Made by <see cref="RateSeries.Summarize"/>.
/// </summary>
public sealed record RateSummary
{
    /// <summary>The first year with a rate in the span: what the figures actually start with.</summary>
    public required int FromYear { get; init; }

    /// <summary>The last year with a rate in the span.</summary>
    public required int ToYear { get; init; }

    /// <summary>The number of years with a rate in the span; a gap isn't counted.</summary>
    public required int Count { get; init; }

    /// <summary>The arithmetic mean of the yearly rates.</summary>
    public required decimal Average { get; init; }

    /// <summary>
    /// The yearly rate that compounds to the same as the years did together: (Π(1 + rate))^(1/<see cref="Count"/>) − 1.
    /// For inflation, the yearly rise in prices over the whole span.
    /// </summary>
    public required decimal Compounded { get; init; }

    /// <summary>The standard deviation of the yearly rates, of a sample (divided by <see cref="Count"/> − 1).</summary>
    public required decimal StandardDeviation { get; init; }

    /// <summary>The lowest yearly rate.</summary>
    public required decimal Lowest { get; init; }

    /// <summary>The highest yearly rate.</summary>
    public required decimal Highest { get; init; }

    /// <summary>The 10th percentile of the yearly rates, as <see cref="Distribution.Percentile"/> works it out.</summary>
    public required decimal Percentile10 { get; init; }

    /// <summary>The median of the yearly rates.</summary>
    public required decimal Median { get; init; }

    /// <summary>The 90th percentile of the yearly rates.</summary>
    public required decimal Percentile90 { get; init; }

    /// <summary>
    /// The range an engine can take for the rate: the range whose middle 80 % is the middle 80 % of history. An engine
    /// reads a range as every value in it equally likely, every year, so its 10th and 90th percentiles are
    /// <see cref="Percentile10"/> and <see cref="Percentile90"/>: from P10 − (P90 − P10) / 8 to P90 + (P90 − P10) / 8. A
    /// single crisis year doesn't stretch it, as it would stretch a range of the same average and spread.
    /// </summary>
    public required Rate SuggestedRange { get; init; }
}
