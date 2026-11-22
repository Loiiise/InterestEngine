namespace InterestEngine.Core;

/// <summary>The configuration of an interest engine.</summary>
public sealed record InterestEngineOptions
{
    /// <summary>
    /// The length of one period. Both rates are expressed per period, unless an <see cref="AnnualRateSelector"/>
    /// converts annual ones.
    /// </summary>
    public required Period Period { get; init; }

    /// <summary>
    /// The interest rate per period (or per year, with an <see cref="AnnualRateSelector"/>), unless a
    /// <see cref="PeriodInput"/> overrides it.
    /// </summary>
    public required Rate InterestRate { get; init; }

    /// <summary>
    /// The inflation per period (or per year, with an <see cref="AnnualRateSelector"/>) for every period, unless a
    /// <see cref="PeriodInput"/> overrides it. <see langword="null"/> means 0 %.
    /// </summary>
    public Rate? InflationRate { get; init; }

    /// <summary>The currency of every amount the engine takes and returns. <see cref="Currency.EUR"/> unless set.</summary>
    public Currency Currency { get; init; } = Currency.EUR;
}
