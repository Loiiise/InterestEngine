namespace InterestEngine.Tax.Tests;

// Every base, with the Dutch figures of its time where there are any. The values are exact in decimal.
public class CapitalTaxTests
{
    private static readonly CapitalTax Box3In2016 = new()
    {
        Base = CapitalTaxBase.DeemedReturn,
        Allowance = 24_437m,
        DeemedReturn = Brackets.Flat(0.04m),
        Brackets = Brackets.Flat(0.30m),
    };

    private static readonly CapitalTax Box3In2022 = new()
    {
        Base = CapitalTaxBase.DeemedReturn,
        Allowance = 50_650m,
        DeemedReturn = [new(0m, 0.0182m), new(50_650m, 0.0437m), new(962_350m, 0.0553m)],
        Brackets = Brackets.Flat(0.31m),
    };

    public static TheoryData<decimal, decimal> LossesAroundTheThreshold => new()
    {
        { -300m, 0m },
        { -500m, 0m },
        { -501m, 1m },
        { -5_000m, 4_500m },
    };

    [Fact]
    public void A_capital_tax_has_no_allowance_deemed_return_or_losses_unless_set()
    {
        var tax = new CapitalTax { Base = CapitalTaxBase.ActualReturn, Brackets = Brackets.Flat(0.3m) };

        tax.Allowance.ShouldBe(0m);
        tax.DeemedReturn.ShouldBe(Brackets.Empty);
        tax.CounterEvidence.ShouldBeFalse();
        tax.CarryForwardLosses.ShouldBeFalse();
        tax.LossThreshold.ShouldBe(0m);
    }

    [Fact]
    public void A_wealth_tax_taxes_the_wealth_above_the_allowance() =>
        Wealth(0.01m, allowance: 50_000m).Calculate(new CapitalTaxYear { OpeningBalance = 150_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 100_000m, Tax: 1_000m, LossesCarriedForward: 0m));

    [Fact]
    public void Wealth_below_the_allowance_is_not_taxed() =>
        Wealth(0.01m, allowance: 50_000m).Calculate(new CapitalTaxYear { OpeningBalance = 40_000m })
            .ShouldBe(new CapitalTaxResult(0m, 0m, 0m));

    [Fact]
    public void The_vermogensbelasting_before_2001_took_0_7_percent_of_the_wealth() =>
        Wealth(0.007m).Calculate(new CapitalTaxYear { OpeningBalance = 100_000m }).Tax.ShouldBe(700m);

    [Fact]
    public void A_wealth_tax_ignores_the_return() =>
        Wealth(0.01m).Calculate(new CapitalTaxYear { Return = 100_000m, RealizedGain = 100_000m }).Tax.ShouldBe(0m);

    [Fact]
    public void A_deemed_return_is_taxed_on_the_wealth_above_the_allowance() =>
        Box3In2016.Calculate(new CapitalTaxYear { OpeningBalance = 100_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 3_022.52m, Tax: 906.756m, LossesCarriedForward: 0m));

    [Fact]
    public void A_deemed_return_can_rise_with_the_wealth() =>
        Box3In2022.Calculate(new CapitalTaxYear { OpeningBalance = 200_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 5_235.02m, Tax: 1_622.8562m, LossesCarriedForward: 0m));

    [Fact]
    public void In_2026_box_3_on_100000_of_other_assets_with_a_higher_actual_return_comes_to_877_89() =>
        Dutch2026.Box3OtherAssets.Calculate(new CapitalTaxYear { OpeningBalance = 100_000m, Return = 10_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 2_438.58m, Tax: 877.8888m, LossesCarriedForward: 0m));

    [Fact]
    public void In_2026_savings_had_a_lower_deemed_return() =>
        Dutch2026.Box3Savings.Calculate(new CapitalTaxYear { OpeningBalance = 100_000m, Return = 10_000m })
            .Tax.ShouldBe(187.282944m);

    [Fact]
    public void With_counter_evidence_a_lower_actual_return_is_taxed_instead() =>
        Dutch2026.Box3OtherAssets.Calculate(new CapitalTaxYear { OpeningBalance = 100_000m, Return = 1_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 1_000m, Tax: 360m, LossesCarriedForward: 0m));

    [Fact]
    public void Counter_evidence_taxes_the_actual_return_without_the_allowance() =>
        Dutch2026.Box3OtherAssets.Calculate(new CapitalTaxYear { OpeningBalance = 60_000m, Return = 30m })
            .Tax.ShouldBe(10.8m);

    [Fact]
    public void Counter_evidence_never_taxes_a_loss() =>
        Dutch2026.Box3OtherAssets.Calculate(new CapitalTaxYear { OpeningBalance = 100_000m, Return = -5_000m })
            .ShouldBe(new CapitalTaxResult(0m, 0m, 0m));

