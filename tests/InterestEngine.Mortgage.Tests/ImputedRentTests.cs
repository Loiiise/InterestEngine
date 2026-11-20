namespace InterestEngine.Mortgage.Tests;

// The imputed rent of a year is charged on the home value of that year and settled with the interest of the year, in its
// last month. Part of an imputed rent above the interest is deducted again (Wet Hillen), and a deduction saves at most the
// maximum rate. The home value follows its own indexation.
public class ImputedRentTests
{
    [Fact]
    public void The_imputed_rent_is_charged_on_the_home_value()
    {
        // 0.5 % of €400,000 is set off against the €12,000 of interest.
        var result = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m, imputedRent: 0.005m), homeValue: 400_000m))
            .CalculateFinal(Taxes.Borrowed, 12);

        result.ImputedRent.Nominal.ShouldBe(2_000m);
        result.ExcessImputedRentDeduction.Nominal.ShouldBe(0m);
        result.TaxBenefit.Nominal.ShouldBe(4_000m);
    }

    [Fact]
    public void The_imputed_rent_and_its_deduction_are_booked_in_the_last_month_of_the_year()
    {
        var results = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(
                    Taxes.Flat(0.4m, imputedRent: 0.005m, excessImputedRentDeduction: 0.75m),
                    homeValue: 4_000_000m))
            .CalculatePeriods(Taxes.Borrowed, 24);

        for (var month = 1; month <= 24; month++)
        {
            var result = results[month - 1];
            var lastMonth = month % 12 == 0;
            result.ImputedRent.Nominal.ShouldBe(lastMonth ? 20_000m : 0m);
            result.ExcessImputedRentDeduction.Nominal.ShouldBe(lastMonth ? 6_000m : 0m);
            result.DeductibleInterest.Nominal.ShouldBe(1_000m);
        }
    }

    [Fact]
    public void Part_of_an_imputed_rent_above_the_interest_is_deducted_again()
    {
        // An imputed rent of €20,000 against €12,000 of interest: 75 % of the €8,000 above it is deducted again, so €2,000
        // is added to the income, which costs 40 % of it.
        var result = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(
                    Taxes.Flat(0.4m, imputedRent: 0.005m, excessImputedRentDeduction: 0.75m),
                    homeValue: 4_000_000m))
            .CalculateFinal(Taxes.Borrowed, 12);

        result.ExcessImputedRentDeduction.Nominal.ShouldBe(6_000m);
        result.TaxBenefit.Nominal.ShouldBe(-800m);
        result.NetPayment.Nominal.ShouldBe(1_800m);
    }

    [Fact]
    public void Once_nothing_is_owed_the_imputed_rent_alone_makes_the_benefit_negative()
    {
        // The term ends after a year. In the second, 75 % of the €2,000 of imputed rent is deducted again and the rest
        // costs 40 % of it.
        var results = new MortgageCalculator(
                Taxes.InterestOnly(termInMonths: 12).TaxedWith(
                    Taxes.Flat(0.4m, imputedRent: 0.005m, excessImputedRentDeduction: 0.75m),
                    homeValue: 400_000m))
            .CalculatePeriods(Taxes.Borrowed, 24);

        results[11].TaxBenefit.Nominal.ShouldBe(4_000m);
        results.Skip(12).ShouldAllBe(result => result.DeductibleInterest == default(Amount));
        results[23].ExcessImputedRentDeduction.Nominal.ShouldBe(1_500m);
        results[23].TaxBenefit.Nominal.ShouldBe(-200m);
        results[23].NetPayment.Nominal.ShouldBe(200m);
    }

    [Fact]
    public void A_deduction_saves_at_most_the_maximum_rate()
    {
        // €12,000 of interest at the top of an income of €100,000, all of it in the 50 % bracket, saves only 40 % of it.
        var system = new TaxSystem
        {
            IncomeTax = [new IncomeTax { Brackets = [new(0m, 0.3m), new(50_000m, 0.5m)] }],
            OwnHome = [new OwnHomeTax { MaximumDeductionRate = 0.4m }],
        };

        new MortgageCalculator(Taxes.InterestOnly().TaxedWith(system)).CalculateFinal(Taxes.Borrowed, 12)
            .TaxBenefit.Nominal.ShouldBe(4_800m);
    }

    [Fact]
    public void Without_a_maximum_rate_a_deduction_saves_the_rate_of_its_bracket()
    {
        var system = new TaxSystem
        {
            IncomeTax = [new IncomeTax { Brackets = [new(0m, 0.3m), new(50_000m, 0.5m)] }],
            OwnHome = [new OwnHomeTax()],
        };

        new MortgageCalculator(Taxes.InterestOnly().TaxedWith(system)).CalculateFinal(Taxes.Borrowed, 12)
            .TaxBenefit.Nominal.ShouldBe(6_000m);
    }

    [Fact]
    public void The_home_value_follows_inflation()
    {
        var results = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m, imputedRent: 0.005m), homeValue: 400_000m) with
                {
                    AnnualInflationRate = Rate.Fixed(Mortgages.OnePercentAMonth),
                })
            .CalculatePeriods(Taxes.Borrowed, 36);

        results[11].ImputedRent.Nominal.ShouldBe(2_000m);
        results[23].ImputedRent.Nominal.ShouldBeApproximately(2_000m * DecimalMath.Pow(1.01m, 12));
        results[35].ImputedRent.Nominal.ShouldBeApproximately(2_000m * DecimalMath.Pow(1.01m, 24));
    }

    [Fact]
    public void Without_indexation_the_home_value_stays_the_same()
    {
        var results = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m, imputedRent: 0.005m), homeValue: 400_000m) with
                {
                    HomeValueIndexation = Indexation.None,
                    AnnualInflationRate = Rate.Fixed(0.1m),
                })
            .CalculatePeriods(Taxes.Borrowed, 24);

        results[23].ImputedRent.Nominal.ShouldBe(2_000m);
    }

    [Fact]
    public void The_home_value_can_rise_faster_than_inflation()
    {
        var results = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m, imputedRent: 0.005m), homeValue: 400_000m) with
                {
                    HomeValueIndexation = new Indexation { AnnualIncrease = 0.03m, InflationLinkage = 1m },
                    AnnualInflationRate = Rate.Fixed(Mortgages.OnePercentAMonth),
                })
            .CalculatePeriods(Taxes.Borrowed, 36);

        results[23].ImputedRent.Nominal.ShouldBeApproximately(2_000m * 1.03m * DecimalMath.Pow(1.01m, 12));
        results[35].ImputedRent.Nominal.ShouldBeApproximately(2_000m * 1.03m * 1.03m * DecimalMath.Pow(1.01m, 24));
    }
}
