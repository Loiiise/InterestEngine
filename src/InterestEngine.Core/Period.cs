namespace InterestEngine.Core;

/// <summary>
/// The length of one calculation period. Interest and inflation rates are always expressed per period.
/// </summary>
public enum Period
{
    /// <summary>One year.</summary>
    Year,

    /// <summary>One month.</summary>
    Month,
}
