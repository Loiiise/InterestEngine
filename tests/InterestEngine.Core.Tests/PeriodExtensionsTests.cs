namespace InterestEngine.Core.Tests;

public class PeriodExtensionsTests
{
    public static TheoryData<Period, int> Counts => new() { { Period.Year, 1 }, { Period.Month, 12 } };

    [Theory]
    [MemberData(nameof(Counts))]
    public void PeriodsPerYear_counts_the_periods_in_a_year(Period period, int count) =>
        period.PeriodsPerYear().ShouldBe(count);

    [Fact]
    public void Every_period_has_a_number_of_periods_per_year() =>
        Enum.GetValues<Period>().ShouldAllBe(period => period.PeriodsPerYear() >= 1);

    [Fact]
    public void Rejects_an_undefined_period() =>
        Should.Throw<ArgumentOutOfRangeException>(() => ((Period)42).PeriodsPerYear());
}