    [Fact]
    public void Without_counter_evidence_a_lower_actual_return_changes_nothing() =>
        (Dutch2026.Box3OtherAssets with { CounterEvidence = false })
            .Calculate(new CapitalTaxYear { OpeningBalance = 100_000m, Return = 1_000m })
            .Tax.ShouldBe(877.8888m);

    [Fact]
    public void The_box_3_bill_taxes_a_return_of_10000_at_2911() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = 10_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 8_200m, Tax: 2_911m, LossesCarriedForward: 0m));

    [Fact]
    public void Above_60000_the_bill_taxes_38_5_percent() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = 100_000m }).Tax.ShouldBe(36_007m);

    [Fact]
    public void A_return_within_the_allowance_is_not_taxed() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = 1_000m }).ShouldBe(new CapitalTaxResult(0m, 0m, 0m));

    [Fact]
    public void A_tax_on_the_actual_return_ignores_the_opening_balance() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { OpeningBalance = 1_000_000m }).Tax.ShouldBe(0m);

    [Theory]
    [MemberData(nameof(LossesAroundTheThreshold))]
    public void Only_the_part_of_a_loss_above_the_threshold_is_carried_forward(decimal loss, decimal carried) =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = loss })
            .ShouldBe(new CapitalTaxResult(0m, 0m, carried));

    [Fact]
    public void Losses_add_up() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = -2_000m }, lossesCarriedForward: 1_000m)
            .LossesCarriedForward.ShouldBe(2_500m);

    [Fact]
    public void Losses_are_offset_after_the_allowance() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = 10_000m }, lossesCarriedForward: 4_500m)
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 3_700m, Tax: 1_313.5m, LossesCarriedForward: 0m));

    [Fact]
    public void Losses_larger_than_the_taxable_return_carry_on() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = 3_000m }, lossesCarriedForward: 4_500m)
            .ShouldBe(new CapitalTaxResult(0m, 0m, 3_300m));

    [Fact]
    public void Without_carrying_losses_forward_a_loss_is_lost()
    {
        var tax = Dutch2026.ActualReturn2029 with { CarryForwardLosses = false, LossThreshold = 0m };

        tax.Calculate(new CapitalTaxYear { Return = -5_000m }).LossesCarriedForward.ShouldBe(0m);
        tax.Calculate(new CapitalTaxYear { Return = 10_000m }, lossesCarriedForward: 4_500m)
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 8_200m, Tax: 2_911m, LossesCarriedForward: 0m));
    }

    [Fact]
    public void A_realized_gain_is_taxed_like_a_return() =>
        Dutch2026.CapitalGains2029.Calculate(new CapitalTaxYear { RealizedGain = 10_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 8_200m, Tax: 2_911m, LossesCarriedForward: 0m));

    [Fact]
    public void A_tax_on_realized_gains_ignores_the_return() =>
        Dutch2026.CapitalGains2029.Calculate(new CapitalTaxYear { OpeningBalance = 100_000m, Return = 50_000m })
            .Tax.ShouldBe(0m);

    [Fact]
    public void A_realized_loss_is_carried_forward() =>
        Dutch2026.CapitalGains2029.Calculate(new CapitalTaxYear { RealizedGain = -5_000m })
            .LossesCarriedForward.ShouldBe(4_500m);

    [Fact]
    public void Box_2_is_a_realized_gain_at_its_own_brackets() =>
        new CapitalTax { Base = CapitalTaxBase.RealizedGain, Brackets = [new(0m, 0.245m), new(68_843m, 0.31m)] }
            .Calculate(new CapitalTaxYear { RealizedGain = 100_000m })
            .Tax.ShouldBe(26_525.205m);

    [Fact]
    public void The_index_raises_the_allowance_and_the_brackets() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = 20_000m }, index: 2m)
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 16_400m, Tax: 5_822m, LossesCarriedForward: 0m));

    [Fact]
    public void The_index_raises_the_loss_threshold() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = -5_000m }, index: 2m)
            .LossesCarriedForward.ShouldBe(4_000m);

    [Fact]
    public void Losses_carried_forward_are_not_indexed() =>
        Dutch2026.ActualReturn2029.Calculate(new CapitalTaxYear { Return = 10_000m }, lossesCarriedForward: 1_000m, index: 2m)
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 5_400m, Tax: 1_917m, LossesCarriedForward: 0m));

    [Fact]
    public void The_index_raises_the_thresholds_of_a_deemed_return() =>
        Box3In2022.Calculate(new CapitalTaxYear { OpeningBalance = 400_000m }, index: 2m).Tax
            .ShouldBe(2m * 1_622.8562m);

    private static CapitalTax Wealth(decimal rate, decimal allowance = 0m) =>
        new() { Base = CapitalTaxBase.Wealth, Allowance = allowance, Brackets = Brackets.Flat(rate) };
}
