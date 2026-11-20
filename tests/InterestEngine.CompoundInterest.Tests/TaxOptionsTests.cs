namespace InterestEngine.CompoundInterest.Tests;

// A pot is untaxed unless a taxation is set. A taxed pot needs an asset class, and its taxation is checked when the
// calculator is created.
public class TaxOptionsTests
{
    public static TheoryData<Period, ContributionTiming> PeriodsAndTimings =>
        Grid.Of(Enum.GetValues<Period>(), Enum.GetValues<ContributionTiming>());

    [Fact]
    public void A_pot_is_untaxed_unless_set()
    {
        var options = Calculators.Options(0.05m);

        options.Taxation.ShouldBeNull();
        options.AssetClass.ShouldBeNull();
    }

    [Theory]
    [MemberData(nameof(PeriodsAndTimings))]
    public void An_untaxed_pot_reports_no_tax(Period period, ContributionTiming timing)
    {
        var results = Calculators.Calculator(
                0.05m,
                period,
                contribution: -50m,
                timing: timing,
                annualInflationRate: 0.02m)
            .CalculatePeriods(1_000m, 3 * period.PeriodsPerYear());

        results.ShouldAllBe(result =>
            result.Tax == default(Amount)
            && result.TotalTax == default(Amount)
            && result.DeferredTax == default(Amount)
            && result.TaxPosition == null);
    }

    [Fact]
    public void An_asset_class_without_a_taxation_changes_nothing()
    {
        var options = Calculators.Options(0.05m, Period.Month, contribution: 100m);

        new CompoundInterestCalculator(options with { AssetClass = AssetClass.Savings }).CalculatePeriods(1_000m, 24)
            .ShouldBe(new CompoundInterestCalculator(options).CalculatePeriods(1_000m, 24));
    }

    [Fact]
    public void A_taxed_pot_needs_an_asset_class() =>
        Should.Throw<ArgumentException>(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m) with { Taxation = Taxes.OfInvestments(Taxes.Wealth(0.01m)) }));

    [Fact]
    public void Rejects_an_undefined_asset_class() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m).TaxedWith(Taxes.Wealth(0.01m)) with { AssetClass = (AssetClass)42 }));

    [Fact]
    public void Rejects_an_invalid_taxation() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m) with
            {
                Taxation = Taxes.OfInvestments(Taxes.Wealth(0.01m)) with { StartYear = 0 },
                AssetClass = AssetClass.Investments,
            }));

    [Fact]
    public void Rejects_an_invalid_tax_system() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m).TaxedWith(Taxes.Wealth(1.5m))));

    [Fact]
    public void The_scenario_calculator_checks_the_taxation_too() =>
        Should.Throw<ArgumentException>(() => new ScenarioCompoundInterestCalculator(
            Calculators.Options(0.05m) with { Taxation = Taxes.OfInvestments(Taxes.Wealth(0.01m)) }));

    [Fact]
    public void A_pot_whose_asset_class_has_no_taxes_pays_none()
    {
        var options = Calculators.Options(0.05m, Period.Month, contribution: 100m, annualInflationRate: 0.02m);

        var taxed = new CompoundInterestCalculator(options.TaxedWith(Taxes.Wealth(0.01m)) with
            {
                AssetClass = AssetClass.Savings,
            })
            .CalculatePeriods(1_000m, 36);
        var untaxed = new CompoundInterestCalculator(options).CalculatePeriods(1_000m, 36);

        taxed.Select(result => result.ClosingBalance).ShouldBe(untaxed.Select(result => result.ClosingBalance));
        taxed.ShouldAllBe(result => result.Tax == default(Amount) && result.TaxPosition != null);
    }
}
