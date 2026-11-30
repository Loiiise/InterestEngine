namespace InterestEngine.Runner;

/// <summary>Where the rates history suggests start: the inflation of the Netherlands over all its years.</summary>
internal static class HistoryDefaults
{
    /// <summary>What the Dutch history suggests for inflation, worked out once.</summary>
    private static readonly Lazy<RateSuggestion> DutchInflation = new(() =>
        RateSuggestions.Inflation(new HistoryChoice())
            ?? throw new InvalidOperationException("The Dutch inflation history suggests nothing."));

    /// <summary>The shared inflation: what the Dutch history of every year suggests, as a setting of its own.</summary>
    public static RateSetting Inflation() => DutchInflation.Value.ToSetting();
}
