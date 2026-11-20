namespace InterestEngine.Mortgage.Tests;

// Tax year n of a calculation is calendar year StartYear + n - 1, which decides the rules and the incomes that apply.
// The incomes and the tax amounts are in money of the first year and follow their indexation with the inflation of the
// calculation. Every year has €12,000 of deductible interest.
public class TaxYearTests
{
    [Fact]
    public void The_rules_of_each_calendar_year_apply()
    {
        var results = new MortgageCalculator(Taxes.InterestOnly().TaxedWith(RisingRate()))
            .CalculatePeriods(Taxes.Borrowed, 24);

        results[11].TaxBenefit.Nominal.ShouldBe(3_600m);
        results[23].TaxBenefit.Nominal.ShouldBe(6_000m);
    }

    [Fact]
    public void The_start_year_decides_which_rules_apply_first()
    {
        var results = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(RisingRate()).WithTaxation(taxation => taxation with { StartYear = 2027 }))
            .CalculatePeriods(Taxes.Borrowed, 12);

        results[11].TaxBenefit.Nominal.ShouldBe(6_000m);
    }

    [Fact]
    public void From_the_state_pension_year_the_rules_for_that_age_apply()
    {
        var system = Taxes.Flat(0.4m) with { IncomeTaxFromStatePensionAge = [Taxes.FlatIncomeTax(0.2m)] };

        var results = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(system).WithTaxation(taxation => taxation with { StatePensionYear = 2027 }))
            .CalculatePeriods(Taxes.Borrowed, 24);

        results[11].TaxBenefit.Nominal.ShouldBe(4_800m);
        results[23].TaxBenefit.Nominal.ShouldBe(2_400m);
    }

    [Fact]
    public void The_incomes_of_a_year_add_up()
    {
        // The interest is more than the €4,000 and €6,000 of income together, so it saves the tax on both.
        var result = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)).WithTaxation(taxation => taxation with
                {
                    Income = [new Income { Amount = 4_000m }, new Income { Amount = 6_000m }],
                }))
            .CalculateFinal(Taxes.Borrowed, 12);

        result.TaxBenefit.Nominal.ShouldBe(4_000m);
    }

    [Fact]
    public void An_income_counts_in_its_own_years_only()
    {
        // A job until 2026, then a pension of €5,000 that limits the benefit to the tax on it.
        var results = new MortgageCalculator(
                Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)).WithTaxation(taxation => taxation with
                {
                    Income = [new Income { Amount = 100_000m, UntilYear = 2026 }, new Income { FromYear = 2027, Amount = 5_000m }],
                }))
            .CalculatePeriods(Taxes.Borrowed, 24);

        results[11].TaxBenefit.Nominal.ShouldBe(4_800m);
        results[23].TaxBenefit.Nominal.ShouldBe(2_000m);
    }

    [Fact]
    public void An_income_follows_its_indexation()
    {
        // The interest is more than the income, so the benefit is the tax on the whole income: 40 % of €5,000, raised by
        // the inflation of the first year in the second unless the income is fixed.
        var options = Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m), income: 5_000m) with
        {
            AnnualInflationRate = Rate.Fixed(Mortgages.OnePercentAMonth),
        };
        var fixedIncome = options.WithTaxation(taxation => taxation with
        {
            Income = [new Income { Amount = 5_000m, Indexation = Indexation.None }],
        });

        var indexed = new MortgageCalculator(options).CalculatePeriods(Taxes.Borrowed, 24);
        var notIndexed = new MortgageCalculator(fixedIncome).CalculatePeriods(Taxes.Borrowed, 24);

        indexed[11].TaxBenefit.Nominal.ShouldBe(2_000m);
        indexed[23].TaxBenefit.Nominal.ShouldBeApproximately(2_000m * DecimalMath.Pow(1.01m, 12));
        notIndexed[23].TaxBenefit.Nominal.ShouldBe(2_000m);
    }

    [Fact]
    public void The_tax_amounts_follow_the_inflation_of_the_calculation()
    {
        // An income of €15,000 pays €2,500, all of which the interest saves. A year later the income and the threshold
        // have both risen with inflation, and so has the benefit.
        var results = new MortgageCalculator(ThresholdOptions(Indexation.Inflation)).CalculatePeriods(Taxes.Borrowed, 24);

        results[11].TaxBenefit.Nominal.ShouldBe(2_500m);
        results[23].TaxBenefit.Nominal.ShouldBeApproximately(2_500m * DecimalMath.Pow(1.01m, 12));
    }

    [Fact]
    public void Without_indexation_the_tax_amounts_stay_the_same()
    {
        // The income rises with inflation and the threshold doesn't, so more of the income is taxed.
        var results = new MortgageCalculator(ThresholdOptions(Indexation.None)).CalculatePeriods(Taxes.Borrowed, 24);

        results[23].TaxBenefit.Nominal.ShouldBeApproximately(0.5m * (15_000m * DecimalMath.Pow(1.01m, 12) - 10_000m));
    }

    /// <summary>An income tax of 30 % until 2026 and 50 % from 2027.</summary>
    private static TaxSystem RisingRate() => Taxes.Flat(0.3m) with
    {
        IncomeTax =
        [
            Taxes.FlatIncomeTax(0.3m) with { UntilYear = 2026 },
            Taxes.FlatIncomeTax(0.5m) with { FromYear = 2027 },
        ],
    };

    /// <summary>
    /// An income of €15,000 under an income tax that taxes nothing up to €10,000 and 50 % above it, with 1 % inflation a
    /// month.
    /// </summary>
    private static MortgageOptions ThresholdOptions(Indexation amountsIndexation)
    {
        var system = new TaxSystem
        {
            IncomeTax = [new IncomeTax { Brackets = [new(0m, 0m), new(10_000m, 0.5m)] }],
            OwnHome = [new OwnHomeTax()],
            AmountsIndexation = amountsIndexation,
        };

        return Taxes.InterestOnly().TaxedWith(system, income: 15_000m) with
        {
            AnnualInflationRate = Rate.Fixed(Mortgages.OnePercentAMonth),
        };
    }
}
