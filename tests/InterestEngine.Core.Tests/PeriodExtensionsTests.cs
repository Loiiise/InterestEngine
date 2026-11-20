namespace InterestEngine.Core.Tests;

public class PeriodExtensionsTests
{
    public static TheoryData<Period, int> Counts => new() { { Period.Year, 1 }, { Period.Month, 12 } };

    // The period, the number of the period, and the year of the calculation it falls in.
    public static TheoryData<Period, int, int> Years => new()
    {
        { Period.Year, 1, 1 },
        { Period.Year, 2, 2 },
        { Period.Year, 30, 30 },
        { Period.Month, 1, 1 },
        { Period.Month, 12, 1 },
        { Period.Month, 13, 2 },
        { Period.Month, 24, 2 },
        { Period.Month, 25, 3 },
        { Period.Month, 360, 30 },
    };

    // The period, the number of the period, whether it is the first of its year, and whether it is the last.
    public static TheoryData<Period, int, bool, bool> YearBoundaries => new()
    {
        { Period.Year, 1, true, true },
        { Period.Year, 2, true, true },
        { Period.Month, 1, true, false },
        { Period.Month, 2, false, false },
        { Period.Month, 11, false, false },
        { Period.Month, 12, false, true },
        { Period.Month, 13, true, false },
        { Period.Month, 24, false, true },
        { Period.Month, 25, true, false },
    };

    public static TheoryData<int> PeriodNumbersBelow1 => [0, -1, int.MinValue];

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

    [Theory]
    [MemberData(nameof(Years))]
    public void YearOf_counts_the_years_from_the_first_period(Period period, int periodNumber, int year) =>
        period.YearOf(periodNumber).ShouldBe(year);

    [Theory]
    [MemberData(nameof(YearBoundaries))]
    public void A_year_starts_after_the_last_period_of_the_year_before(
        Period period,
        int periodNumber,
        bool first,
        bool last)
    {
        period.IsFirstPeriodOfYear(periodNumber).ShouldBe(first);
        period.IsLastPeriodOfYear(periodNumber).ShouldBe(last);
    }

    [Theory]
    [MemberData(nameof(PeriodNumbersBelow1))]
    public void The_year_helpers_reject_a_period_number_below_1(int periodNumber)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Period.Month.YearOf(periodNumber));
        Should.Throw<ArgumentOutOfRangeException>(() => Period.Month.IsFirstPeriodOfYear(periodNumber));
        Should.Throw<ArgumentOutOfRangeException>(() => Period.Month.IsLastPeriodOfYear(periodNumber));
    }

    [Fact]
    public void The_year_helpers_reject_an_undefined_period()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => ((Period)42).YearOf(1));
        Should.Throw<ArgumentOutOfRangeException>(() => ((Period)42).IsFirstPeriodOfYear(1));
        Should.Throw<ArgumentOutOfRangeException>(() => ((Period)42).IsLastPeriodOfYear(1));
    }
}
