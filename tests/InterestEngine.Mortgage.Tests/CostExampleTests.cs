namespace InterestEngine.Mortgage.Tests;

// The example of the design: 300,000 at 4 % a year for 30 years, with 2 % inflation a year, to the cent.
public class CostExampleTests
{
    private const decimal HalfACent = 0.005m;

    public static TheoryData<MortgageRepaymentType, decimal, decimal, decimal, decimal, decimal> Costs => new()
    {
        { MortgageRepaymentType.Annuity, 1_432.25m, 215_608.52m, 175_298.64m, 515_608.52m, 388_442.66m },
        { MortgageRepaymentType.Linear, 1_833.33m, 180_500.00m, 149_331.18m, 480_500.00m, 375_341.41m },
        { MortgageRepaymentType.InterestOnly, 1_000.00m, 360_000.00m, 271_212.27m, 660_000.00m, 436_833.53m },
    };

    [Theory]
    [MemberData(nameof(Costs))]
    public void A_mortgage_of_300_000_at_4_percent_for_30_years_costs(
        MortgageRepaymentType repaymentType,
        decimal firstPayment,
        decimal interest,
        decimal realInterest,
        decimal payments,
        decimal realPayments)
    {
        var results = Mortgages.Calculator(repaymentType, 0.04m, annualInflationRate: 0.02m)
            .CalculatePeriods(300_000m, 360);

        results[0].Payment.Nominal.ShouldBe(firstPayment, HalfACent);
        results[^1].TotalInterest.Nominal.ShouldBe(interest, HalfACent);
        results[^1].TotalInterest.Real.ShouldBe(realInterest, HalfACent);
        results[^1].TotalPayments.Nominal.ShouldBe(payments, HalfACent);
        results[^1].TotalPayments.Real.ShouldBe(realPayments, HalfACent);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }
}
