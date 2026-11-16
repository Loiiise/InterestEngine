namespace InterestEngine.Core.Tests;

// Known values that can be checked by hand; decimal arithmetic keeps them exact.
public class CalculationTests
{
    [Fact]
    public void CalculatePeriods_compounds_the_interest_every_period()
    {
        var results = Engines.Standard(0.05m).CalculatePeriods(1_000m, 3);

        results.Select(r => r.PeriodNumber).ShouldBe([1, 2, 3]);
        results.Select(r => r.InterestRate).ShouldBe([0.05m, 0.05m, 0.05m]);
        results.Select(r => r.OpeningBalance.Nominal).ShouldBe([1_000m, 1_050m, 1_102.5m]);
        results.Select(r => r.Adjustment.Nominal).ShouldBe([0m, 0m, 0m]);
        results.Select(r => r.Interest.Nominal).ShouldBe([50m, 52.5m, 55.125m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_050m, 1_102.5m, 1_157.625m]);
        results.Select(r => r.TotalAdjustments.Nominal).ShouldBe([0m, 0m, 0m]);
        results.Select(r => r.TotalInterest.Nominal).ShouldBe([50m, 102.5m, 157.625m]);
    }

    [Fact]
    public void CalculateFinal_returns_the_last_period()
    {
        var result = Engines.Standard(0.05m).CalculateFinal(1_000m, 3);

        result.PeriodNumber.ShouldBe(3);
        result.ClosingBalance.Nominal.ShouldBe(1_157.625m);
        result.TotalInterest.Nominal.ShouldBe(157.625m);
    }

    [Fact]
    public void A_monthly_rate_compounds_every_month()
    {
        var results = Engines.Standard(0.01m, period: Period.Month).CalculatePeriods(200m, 2);

        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([202m, 204.02m]);
    }

    [Fact]
    public void A_negative_interest_rate_shrinks_the_balance()
    {
        var results = Engines.Standard(-0.1m).CalculatePeriods(1_000m, 2);

        results.Select(r => r.Interest.Nominal).ShouldBe([-100m, -90m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([900m, 810m]);
    }

    [Fact]
    public void A_negative_balance_grows_into_more_debt()
    {
        var results = Engines.Standard(0.05m).CalculatePeriods(-1_000m, 2);

        results.Select(r => r.Interest.Nominal).ShouldBe([-50m, -52.5m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([-1_050m, -1_102.5m]);
    }

    [Fact]
    public void Zero_interest_keeps_the_balance()
    {
        var results = Engines.Standard(0m).CalculatePeriods(1_000m, 2);

        results.Select(r => r.Interest.Nominal).ShouldBe([0m, 0m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_000m, 1_000m]);
    }

    [Fact]
    public void A_zero_balance_stays_zero() =>
        Engines.Standard(0.05m).CalculateFinal(0m, 10).ClosingBalance.ShouldBe(new Amount(0m, 0m));

    [Fact]
    public void Without_inflation_real_values_equal_nominal_values()
    {
        var results = Engines.Standard(0.05m).CalculatePeriods(1_000m, 5);

        foreach (var result in results)
        {
            result.InflationRate.ShouldBe(0m);
            result.PriceIndex.ShouldBe(1m);
            result.RealInterestRate.ShouldBe(result.InterestRate);
            result.OpeningBalance.Real.ShouldBe(result.OpeningBalance.Nominal);
            result.Adjustment.Real.ShouldBe(result.Adjustment.Nominal);
            result.Interest.Real.ShouldBe(result.Interest.Nominal);
            result.ClosingBalance.Real.ShouldBe(result.ClosingBalance.Nominal);
            result.TotalAdjustments.Real.ShouldBe(result.TotalAdjustments.Nominal);
            result.TotalInterest.Real.ShouldBe(result.TotalInterest.Nominal);
        }
    }

    [Fact]
    public void The_engine_can_be_reused()
    {
        var engine = Engines.Standard(0.05m);

        engine.CalculatePeriods(1_000m, 4).ShouldBe(engine.CalculatePeriods(1_000m, 4));
    }
}
