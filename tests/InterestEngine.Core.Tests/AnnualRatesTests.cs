namespace InterestEngine.Core.Tests;

// Effective rates are checked by compounding twelve months back with DecimalMath.Pow, not by taking roots again.
public class AnnualRatesTests
{
    /// <summary>1.01^12 - 1: the effective annual rate of exactly 1 % a month.</summary>
    private const decimal OnePercentAMonth = 0.126825030131969720661201m;

    private static readonly decimal[] AnnualRateValues =
        [-0.5m, -0.03m, 0m, 0.0001m, 0.035m, 0.06m, OnePercentAMonth, 0.25m, 1m, 9m];

    public static TheoryData<decimal> Rates => [.. AnnualRateValues];

    public static TheoryData<decimal> NonZeroRates => [.. AnnualRateValues.Where(rate => rate != 0m)];

    public static TheoryData<decimal, AnnualRateConvention> YearlyRuns =>
        Grid.Of(AnnualRateValues, Enum.GetValues<AnnualRateConvention>());

    public static TheoryData<AnnualRateConvention> Conventions => [.. Enum.GetValues<AnnualRateConvention>()];

    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    public static TheoryData<decimal, Period, AnnualRateConvention> RatesOfMinus100PercentOrLower => Grid.Of(
        [-1m, -1.5m],
        Enum.GetValues<Period>(),
        Enum.GetValues<AnnualRateConvention>());

    [Theory]
    [MemberData(nameof(YearlyRuns))]
    public void A_year_keeps_the_annual_rate(decimal annualRate, AnnualRateConvention convention) =>
        AnnualRates.ToPeriodRate(annualRate, Period.Year, convention).ShouldBe(annualRate);

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_nominal_annual_rate_is_split_evenly_over_the_months(decimal annualRate) =>
        AnnualRates.ToPeriodRate(annualRate, Period.Month, AnnualRateConvention.Nominal).ShouldBe(annualRate / 12m);

    [Theory]
    [MemberData(nameof(Rates))]
    public void Twelve_months_at_the_effective_monthly_rate_give_the_annual_rate(decimal annualRate)
    {
        var monthlyRate = AnnualRates.ToPeriodRate(annualRate, Period.Month, AnnualRateConvention.Effective);

        // Far tighter than a root taken in double precision could reach.
        DecimalMath.Pow(1m + monthlyRate, 12).ShouldBe(1m + annualRate, (1m + annualRate) * 1e-24m);
    }

    [Fact]
    public void One_percent_a_month_is_an_effective_annual_rate_of_12_68_percent() =>
        AnnualRates.ToPeriodRate(OnePercentAMonth, Period.Month, AnnualRateConvention.Effective)
            .ShouldBe(0.01m, 1e-25m);

    [Theory]
    [MemberData(nameof(NonZeroRates))]
    public void An_effective_monthly_rate_is_below_the_nominal_one(decimal annualRate) =>
        AnnualRates.ToPeriodRate(annualRate, Period.Month, AnnualRateConvention.Effective)
            .ShouldBeLessThan(AnnualRates.ToPeriodRate(annualRate, Period.Month, AnnualRateConvention.Nominal));

    [Theory]
    [MemberData(nameof(Conventions))]
    public void Zero_stays_zero(AnnualRateConvention convention) =>
        AnnualRates.ToPeriodRate(0m, Period.Month, convention).ShouldBe(0m);

    [Fact]
    public void A_higher_annual_rate_gives_a_higher_effective_monthly_rate()
    {
        var monthlyRates = AnnualRateValues
            .Select(rate => AnnualRates.ToPeriodRate(rate, Period.Month, AnnualRateConvention.Effective))
            .ToList();

        for (var index = 1; index < monthlyRates.Count; index++)
        {
            monthlyRates[index].ShouldBeGreaterThan(monthlyRates[index - 1]);
        }
    }

    [Theory]
    [MemberData(nameof(RatesOfMinus100PercentOrLower))]
    public void Rejects_an_annual_rate_of_minus_100_percent_or_lower(
        decimal annualRate,
        Period period,
        AnnualRateConvention convention) =>
        Should.Throw<ArgumentOutOfRangeException>(() => AnnualRates.ToPeriodRate(annualRate, period, convention));

    [Fact]
    public void Rejects_an_undefined_period() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            AnnualRates.ToPeriodRate(0.05m, (Period)42, AnnualRateConvention.Effective));

    [Theory]
    [MemberData(nameof(Periods))]
    public void Rejects_an_undefined_convention(Period period) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            AnnualRates.ToPeriodRate(0.05m, period, (AnnualRateConvention)42));
}
