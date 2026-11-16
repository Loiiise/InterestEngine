namespace InterestEngine.Core;

/// <summary>The configuration of an interest engine.</summary>
public sealed record InterestEngineOptions
{
    /// <summary>The length of one period. Both rates are expressed per period.</summary>
    public required Period Period { get; init; }

    /// <summary>The interest rate per period, unless a <see cref="PeriodInput"/> overrides it.</summary>
    public required Rate InterestRate { get; init; }

    /// <summary>
    /// The inflation per period for every period, unless a <see cref="PeriodInput"/> overrides it.
    /// <see langword="null"/> means 0 %.
    /// </summary>
    public Rate? InflationRate { get; init; }
}
