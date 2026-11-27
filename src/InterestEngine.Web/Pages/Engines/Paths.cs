using InterestEngine.Core;
using InterestEngine.Runner;

namespace InterestEngine.Web.Pages.Engines;

/// <summary>Which path of a calculation a table shows.</summary>
public enum PathChoice
{
    /// <summary>The middle of every range, every year: the average scenario.</summary>
    Typical,

    /// <summary>The percentiles across the futures, period by period.</summary>
    Spread,

    /// <summary>Every rate at its minimum, every year.</summary>
    Worst,

    /// <summary>Every rate at its maximum, every year.</summary>
    Best,

    /// <summary>The first random future.</summary>
    Random,
}

/// <summary>Picks the series a page draws from a scenario report.</summary>
public static class Paths
{
    /// <summary>The path of a choice; the typical one for a choice that has none, such as with fixed rates.</summary>
    public static IReadOnlyList<TResult> Of<TResult>(ScenarioReport<TResult> scenarios, PathChoice choice)
        where TResult : PeriodResult => choice switch
        {
            PathChoice.Worst when scenarios.Minimum is { } minimum => minimum,
            PathChoice.Best when scenarios.Maximum is { } maximum => maximum,
            PathChoice.Random when scenarios.ExampleRun is { } example => example,
            _ => scenarios.Average,
        };

    /// <summary>One percentile of a figure's bands, nominal or real, with the starting value in front.</summary>
    public static IReadOnlyList<decimal> Band(IReadOnlyList<AmountPercentiles> bands, bool real, Func<Percentiles, decimal> pick, decimal? start = null)
    {
        var values = bands.Select(band => pick(real ? band.Real : band.Nominal));
        return start is { } first ? [first, .. values] : [.. values];
    }

    /// <summary>An amount, nominal or real.</summary>
    public static decimal Pick(Amount amount, bool real) => real ? amount.Real : amount.Nominal;

    /// <summary>A figure's percentiles, nominal or real.</summary>
    public static Percentiles Pick(AmountPercentiles percentiles, bool real) => real ? percentiles.Real : percentiles.Nominal;

    /// <summary>The calendar year a period ends in.</summary>
    public static int YearOf(int startYear, int period, Period periodKind) => startYear + ((period - 1) / periodKind.PeriodsPerYear());
}
