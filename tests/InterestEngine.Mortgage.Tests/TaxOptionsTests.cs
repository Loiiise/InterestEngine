namespace InterestEngine.Mortgage.Tests;

// A mortgage is untaxed unless a taxation is set. Without one it still reports the interest that is deductible, so the
// interest deduction months decide that and nothing else, and the home value changes nothing but the home value and the
// equity reported. The settings are checked when the calculator is created.
public class TaxOptionsTests
{
    public static TheoryData<MortgageRepaymentType, bool> Runs => Grid.Of(Enum.GetValues<MortgageRepaymentType>(), [false, true]);

    [Fact]
    public void A_mortgage_is_untaxed_unless_set()
    {
        var options = Mortgages.Options(MortgageRepaymentType.Annuity, 0.04m);

        options.Taxation.ShouldBeNull();
        options.HomeValue.ShouldBe(0m);
        options.HomeValueIndexation.ShouldBe(Indexation.Inflation);
        options.InterestDeductionMonths.ShouldBeNull();
        Mortgages.Part(50_000m, MortgageRepaymentType.Linear, 0.04m).InterestDeductionMonths.ShouldBeNull();
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void An_untaxed_mortgage_reports_no_tax(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var results = Mortgages.Calculator(
                repaymentType,
                0.045m,
                termInMonths: 24,
                annualInflationRate: 0.02m,
                additionalParts: withAdditionalPart ? [Mortgages.Part(50_000m, MortgageRepaymentType.Annuity, 0.05m)] : null)
            .CalculatePeriods(250_000m, 36);

        results.ShouldAllBe(result =>
            result.ImputedRent == default(Amount)
            && result.ExcessImputedRentDeduction == default(Amount)
            && result.TaxBenefit == default(Amount)
            && result.TotalTaxBenefit == default(Amount)
            && result.NetPayment == result.Payment
            && result.TotalNetPayments == result.TotalPayments);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void An_untaxed_mortgage_reports_the_same_deductible_interest_as_a_taxed_one(
        MortgageRepaymentType repaymentType,
        bool withAdditionalPart)
    {
        var options = Mortgages.Options(
            repaymentType,
            0.045m,
            termInMonths: 24,
            annualInflationRate: 0.02m,
            additionalParts: withAdditionalPart ? [Mortgages.Part(50_000m, MortgageRepaymentType.Annuity, 0.05m)] : null);

        var untaxed = new MortgageCalculator(options).CalculatePeriods(250_000m, 36);
        var taxed = new MortgageCalculator(options.TaxedWith(Taxes.Flat(0.4m))).CalculatePeriods(250_000m, 36);

        untaxed.Select(result => result.DeductibleInterest).ShouldBe(taxed.Select(result => result.DeductibleInterest));
    }

    [Fact]
    public void An_untaxed_mortgage_reports_the_interest_of_its_deductible_parts()
    {
        var results = Mortgages.Calculator(
                MortgageRepaymentType.Annuity,
                0.04m,
                additionalParts: [Mortgages.Part(50_000m, MortgageRepaymentType.InterestOnly, 0.05m)])
            .CalculatePeriods(250_000m, 24);

        results.ShouldAllBe(result => result.DeductibleInterest == result.Parts[0].Interest);
    }

    [Fact]
    public void A_home_value_without_a_taxation_changes_only_the_home_value_and_the_equity()
    {
        var options = Mortgages.Options(
            MortgageRepaymentType.InterestOnly,
            0.04m,
            additionalParts: [Mortgages.Part(50_000m, MortgageRepaymentType.Annuity, 0.05m)]);
        var withHomeValue = options with { HomeValue = 400_000m, HomeValueIndexation = Indexation.None };

        new MortgageCalculator(withHomeValue).CalculatePeriods(250_000m, 24)
            .Select(result => result with { HomeValue = default, Equity = default })
            .ShouldBe(new MortgageCalculator(options).CalculatePeriods(250_000m, 24)
                .Select(result => result with { HomeValue = default, Equity = default }));
    }

    [Fact]
    public void Interest_deduction_months_without_a_taxation_change_only_the_deductible_interest()
    {
        var options = Mortgages.Options(
            MortgageRepaymentType.InterestOnly,
            0.04m,
            additionalParts: [Mortgages.Part(50_000m, MortgageRepaymentType.Annuity, 0.05m)]);
        var withMonths = options with
        {
            InterestDeductionMonths = 120,
            AdditionalParts = [Mortgages.Part(50_000m, MortgageRepaymentType.Annuity, 0.05m) with { InterestDeductionMonths = 0 }],
        };

        var results = new MortgageCalculator(withMonths).CalculatePeriods(250_000m, 24);

        results.ShouldAllBe(result => result.DeductibleInterest == result.Parts[0].Interest);
        results.Select(result => result with { DeductibleInterest = default })
            .ShouldBe(new MortgageCalculator(options).CalculatePeriods(250_000m, 24)
                .Select(result => result with { DeductibleInterest = default }));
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
            MortgageRepaymentType.Annuity,
            0.04m,
            additionalParts: [Mortgages.Part(50_000m, MortgageRepaymentType.Annuity, 0.04m) with { InterestDeductionMonths = -1 }])));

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
