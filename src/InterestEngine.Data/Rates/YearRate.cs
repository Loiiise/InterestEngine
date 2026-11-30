namespace InterestEngine.Data.Rates;

/// <summary>The rate of one calendar year.</summary>
/// <param name="Year">The calendar year.</param>
/// <param name="Rate">The rate over the year, as a fraction: 0.023 is 2.3 %.</param>
public sealed record YearRate(int Year, decimal Rate);
