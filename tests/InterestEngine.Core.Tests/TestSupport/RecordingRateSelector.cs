namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>
/// A test-only rate selector that records every path it starts and every pair of rates a path is asked for. Its paths
/// pick the lowest interest rate and the highest inflation, like <see cref="Scenario.Minimum"/>.
/// </summary>
internal sealed class RecordingRateSelector : IRateSelector
{
    /// <summary>The period of every path started, in order.</summary>
    public List<Period> StartedPaths { get; } = [];

    /// <summary>Every request for the rates of a period: the number of the path (from 1) and the rates it was given.</summary>
    public List<(int Path, Rate InterestRate, Rate InflationRate)> Requests { get; } = [];

    public IRatePath StartPath(Period period)
    {
        StartedPaths.Add(period);
        return new Path(this, StartedPaths.Count);
    }

    private sealed class Path(RecordingRateSelector selector, int number) : IRatePath
    {
        public PeriodRates Next(Rate interestRate, Rate inflationRate)
        {
            selector.Requests.Add((number, interestRate, inflationRate));
            return new PeriodRates(interestRate.Minimum, inflationRate.Maximum);
        }
    }
}
