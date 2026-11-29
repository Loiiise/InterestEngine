namespace InterestEngine.Mortgage.Tests;

// Mortgages under the Dutch rules of 2026, worked out by hand to the cent: €200,000 interest-only at 6 % a year with the
// interest deductible charges €12,000 of interest in the first year, and a home worth €400,000 an imputed rent of
// €1,400. Without inflation every amount stays as it is.
public class NetherlandsTaxTests
{
    [Fact]
    public void At_an_income_of_50000_the_interest_saves_4659_55_in_2026()
    {
        // 37.56 % of the €10,600 deduction, plus the 6.398 % by which the general tax credit grows as the income falls.
        var result = FirstYear(income: 50_000m);

        result.ImputedRent.Nominal.ShouldBe(1_400m);
        result.ExcessImputedRentDeduction.Nominal.ShouldBe(0m);
        result.TaxBenefit.Nominal.ShouldBe(4_659.548m);
        result.NetPayment.Nominal.ShouldBe(-3_659.548m);
    }

    [Fact]
    public void At_an_income_of_100000_the_interest_saves_37_56_percent_of_the_deduction() =>
        FirstYear(income: 100_000m).TaxBenefit.Nominal.ShouldBe(3_981.36m);

    [Fact]
    public void From_the_state_pension_age_the_interest_saves_all_of_the_income_tax_on_30000() =>
        FirstYear(income: 30_000m, statePensionYear: 2026).TaxBenefit.Nominal.ShouldBe(1_740.4348m);

    [Fact]
    public void Without_deductible_interest_the_imputed_rent_the_hillen_deduction_leaves_costs_tax_in_2026()
    {
        // 71.867 % of the €1,400 is deducted again; the €393.862 left costs 37.56 % and 6.398 % of the general tax credit.
        var result = FirstYear(income: 50_000m, interestDeductionMonths: 0);

        result.DeductibleInterest.Nominal.ShouldBe(0m);
        result.ExcessImputedRentDeduction.Nominal.ShouldBe(1_006.138m);
        result.TaxBenefit.Nominal.ShouldBe(-173.13385796m);
    }

    [Fact]
    public void From_2041_the_whole_imputed_rent_costs_tax() =>
        FirstYear(income: 50_000m, startYear: 2041, interestDeductionMonths: 0).TaxBenefit.Nominal.ShouldBe(-615.412m);

    /// <summary>The last month of the first year of €200,000 interest-only at 6 % a year, on a home worth €400,000.</summary>
    private static MortgagePeriodResult FirstYear(
        decimal income,
        int startYear = 2026,
        int? statePensionYear = null,
        int interestDeductionMonths = 360) =>
        new MortgageCalculator(Taxes.InterestOnly() with
            {
                InterestDeductionMonths = interestDeductionMonths,
                HomeValue = 400_000m,
                Taxation = new Taxation
                {
                    System = TaxSystemPresets.For(Country.Netherlands, 2026),
                    StartYear = startYear,
                    Income = [new Income { Amount = income }],
                    StatePensionYear = statePensionYear,
                },
            })
            .CalculateFinal(Taxes.Borrowed, 12);
}
