namespace InterestEngine.CompoundInterest.Tests;

// A withdrawal sells its share of the pot at average cost and realizes the rest as a gain. The gains of a tax year are
// taxed at its end, and the tax is paid out of what was withdrawn, so the pot itself isn't touched.
public class RealizedGainTaxTests
{
    [Fact]
    public void A_withdrawal_realizes_its_share_of_the_gain()
    {
        // 1,100 after a year at 10 %, of which 1,000 is cost: withdrawing 110 sells a tenth, so 10 is a gain.
        var result = Taxed(Taxes.RealizedGain(0.3m), contribution: -110m, timing: ContributionTiming.End)
            .CalculateFinal(1_000m, 1);

        result.Tax.Nominal.ShouldBe(3m);
        result.ClosingBalance.Nominal.ShouldBe(990m);
        result.TaxPosition.ShouldNotBeNull().CostBasis.ShouldBe(900m);
        result.DeferredTax.Nominal.ShouldBe(27m);
    }

    [Fact]
    public void The_tax_on_realized_gains_leaves_the_pot_alone()
    {
        var options = Calculators.Options(0.1m, contribution: -110m, timing: ContributionTiming.End);

        var taxed = new CompoundInterestCalculator(options.TaxedWith(Taxes.RealizedGain(0.3m))).CalculatePeriods(1_000m, 10);
        var untaxed = new CompoundInterestCalculator(options).CalculatePeriods(1_000m, 10);

        taxed.Select(result => result.ClosingBalance).ShouldBe(untaxed.Select(result => result.ClosingBalance));
        taxed.ShouldAllBe(result => result.Tax.Nominal > 0m);
    }

    [Fact]
    public void Deposits_add_to_the_cost_basis()
    {
        var results = Taxed(Taxes.RealizedGain(0.3m), contribution: 100m).CalculatePeriods(1_000m, 3);

        results.ShouldAllBe(result => result.Tax.Nominal == 0m);
        results[^1].TaxPosition.ShouldNotBeNull().CostBasis.ShouldBe(1_300m);
        results[^1].DeferredTax.Nominal.ShouldBe(0.3m * (results[^1].ClosingBalance.Nominal - 1_300m));
    }

    [Fact]
    public void Without_withdrawals_there_is_no_tax_but_a_deferred_one()
    {
        var results = Taxed(Taxes.RealizedGain(0.3m)).CalculatePeriods(1_000m, 2);

        results.ShouldAllBe(result => result.Tax.Nominal == 0m);
        results.Select(result => result.DeferredTax.Nominal).ShouldBe([30m, 63m]);
    }

    [Fact]
    public void A_withdrawal_passed_in_realizes_a_gain_too()
    {
        var simulation = Taxed(Taxes.RealizedGain(0.3m)).StartSimulation(1_000m);

        simulation.Next();
        simulation.Adjust(-500m);
        var second = simulation.Next();

        second.Tax.Nominal.ShouldBeApproximately(0.3m * (500m - 500m * 1_000m / 1_100m));
    }

    [Fact]
    public void The_allowance_applies_to_the_gains_of_the_year() =>
        Taxed(Taxes.RealizedGain(0.3m, allowance: 5m), contribution: -110m, timing: ContributionTiming.End)
            .CalculateFinal(1_000m, 1).Tax.Nominal.ShouldBe(1.5m);

    [Fact]
    public void A_realized_loss_is_carried_forward()
    {
        // At -20 % the pot holds 800 of the 1,000 it cost, so withdrawing 80 realizes a loss of 20. At +50 % it holds
        // 1,080 of 900, so withdrawing 80 realizes a gain of 13.33, which the loss covers.
        var results = Taxed(Taxes.RealizedGain(0.3m, carryForwardLosses: true), contribution: -80m, timing: ContributionTiming.End)
            .CalculatePeriods(1_000m, Rates(-0.2m, 0.5m));

        results.Select(result => result.Tax.Nominal).ShouldBe([0m, 0m]);
        results[0].TaxPosition.ShouldNotBeNull().LossesCarriedForward.ShouldBe([20m]);
        results[1].TaxPosition.ShouldNotBeNull().LossesCarriedForward.Single()
            .ShouldBeApproximately(20m - (80m - 900m * 80m / 1_080m));
    }

    [Fact]
    public void The_deferred_tax_follows_the_taxes_of_the_current_year()
    {
        var results = new CompoundInterestCalculator(Calculators.Options(0.1m).TaxedWith(
                Taxes.Wealth(0.01m) with { UntilYear = 2027 },
                Taxes.RealizedGain(0.3m) with { FromYear = 2028 }))
            .CalculatePeriods(1_000m, 3);

        results[0].DeferredTax.Nominal.ShouldBe(0m);
        results[1].DeferredTax.Nominal.ShouldBe(0m);
        results[2].DeferredTax.Nominal.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public void A_tax_paid_from_the_pot_before_a_switch_lowers_its_cost_basis()
    {
        // The wealth tax of 2026 sells 100 of what cost 1,000, so the 900 left cost 900 and the 90 earned in 2027 is all
        // gain.
        var results = new CompoundInterestCalculator(Calculators.Options(0m).TaxedWith(
                Taxes.Wealth(0.1m) with { UntilYear = 2026 },
                Taxes.RealizedGain(0.3m) with { FromYear = 2027 }))
            .CalculatePeriods(1_000m, Rates(0m, 0.1m));

        results[0].TaxPosition.ShouldNotBeNull().CostBasis.ShouldBe(900m);
        results[1].DeferredTax.Nominal.ShouldBe(27m);
    }

    [Fact]
    public void The_deferred_tax_is_deflated_at_the_end_of_the_period()
    {
        var results = Taxed(Taxes.RealizedGain(0.3m), annualInflationRate: 0.1m).CalculatePeriods(1_000m, 3);

        foreach (var result in results)
        {
            result.DeferredTax.Real.ShouldBe(result.DeferredTax.Nominal / result.PriceIndex);
        }
    }

    /// <summary>A yearly calculator at 10 % for a pot of investments taxed with the given rule from 2026.</summary>
    private static CompoundInterestCalculator Taxed(
        CapitalTax rule,
        decimal contribution = 0m,
        ContributionTiming timing = ContributionTiming.Start,
        decimal? annualInflationRate = null) =>
        new(Calculators.Options(0.1m, contribution: contribution, timing: timing, annualInflationRate: annualInflationRate)
            .TaxedWith(rule));

    /// <summary>One input per year, each with its own annual interest rate.</summary>
    private static PeriodInput[] Rates(params decimal[] rates) =>
        [.. rates.Select(rate => new PeriodInput { InterestRate = Rate.Fixed(rate) })];
}
