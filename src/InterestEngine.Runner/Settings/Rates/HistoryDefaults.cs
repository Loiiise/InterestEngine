namespace InterestEngine.Runner;

/// <summary>Where the rates history suggests start: the inflation of the Netherlands over all its years.</summary>
internal static class HistoryDefaults
{
    /// <summary>The shared inflation: what the Dutch history of every year suggests.</summary>
    public static RateSetting Inflation() => new() { Minimum = 0.01m, Maximum = 0.03m }; // stub: the old default until implemented
}
