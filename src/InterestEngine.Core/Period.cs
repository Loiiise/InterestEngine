namespace InterestEngine.Core;

/// <summary>
/// The length of one calculation period. Interest and inflation rates are expressed per period; an
/// <see cref="AnnualRateSelector"/> converts annual ones.
/// </summary>
public enum Period
{
    /// <summary>One year.</summary>
    Year,

    /// <summary>One month.</summary>
    Month,
}
