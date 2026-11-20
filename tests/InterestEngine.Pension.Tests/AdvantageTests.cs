namespace InterestEngine.Pension.Tests;

// Both routes cost the same, so the advantage, the pension's net payouts minus the alternative's, is what the tax
// treatment of the pension is worth. Ten years of €2,400 at 5 % with 2 % inflation, paid out over five years.
public class AdvantageTests
{
    [Fact]
    public void There_is_no_advantage_before_the_payouts_start()
    {
        var results = new PensionCalculator(Options().TaxedWith(Taxes.Flat(0.4m) with { Investments = [Taxes.Wealth(0.01m)] }))
            .CalculatePeriods(0m, 10);

        results.ShouldAllBe(result => result.Advantage == default(Amount));
    }

    [Fact]
    public void With_one_rate_and_an_untaxed_alternative_both_routes_pay_out_the_same()
    {
        // The refund and the tax on the payouts are at the same rate, so putting the tax off changes nothing.
        var result = new PensionCalculator(Options().TaxedWith(Taxes.Flat(0.4m))).CalculateFinal(0m, 15);

        result.TotalNetPayouts.Nominal.ShouldBeApproximately(result.Alternative.TotalNetPayouts.Nominal);
        result.Advantage.Nominal.ShouldBeApproximately(0m, result.TotalNetPayouts.Nominal);
        result.Advantage.Real.ShouldBeApproximately(0m, result.TotalNetPayouts.Real);
    }

    [Fact]
    public void A_lower_rate_on_the_payouts_is_the_advantage_of_the_pension()
    {
        // Contributions save 40 %, while the payouts from the state pension age in 2036 pay 20 %: the pension keeps 80 % of
        // what it pays out, and the alternative 60 % of the same.
        var system = Taxes.Flat(0.4m) with { IncomeTaxFromStatePensionAge = [Taxes.FlatIncomeTax(0.2m)] };

        var result = new PensionCalculator(
                Options().TaxedWith(system).WithTaxation(taxation => taxation with { StatePensionYear = 2036 }))
            .CalculateFinal(0m, 15);

        (result.TotalNetPayouts.Nominal * 0.6m).ShouldBeApproximately(result.Alternative.TotalNetPayouts.Nominal * 0.8m);
        result.Advantage.Nominal.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public void A_capital_tax_on_the_alternative_is_an_advantage_of_the_pension()
    {
        var system = Taxes.Flat(0.4m) with { Investments = [Taxes.Wealth(0.01m)] };

        var result = new PensionCalculator(Options().TaxedWith(system)).CalculateFinal(0m, 15);

        result.Alternative.TotalTax.Nominal.ShouldBeGreaterThan(0m);
        result.Advantage.Nominal.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public void Without_a_return_contributions_that_were_not_deducted_keep_both_routes_level()
    {
        // Of €2,400 only €1,000 is deducted. The pension pays out €1,200 untaxed and €1,200 taxed on €1,000; the
        // alternative takes €2,000 and pays it out untaxed.
        var system = Taxes.Flat(0.4m) with { PensionDeductionLimit = _ => 1_000m };

        var result = new PensionCalculator(
                Pensions.Options(0m, accumulationYears: 1, payoutYears: 2, contribution: 2_400m).TaxedWith(system))
            .CalculateFinal(0m, 3);

        result.TotalNetPayouts.Nominal.ShouldBe(2_000m);
        result.Alternative.TotalNetPayouts.Nominal.ShouldBe(2_000m);
        result.Advantage.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void The_return_on_contributions_that_were_not_deducted_is_taxed_in_the_pension()
    {
        // At 10 % the €1,400 that wasn't deducted grows to €1,694. Only the €1,400 comes back untaxed, so the pension pays
        // 40 % on the €294 of return the untaxed alternative keeps.
        var system = Taxes.Flat(0.4m) with { PensionDeductionLimit = _ => 1_000m };

        var result = new PensionCalculator(
                Pensions.Options(0.1m, accumulationYears: 1, payoutYears: 1, contribution: 2_400m).TaxedWith(system))
            .CalculateFinal(0m, 2);

        result.NetPayout.Nominal.ShouldBe(2_302.4m);
        result.Alternative.NetPayout.Nominal.ShouldBe(2_420m);
        result.Advantage.Nominal.ShouldBe(-117.6m);
    }

    private static PensionOptions Options() =>
        Pensions.Options(0.05m, accumulationYears: 10, payoutYears: 5, contribution: 2_400m, annualInflationRate: 0.02m);
}
