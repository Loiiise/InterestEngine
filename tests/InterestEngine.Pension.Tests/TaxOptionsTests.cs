namespace InterestEngine.Pension.Tests;

// A pension is untaxed unless a taxation is set, and its alternative holds investments unless set otherwise. The
// settings are checked when the calculator is created.
public class TaxOptionsTests
{
    public static TheoryData<int, int> Terms => Grid.Of([0, 1, 20], [1, 15]);

    [Fact]
    public void A_pension_is_untaxed_unless_set()
    {
        var options = Pensions.Options(0.05m, accumulationYears: 10, payoutYears: 10);

        options.Taxation.ShouldBeNull();
        options.AlternativeAssetClass.ShouldBe(AssetClass.Investments);
    }

    [Theory]
    [MemberData(nameof(Terms))]
    public void An_untaxed_pension_reports_no_tax(int accumulationYears, int payoutYears)
    {
        var results = Pensions.Calculator(
                0.05m,
                accumulationYears,
                payoutYears,
                contribution: 2_400m,
                annualContributionIncrease: 0.02m,
                annualInflationRate: 0.02m)
            .CalculatePeriods(25_000m, accumulationYears + payoutYears + 2);

        foreach (var result in results)
        {
            result.DeductedContribution.ShouldBe(default(Amount));
            result.TaxRefund.ShouldBe(default(Amount));
            result.NetContribution.ShouldBe(result.Contribution);
            result.PayoutTax.ShouldBe(default(Amount));
            result.NetPayout.ShouldBe(result.Payout);
            result.TotalTaxRefunds.ShouldBe(default(Amount));
            result.TotalPayoutTax.ShouldBe(default(Amount));
            result.TotalNetPayouts.ShouldBe(result.TotalPayouts);
            result.Advantage.ShouldBe(default(Amount));
            result.Alternative.Tax.ShouldBe(default(Amount));
            result.Alternative.TotalTax.ShouldBe(default(Amount));
            result.Alternative.NetPayout.ShouldBe(result.Alternative.Payout);
            result.Alternative.TotalNetPayouts.ShouldBe(result.Alternative.TotalPayouts);
            result.Alternative.DeferredTax.ShouldBe(default(Amount));
            result.Alternative.TaxPosition.ShouldBeNull();
        }
    }

    [Fact]
    public void An_alternative_asset_class_without_a_taxation_changes_nothing()
    {
        var options = Pensions.Options(0.05m, accumulationYears: 5, payoutYears: 5, contribution: 1_000m);

        new PensionCalculator(options with { AlternativeAssetClass = AssetClass.Savings }).CalculatePeriods(10_000m, 10)
            .ShouldBe(new PensionCalculator(options).CalculatePeriods(10_000m, 10));
    }

    [Fact]
    public void Rejects_an_undefined_alternative_asset_class() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new PensionCalculator(
            Pensions.Options(0.05m, accumulationYears: 5, payoutYears: 5) with { AlternativeAssetClass = (AssetClass)42 }));

    [Fact]
    public void Rejects_an_invalid_taxation() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new PensionCalculator(
            Pensions.Options(0.05m, accumulationYears: 5, payoutYears: 5)
                .TaxedWith(Taxes.Flat(0.4m))
                .WithTaxation(taxation => taxation with { StartYear = 0 })));

    [Fact]
    public void Rejects_a_taxation_without_a_tax_system() =>
        Should.Throw<ArgumentException>(() => new PensionCalculator(
            Pensions.Options(0.05m, accumulationYears: 5, payoutYears: 5)
                .TaxedWith(Taxes.Flat(0.4m))
                .WithTaxation(taxation => taxation with { System = null! })));

    [Fact]
    public void Rejects_an_invalid_tax_system() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new PensionCalculator(
            Pensions.Options(0.05m, accumulationYears: 5, payoutYears: 5).TaxedWith(Taxes.Flat(1.5m))));

    [Fact]
    public void The_scenario_calculator_checks_the_taxation_too() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new ScenarioPensionCalculator(
            Pensions.Options(0.05m, accumulationYears: 5, payoutYears: 5).TaxedWith(Taxes.Flat(1.5m))));
}
