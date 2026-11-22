namespace InterestEngine.Core.Tests;

// A result covers one period, unless it is a summary of several: then PeriodNumber is the last period it covers,
// PeriodCount the number of periods and FirstPeriodNumber the first.
public class PeriodCountTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    [Fact]
    public void A_result_covers_one_period_unless_set()
    {
        var result = TestResults.Create(periodNumber: 7, balance: 100m);

        result.PeriodCount.ShouldBe(1);
        result.FirstPeriodNumber.ShouldBe(7);
    }

    [Fact]
    public void The_first_period_counts_back_from_the_last()
    {
        var result = TestResults.Create(periodNumber: 24, balance: 100m) with { PeriodCount = 12 };

        result.FirstPeriodNumber.ShouldBe(13);
    }

    [Theory]
    [MemberData(nameof(Periods))]
    public void Every_engine_reports_one_period_per_result(Period period)
    {
        foreach (var result in Engines.Standard(0.05m, 0.02m, period).CalculatePeriods(1_000m, 30))
        {
            result.PeriodCount.ShouldBe(1);
            result.FirstPeriodNumber.ShouldBe(result.PeriodNumber);
        }
    }

    [Fact]
    public void Results_that_cover_different_numbers_of_periods_differ()
    {
        var result = TestResults.Create(periodNumber: 12, balance: 100m);

        (result with { PeriodCount = 12 }).ShouldNotBe(result);
    }
}
