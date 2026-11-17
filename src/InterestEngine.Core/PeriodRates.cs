namespace InterestEngine.Core;

/// <summary>The rates that apply in one period, as picked by an <see cref="IRatePath"/>.</summary>
/// <param name="InterestRate">The interest rate per period.</param>
/// <param name="InflationRate">The inflation per period.</param>
public readonly record struct PeriodRates(decimal InterestRate, decimal InflationRate);
