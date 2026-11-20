namespace InterestEngine.Pension.Tests;

// The alternative pays the capital taxes of its asset class, investments unless set: a tax on what it holds from the pot
// at the end of every year, before its payout, and a tax on realized gains out of its payouts. The pension pot pays none.
public class AlternativeTaxTests
{
    [Fact]
    public void The_alternative_pays_a_tax_on_what_it_holds_and_the_pension_pot_does_not()
    {
        // 1 % of what the pot holds at the start of every year, without a return.
        var results = new PensionCalculator(
                Pensions.Options(0m, accumulationYears: 2, payoutYears: 1).TaxedWith(Taxes.OnInvestments(Taxes.Wealth(0.01m))))
            .CalculatePeriods(10_000m, 3);

        results.Select(result => result.Alternative.Tax.Nominal).ShouldBe([100m, 99m, 98.01m]);
        results[1].Alternative.ClosingBalance.Nominal.ShouldBe(9_801m);
        results[1].ClosingBalance.Nominal.ShouldBe(10_000m);
        results[^1].Alternative.TotalTax.Nominal.ShouldBe(297.01m);
    }

    [Fact]
    public void A_tax_on_what_the_alternative_holds_is_paid_before_its_last_payout()
    {
        // The last payout is what is left after the tax: €11,000 minus 30 % of the €1,000 return.
        var result = new PensionCalculator(
                Pensions.Options(0.1m, accumulationYears: 0, payoutYears: 1)
                    .TaxedWith(Taxes.OnInvestments(Taxes.ActualReturn(0.3m))))
            .CalculateFinal(10_000m, 1);

        result.Alternative.Tax.Nominal.ShouldBe(300m);
        result.Alternative.Payout.Nominal.ShouldBe(10_700m);
        result.Alternative.NetPayout.Nominal.ShouldBe(10_700m);
        result.Alternative.ClosingBalance.Nominal.ShouldBe(0m);
        result.Payout.Nominal.ShouldBe(11_000m);
    }

    [Fact]
    public void A_tax_on_realized_gains_is_paid_out_of_the_payouts()
    {
        // Paying out €11,000 of a pot that cost €10,000 realizes €1,000 of gain, taxed at 25 %.
        var result = new PensionCalculator(
                Pensions.Options(0.1m, accumulationYears: 0, payoutYears: 1)
                    .TaxedWith(Taxes.OnInvestments(Taxes.RealizedGain(0.25m))))
            .CalculateFinal(10_000m, 1);

        result.Alternative.Payout.Nominal.ShouldBe(11_000m);
        result.Alternative.Tax.Nominal.ShouldBe(250m);
        result.Alternative.NetPayout.Nominal.ShouldBe(10_750m);
        result.Alternative.TotalNetPayouts.Nominal.ShouldBe(10_750m);
        result.Alternative.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void The_alternative_reports_what_its_gains_would_cost_in_tax()
    {
        var results = new PensionCalculator(
                Pensions.Options(0.1m, accumulationYears: 2, payoutYears: 1)
                    .TaxedWith(Taxes.OnInvestments(Taxes.RealizedGain(0.25m))))
            .CalculatePeriods(10_000m, 2);

        results[0].Alternative.DeferredTax.Nominal.ShouldBe(250m);
        results[1].Alternative.DeferredTax.Nominal.ShouldBe(525m);
    }

    [Fact]
    public void The_net_contributions_of_the_alternative_add_to_its_cost()
    {
        // The alternative takes 60 % of the €2,400 contribution on top of the €10,000 it starts with, and grows by 10 %.
        var system = Taxes.Flat(0.4m) with { Investments = [Taxes.RealizedGain(0.25m)] };

        var result = new PensionCalculator(
                Pensions.Options(0.1m, accumulationYears: 2, payoutYears: 1, contribution: 2_400m).TaxedWith(system))
            .CalculateFinal(10_000m, 1);

        result.Alternative.TaxPosition.ShouldNotBeNull().CostBasis.ShouldBe(11_440m);
        result.Alternative.DeferredTax.Nominal.ShouldBe(286m);
    }

    [Fact]
    public void The_asset_class_of_the_alternative_decides_its_capital_taxes()
    {
        var system = new TaxSystem { Savings = [Taxes.Wealth(0.02m)], Investments = [Taxes.Wealth(0.01m)] };
        var options = Pensions.Options(0m, accumulationYears: 2, payoutYears: 1).TaxedWith(system);

        new PensionCalculator(options).CalculateFinal(10_000m, 1).Alternative.Tax.Nominal.ShouldBe(100m);
        new PensionCalculator(options with { AlternativeAssetClass = AssetClass.Savings }).CalculateFinal(10_000m, 1)
            .Alternative.Tax.Nominal.ShouldBe(200m);
    }

    [Fact]
    public void An_alternative_whose_asset_class_has_no_taxes_pays_none()
    {
        var results = new PensionCalculator(
                Pensions.Options(0.1m, accumulationYears: 2, payoutYears: 2).TaxedWith(Taxes.OnInvestments(Taxes.Wealth(0.01m))) with
                {
                    AlternativeAssetClass = AssetClass.RealEstate,
                })
            .CalculatePeriods(10_000m, 4);

        results.ShouldAllBe(result => result.Alternative.Tax == default(Amount) && result.Alternative.TaxPosition != null);
        results.Select(result => result.Alternative.ClosingBalance).ShouldBe(results.Select(result => result.ClosingBalance));
    }
}
