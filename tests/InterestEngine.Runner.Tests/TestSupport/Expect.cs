namespace InterestEngine.Runner.Tests.TestSupport;

/// <summary>Assertions the tests share.</summary>
internal static class Expect
{
    /// <summary>Asserts that the action throws an <see cref="ArgumentException"/> or one derived from it.</summary>
    public static void Rejects(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException)
        {
            return;
        }

        throw new ShouldAssertException("Expected the engine or its options to reject the settings, but nothing was thrown.");
    }

    /// <summary>The percentiles a page shows, worked out straight from the library's distribution.</summary>
    public static Percentiles PercentilesOf(Distribution distribution) =>
        new(
            distribution.Percentile(10m),
            distribution.Percentile(25m),
            distribution.Percentile(50m),
            distribution.Percentile(75m),
            distribution.Percentile(90m));

    /// <summary>The percentiles of an amount across the random runs of one period, straight from the library.</summary>
    public static AmountPercentiles PercentilesOf<TResult>(RandomRuns<TResult> runs, Func<TResult, Amount> figure)
        where TResult : PeriodResult =>
        new(
            PercentilesOf(runs.Distribution(run => figure(run).Nominal)),
            PercentilesOf(runs.Distribution(run => figure(run).Real)));

    /// <summary>The percentiles of a single value.</summary>
    public static Percentiles Single(decimal value) => new(value, value, value, value, value);

    /// <summary>The percentiles of a single amount.</summary>
    public static AmountPercentiles Single(Amount amount) => new(Single(amount.Nominal), Single(amount.Real));
}

/// <summary>One case of a theory about checks: a change to valid settings, and the issue it must give.</summary>
public sealed record CheckCase<TSettings>(string Name, Action<TSettings> Change, SettingsIssue Issue)
{
    public override string ToString() => Name;
}

/// <summary>One case of a theory about the engine's rules: a change to valid settings that the engine rejects.</summary>
public sealed record RuleCase<TSettings>(string Name, Action<TSettings> Change)
{
    public override string ToString() => Name;
}
