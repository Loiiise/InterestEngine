namespace InterestEngine.Pension.Tests;

// Every payout of the pension is taxed as income, on top of the own income of its year and under the rules of its
// calendar year, except the part that pays back contributions that were not deducted (saldomethode). The starting amount
// counts as deducted. Without a return, a pot pays out equal parts of what it holds.
public class PayoutTaxTests
{
    [Fact]
    public void With_one_rate_the_payout_is_taxed_at_that_rate()
    {
        var result = new PensionCalculator(PayoutOptions().TaxedWith(Taxes.Flat(0.4m))).CalculateFinal(10_000m, 1);

        result.Payout.Nominal.ShouldBe(10_000m);
        result.PayoutTax.Nominal.ShouldBe(4_000m);
        result.NetPayout.Nominal.ShouldBe(6_000m);
    }

    [Fact]
    public void The_payout_is_taxed_on_top_of_the_own_income()
    {
        // €35,000 of income and a payout of €10,000: €5,000 of it at 30 % and €5,000 at 50 %.
        var system = new TaxSystem { IncomeTax = [new IncomeTax { Brackets = [new(0m, 0.3m), new(40_000m, 0.5m)] }] };

        new PensionCalculator(PayoutOptions().TaxedWith(system, income: 35_000m)).CalculateFinal(10_000m, 1)
            .PayoutTax.Nominal.ShouldBe(4_000m);
    }

    [Fact]
    public void The_payout_tax_is_booked_with_the_payout()
    {
        var results = new PensionCalculator(
                Pensions.Options(0m, accumulationYears: 2, payoutYears: 2, contribution: 1_000m).TaxedWith(Taxes.Flat(0.4m)))
            .CalculatePeriods(0m, 4);

        results.Select(result => result.PayoutTax.Nominal).ShouldBe([0m, 0m, 400m, 400m]);
        results.Select(result => result.NetPayout.Nominal).ShouldBe([0m, 0m, 600m, 600m]);
        results[^1].TotalPayoutTax.Nominal.ShouldBe(800m);
        results[^1].TotalNetPayouts.Nominal.ShouldBe(1_200m);
    }

    [Fact]
    public void From_the_state_pension_year_the_payout_is_taxed_under_the_rules_for_that_age()
    {
        var system = Taxes.Flat(0.4m) with { IncomeTaxFromStatePensionAge = [Taxes.FlatIncomeTax(0.2m)] };

        var results = new PensionCalculator(
                PayoutOptions(payoutYears: 2)
                    .TaxedWith(system)
                    .WithTaxation(taxation => taxation with { StatePensionYear = 2027 }))
            .CalculatePeriods(10_000m, 2);

        results[0].PayoutTax.Nominal.ShouldBe(2_000m);
        results[1].PayoutTax.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void Contributions_that_were_not_deducted_come_back_tax_free_first()
    {
        // Only €1,000 of the €2,400 is deducted. The first payout of €1,200 pays back €1,200 of the €1,400 that wasn't, so
        // it isn't taxed; the second pays back the last €200 and is taxed on the other €1,000.
        var system = Taxes.Flat(0.4m) with { PensionDeductionLimit = _ => 1_000m };

        var results = new PensionCalculator(
                Pensions.Options(0m, accumulationYears: 1, payoutYears: 2, contribution: 2_400m).TaxedWith(system))
            .CalculatePeriods(0m, 3);

        results[1].Payout.Nominal.ShouldBe(1_200m);
        results[1].PayoutTax.Nominal.ShouldBe(0m);
        results[2].PayoutTax.Nominal.ShouldBe(400m);
        results[2].NetPayout.Nominal.ShouldBe(800m);
    }

    [Fact]
    public void The_payout_tax_follows_the_tax_amounts()
    {
        // Nothing is taxed up to €10,000 and 50 % above it; after 10 % inflation the threshold is €11,000.
        var system = new TaxSystem { IncomeTax = [new IncomeTax { Brackets = [new(0m, 0m), new(10_000m, 0.5m)] }] };

        var results = new PensionCalculator(
                PayoutOptions(payoutYears: 2, annualInflationRate: 0.1m).TaxedWith(system, income: 0m))
            .CalculatePeriods(22_000m, 2);

        results[0].PayoutTax.Nominal.ShouldBe(500m);
        results[1].PayoutTax.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void In_a_year_without_an_income_tax_the_payout_is_not_taxed()
    {
        var system = Taxes.Flat(0.4m) with { IncomeTax = [Taxes.FlatIncomeTax(0.4m) with { UntilYear = 2026 }] };

        var results = new PensionCalculator(PayoutOptions(payoutYears: 2).TaxedWith(system)).CalculatePeriods(10_000m, 2);

        results[0].PayoutTax.Nominal.ShouldBe(2_000m);
        results[1].PayoutTax.Nominal.ShouldBe(0m);
        results[1].NetPayout.Nominal.ShouldBe(5_000m);
    }

    /// <summary>Payouts from the first year, without contributions or a return.</summary>
    private static PensionOptions PayoutOptions(int payoutYears = 1, decimal? annualInflationRate = null) =>
        Pensions.Options(0m, accumulationYears: 0, payoutYears, annualInflationRate: annualInflationRate);
}
