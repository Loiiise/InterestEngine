namespace InterestEngine.Mortgage.Tests;

// The interest of a part is deductible in its interest deduction months: unless set, 360 for an annuity or linear part
// and none for an interest-only part. The income tax of a year is settled in its last month, so with one rate, no credits
// and no imputed rent, the tax benefit of a year is that rate times its deductible interest.
public class InterestDeductionTests
{
    [Fact]
    public void With_one_rate_the_benefit_is_the_rate_times_the_deductible_interest_of_the_year()
    {
        var results = new MortgageCalculator(Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)))
            .CalculatePeriods(Taxes.Borrowed, 24);

        results[11].TaxBenefit.Nominal.ShouldBe(4_800m);
        results[23].TaxBenefit.Nominal.ShouldBe(4_800m);
    }

    [Fact]
    public void The_benefit_follows_the_interest_as_the_debt_goes_down()
    {
        // A linear loan of €300,000 at 0.4 % a month over 360 months.
        var results = new MortgageCalculator(Mortgages.Options(MortgageRepaymentType.Linear, 0.048m).TaxedWith(Taxes.Flat(0.4m)))
            .CalculatePeriods(300_000m, 24);

        results[11].TaxBenefit.Nominal.ShouldBeApproximately(0.4m * LinearInterest(1, 12));
        results[23].TaxBenefit.Nominal.ShouldBeApproximately(0.4m * LinearInterest(13, 24));
        results[23].TaxBenefit.Nominal.ShouldBeLessThan(results[11].TaxBenefit.Nominal);

        static decimal LinearInterest(int first, int last) =>
            Enumerable.Range(first, last - first + 1).Sum(month => MortgageOracle.LinearInterest(300_000m, 0.004m, 360, month));
    }

    [Fact]
    public void The_benefit_of_a_year_is_booked_in_its_last_month()
    {
        var results = new MortgageCalculator(Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)))
            .CalculatePeriods(Taxes.Borrowed, 36);

        for (var month = 1; month <= 36; month++)
        {
            results[month - 1].TaxBenefit.Nominal.ShouldBe(month % 12 == 0 ? 4_800m : 0m);
        }
    }

    [Fact]
    public void The_net_payment_is_the_payment_minus_the_benefit()
    {
        var results = new MortgageCalculator(Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)))
            .CalculatePeriods(Taxes.Borrowed, 12);

        results[10].NetPayment.Nominal.ShouldBe(1_000m);
        results[11].NetPayment.Nominal.ShouldBe(-3_800m);
        results[11].TotalNetPayments.Nominal.ShouldBe(7_200m);
        results[11].TotalTaxBenefit.Nominal.ShouldBe(4_800m);
    }

    [Fact]
    public void A_year_the_calculation_does_not_complete_is_not_settled()
    {
        var results = new MortgageCalculator(Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)))
            .CalculatePeriods(Taxes.Borrowed, 18);

        results.Skip(12).ShouldAllBe(result => result.TaxBenefit == default(Amount));
        results[^1].TotalTaxBenefit.Nominal.ShouldBe(4_800m);
    }

    [Fact]
    public void The_deductible_interest_of_an_annuity_is_its_interest_of_every_month()
    {
        var results = new MortgageCalculator(Mortgages.Options(MortgageRepaymentType.Annuity, 0.048m).TaxedWith(Taxes.Flat(0.4m)))
            .CalculatePeriods(300_000m, 24);

        results.ShouldAllBe(result => result.DeductibleInterest == result.Interest);
    }

    [Fact]
    public void An_interest_only_part_is_not_deductible_unless_set()
    {
        var results = new MortgageCalculator(
                Mortgages.Options(MortgageRepaymentType.InterestOnly, 0.06m).TaxedWith(Taxes.Flat(0.4m)))
            .CalculatePeriods(Taxes.Borrowed, 12);

        results.ShouldAllBe(result => result.DeductibleInterest == default(Amount));
        results[11].TaxBenefit.Nominal.ShouldBe(0m);
    }

    [Theory]
    [InlineData(MortgageRepaymentType.Annuity)]
    [InlineData(MortgageRepaymentType.Linear)]
    public void Annuity_and_linear_parts_are_deductible_for_360_months_unless_set(MortgageRepaymentType repaymentType)
    {
        var results = new MortgageCalculator(
                Mortgages.Options(repaymentType, 0.048m, termInMonths: 480).TaxedWith(Taxes.Flat(0.4m)))
            .CalculatePeriods(300_000m, 372);

        results[359].DeductibleInterest.ShouldBe(results[359].Interest);
        results[360].Interest.Nominal.ShouldBeGreaterThan(0m);
        results[360].DeductibleInterest.ShouldBe(default(Amount));
        results[371].TaxBenefit.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void The_interest_after_the_deduction_months_is_not_deductible()
    {
        var results = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)) with { InterestDeductionMonths = 18 })
            .CalculatePeriods(Taxes.Borrowed, 36);

        results[17].DeductibleInterest.Nominal.ShouldBe(1_000m);
        results[18].DeductibleInterest.Nominal.ShouldBe(0m);
        results[11].TaxBenefit.Nominal.ShouldBe(4_800m);
        results[23].TaxBenefit.Nominal.ShouldBe(2_400m);
        results[35].TaxBenefit.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void No_interest_deduction_months_make_nothing_deductible()
    {
        var results = new MortgageCalculator(
                Mortgages.Options(MortgageRepaymentType.Annuity, 0.048m).TaxedWith(Taxes.Flat(0.4m)) with
                {
                    InterestDeductionMonths = 0,
                })
            .CalculatePeriods(300_000m, 12);

        results.ShouldAllBe(result => result.DeductibleInterest == default(Amount));
        results[11].TaxBenefit.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Every_part_has_its_own_interest_deduction_months()
    {
        // The main annuity part is deductible; the interest-only part, €500 of interest a month, only when set.
        var interestOnly = Mortgages.Part(100_000m, MortgageRepaymentType.InterestOnly, 0.06m);
        var options = Mortgages.Options(MortgageRepaymentType.Annuity, 0.048m, additionalParts: [interestOnly])
            .TaxedWith(Taxes.Flat(0.4m));

        var results = new MortgageCalculator(options).CalculatePeriods(300_000m, 12);
        var allDeductible = new MortgageCalculator(options with
            {
                AdditionalParts = [interestOnly with { InterestDeductionMonths = 360 }],
            })
            .CalculatePeriods(300_000m, 12);

        results.ShouldAllBe(result => result.DeductibleInterest == result.Parts[0].Interest);
        allDeductible.ShouldAllBe(result => result.DeductibleInterest == result.Interest);
        (allDeductible[11].TaxBenefit.Nominal - results[11].TaxBenefit.Nominal).ShouldBeApproximately(2_400m);
    }

    [Fact]
    public void An_extra_repayment_lowers_the_deductible_interest_after_it()
    {
        var simulation = new MortgageCalculator(Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)))
            .StartSimulation(Taxes.Borrowed);

        for (var month = 1; month <= 12; month++)
        {
            if (month == 7)
            {
                simulation.Adjust(-100_000m);
            }

            simulation.Next();
        }

        // Six months of €1,000 and six of €500.
        simulation.Results[6].DeductibleInterest.Nominal.ShouldBe(500m);
        simulation.Results[11].TaxBenefit.Nominal.ShouldBe(3_600m);
    }

    [Fact]
    public void The_benefit_is_at_most_the_tax_on_the_income()
    {
        // €12,000 of interest against an income of €10,000: the taxable income doesn't go below 0.
        var result = new MortgageCalculator(Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m), income: 10_000m))
            .CalculateFinal(Taxes.Borrowed, 12);

        result.TaxBenefit.Nominal.ShouldBe(4_000m);
    }

    [Fact]
    public void Without_an_income_the_interest_saves_nothing() =>
        new MortgageCalculator(Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m), income: 0m))
            .CalculateFinal(Taxes.Borrowed, 12)
            .TaxBenefit.Nominal.ShouldBe(0m);

    [Fact]
    public void In_a_year_without_an_income_tax_the_mortgage_saves_nothing()
    {
        var system = Taxes.Flat(0.4m) with { IncomeTax = [Taxes.FlatIncomeTax(0.4m) with { UntilYear = 2026 }] };

        var results = new MortgageCalculator(Taxes.InterestOnly().TaxedWith(system)).CalculatePeriods(Taxes.Borrowed, 24);

        results[11].TaxBenefit.Nominal.ShouldBe(4_800m);
        results[23].TaxBenefit.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void In_a_year_without_own_home_rules_the_home_plays_no_part()
    {
        // In 2026 the €2,000 of imputed rent on a home worth €400,000 is set off against the €12,000 of interest.
        var system = Taxes.Flat(0.4m) with { OwnHome = [Taxes.OwnHome(imputedRent: 0.005m) with { UntilYear = 2026 }] };

        var results = new MortgageCalculator(Taxes.InterestOnly().TaxedWith(system, homeValue: 400_000m))
            .CalculatePeriods(Taxes.Borrowed, 24);

        results[11].TaxBenefit.Nominal.ShouldBe(4_000m);
        results[23].TaxBenefit.Nominal.ShouldBe(0m);
        results[23].ImputedRent.Nominal.ShouldBe(0m);
    }
}
