namespace InterestEngine.Core.Tests;

public class InflationTests
{
    [Fact]
    public void Inflation_for_the_whole_set_deflates_every_period()
    {
        var results = Engines.Standard(0.05m, inflationRate: 0.02m).CalculatePeriods(1_000m, 2);

        var first = results[0];
        first.InflationRate.ShouldBe(0.02m);
        first.PriceIndex.ShouldBe(1.02m);
        first.RealInterestRate.ShouldBe(1.05m / 1.02m - 1m);
        first.OpeningBalance.ShouldBe(new Amount(1_000m, 1_000m));
        first.Interest.ShouldBe(new Amount(50m, 50m / 1.02m));
        first.ClosingBalance.ShouldBe(new Amount(1_050m, 1_050m / 1.02m));

        var second = results[1];
        second.PriceIndex.ShouldBe(1.0404m);
        second.OpeningBalance.ShouldBe(new Amount(1_050m, 1_050m / 1.02m));
        second.Interest.ShouldBe(new Amount(52.5m, 52.5m / 1.0404m));
        second.ClosingBalance.ShouldBe(new Amount(1_102.5m, 1_102.5m / 1.0404m));
        second.TotalInterest.ShouldBe(new Amount(102.5m, 50m / 1.02m + 52.5m / 1.0404m));
    }

    [Fact]
    public void Inflation_can_differ_per_period()
    {
        var simulation = Engines.Standard(0m).StartSimulation(1_000m);

        var first = simulation.Next(new PeriodInput { InflationRate = Rate.Fixed(0.02m) });
        var second = simulation.Next(new PeriodInput { InflationRate = Rate.Fixed(0.03m) });
        var third = simulation.Next();

        first.PriceIndex.ShouldBe(1.02m);
        second.PriceIndex.ShouldBe(1.0506m);
        third.InflationRate.ShouldBe(0m);
        third.PriceIndex.ShouldBe(1.0506m);
        third.ClosingBalance.ShouldBe(new Amount(1_000m, 1_000m / 1.0506m));
    }

    [Fact]
    public void Inflation_per_period_overrides_the_inflation_for_the_whole_set()
    {
        var results = Engines.Standard(0m, inflationRate: 0.02m).CalculatePeriods(1_000m,
        [
            new PeriodInput(),
            new PeriodInput { InflationRate = Rate.Fixed(0.1m) },
            new PeriodInput(),
        ]);

        results.Select(r => r.InflationRate).ShouldBe([0.02m, 0.1m, 0.02m]);
        results.Select(r => r.PriceIndex).ShouldBe([1.02m, 1.122m, 1.14444m]);
    }

    [Fact]
    public void Deflation_raises_the_real_value()
    {
        var result = Engines.Standard(0m, inflationRate: -0.02m).CalculateFinal(1_000m, 1);

        result.PriceIndex.ShouldBe(0.98m);
        result.ClosingBalance.ShouldBe(new Amount(1_000m, 1_000m / 0.98m));
        result.ClosingBalance.Real.ShouldBeGreaterThan(result.ClosingBalance.Nominal);
    }

    [Fact]
    public void The_real_interest_rate_follows_the_Fisher_equation_rather_than_the_approximation()
    {
        var result = Engines.Standard(0.1m, inflationRate: 0.05m).CalculateFinal(1_000m, 1);

        result.RealInterestRate.ShouldBe(1.1m / 1.05m - 1m);
        result.RealInterestRate.ShouldNotBe(0.05m);
    }

    [Fact]
    public void Interest_below_inflation_loses_purchasing_power()
    {
        var result = Engines.Standard(0.01m, inflationRate: 0.03m).CalculateFinal(1_000m, 10);

        result.ClosingBalance.Nominal.ShouldBeGreaterThan(1_000m);
        result.ClosingBalance.Real.ShouldBeLessThan(1_000m);
        result.RealInterestRate.ShouldBeLessThan(0m);
    }
}
