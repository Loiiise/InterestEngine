namespace InterestEngine.Mortgage.Tests;

// A mortgage is untaxed unless a taxation is set; without one, the home value and the interest deduction months change
// nothing. The settings are checked when the calculator is created.
public class TaxOptionsTests
{
    public static TheoryData<RepaymentType, bool> Runs => Grid.Of(Enum.GetValues<RepaymentType>(), [false, true]);

    [Fact]
    public void A_mortgage_is_untaxed_unless_set()
    {
        var options = Mortgages.Options(RepaymentType.Annuity, 0.04m);

        options.Taxation.ShouldBeNull();
        options.HomeValue.ShouldBe(0m);
        options.HomeValueIndexation.ShouldBe(Indexation.Inflation);
        options.InterestDeductionMonths.ShouldBeNull();
        Mortgages.Part(50_000m, RepaymentType.Linear, 0.04m).InterestDeductionMonths.ShouldBeNull();
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void An_untaxed_mortgage_reports_no_tax(RepaymentType repaymentType, bool withAdditionalPart)
    {
        var results = Mortgages.Calculator(
                repaymentType,
                0.045m,
                termInMonths: 24,
                annualInflationRate: 0.02m,
                additionalParts: withAdditionalPart ? [Mortgages.Part(50_000m, RepaymentType.Annuity, 0.05m)] : null)
            .CalculatePeriods(250_000m, 36);

        results.ShouldAllBe(result =>
            result.DeductibleInterest == default(Amount)
            && result.ImputedRent == default(Amount)
            && result.ExcessImputedRentDeduction == default(Amount)
            && result.TaxBenefit == default(Amount)
            && result.TotalTaxBenefit == default(Amount)
            && result.NetPayment == result.Payment
            && result.TotalNetPayments == result.TotalPayments);
    }

    [Fact]
    public void A_home_value_and_interest_deduction_months_without_a_taxation_change_nothing()
    {
        var options = Mortgages.Options(
            RepaymentType.InterestOnly,
            0.04m,
            additionalParts: [Mortgages.Part(50_000m, RepaymentType.Annuity, 0.05m)]);
        var withSettings = options with
        {
            InterestDeductionMonths = 120,
            HomeValue = 400_000m,
            HomeValueIndexation = Indexation.None,
            AdditionalParts = [Mortgages.Part(50_000m, RepaymentType.Annuity, 0.05m) with { InterestDeductionMonths = 0 }],
        };

        new MortgageCalculator(withSettings).CalculatePeriods(250_000m, 24)
            .ShouldBe(new MortgageCalculator(options).CalculatePeriods(250_000m, 24));
    }

    [Fact]
    public void Accepts_no_interest_deduction_months() =>
        Should.NotThrow(() => new MortgageCalculator(
            Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)) with { InterestDeductionMonths = 0 }));

    [Fact]
    public void Rejects_negative_interest_deduction_months() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new MortgageCalculator(
            Taxes.InterestOnly() with { InterestDeductionMonths = -1 }));

    [Fact]
    public void Rejects_negative_interest_deduction_months_of_an_additional_part() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new MortgageCalculator(Mortgages.Options(
            RepaymentType.Annuity,
            0.04m,
            additionalParts: [Mortgages.Part(50_000m, RepaymentType.Annuity, 0.04m) with { InterestDeductionMonths = -1 }])));

    [Fact]
    public void Rejects_a_negative_home_value() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new MortgageCalculator(
            Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m), homeValue: -1m)));

    [Fact]
    public void Rejects_an_invalid_taxation() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new MortgageCalculator(
            Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)).WithTaxation(taxation => taxation with { StartYear = 0 })));

    [Fact]
    public void Rejects_a_taxation_without_a_tax_system() =>
        Should.Throw<ArgumentException>(() => new MortgageCalculator(
            Taxes.InterestOnly().TaxedWith(Taxes.Flat(0.4m)).WithTaxation(taxation => taxation with { System = null! })));

    [Fact]
    public void Rejects_an_invalid_tax_system() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new MortgageCalculator(
            Taxes.InterestOnly().TaxedWith(Taxes.Flat(1.5m))));

    [Fact]
    public void The_scenario_calculator_checks_the_taxation_too() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new ScenarioMortgageCalculator(
            Taxes.InterestOnly().TaxedWith(Taxes.Flat(1.5m))));
}
