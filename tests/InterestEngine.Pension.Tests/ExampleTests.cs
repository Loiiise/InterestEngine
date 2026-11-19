namespace InterestEngine.Pension.Tests;

// The example of the design, yearly: 2,400 a year for 30 years at 6 % a year with 2 % inflation a year, then paid out
// over 20 years, to the cent.
public class ExampleTests
{
    private const decimal HalfACent = 0.005m;

    [Fact]
    public void Saving_2_400_a_year_for_30_years_at_6_percent_pays_out_for_20_years()
    {
        var results = Pensions.Calculator(
                0.06m,
                accumulationYears: 30,
                payoutYears: 20,
                contribution: 2_400m,
                annualInflationRate: 0.02m)
            .CalculatePeriods(0m, 50);

        var pensionDate = results[29];
        pensionDate.ClosingBalance.Nominal.ShouldBe(201_124.03m, HalfACent);
        pensionDate.ClosingBalance.Real.ShouldBe(111_034.72m, HalfACent);
        results[30].Payout.Nominal.ShouldBe(17_534.91m, HalfACent);
        results[30].Payout.Real.ShouldBe(9_490.70m, HalfACent);
        results[^1].Payout.Nominal.ShouldBe(17_534.91m, HalfACent);
        results[^1].Payout.Real.ShouldBe(6_514.71m, HalfACent);
        results[^1].TotalContributions.Nominal.ShouldBe(72_000m);
        results[^1].TotalContributions.Real.ShouldBe(54_826.52m, HalfACent);
        results[^1].TotalPayouts.Nominal.ShouldBe(350_698.18m, HalfACent);
        results[^1].TotalPayouts.Real.ShouldBe(158_290.26m, HalfACent);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }
}
