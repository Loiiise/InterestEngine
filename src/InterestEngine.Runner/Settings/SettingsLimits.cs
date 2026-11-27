namespace InterestEngine.Runner;

/// <summary>
/// The limits a page checks beyond the engines' own rules, to catch typing errors before a calculation starts.
/// </summary>
public static class SettingsLimits
{
    /// <summary>The earliest start year, state pension year or income year a page accepts.</summary>
    public const int FirstYear = 1900;

    /// <summary>The latest start year, state pension year or income year a page accepts.</summary>
    public const int LastYear = 2200;

    /// <summary>The most years a calculation, a saving or a payout period may take.</summary>
    public const int MaximumYears = 100;

    /// <summary>The longest term of a mortgage or one of its loan parts, in years.</summary>
    public const int MaximumMortgageYears = 50;
}
