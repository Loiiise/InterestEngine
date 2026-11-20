namespace InterestEngine.Tax.Tests;

// Brackets on the taxable income, minus credits. Round figures keep the values exact; OwnHomeTests covers the home.
public class IncomeTaxTests
{
    private static readonly Brackets TwoRates = [new(0m, 0.1m), new(10_000m, 0.2m)];

    /// <summary>A credit of 1,000 that phases out by 10 % of the income above 10,000.</summary>
    private static readonly TaxCredit PhasingOut = new() { Amount = 1_000m, Brackets = [new(0m, 0m), new(10_000m, -0.1m)] };

    [Fact]
    public void A_rule_has_no_credits_unless_set() => new IncomeTax { Brackets = TwoRates }.Credits.ShouldBeEmpty();

    [Fact]
    public void The_brackets_apply_to_the_own_income()
    {
        var result = Tax().Calculate(new IncomeTaxItems { OwnIncome = 15_000m });

        result.TaxableIncome.ShouldBe(15_000m);
        result.TaxBeforeCredits.ShouldBe(2_000m);
        result.Credits.ShouldBe(0m);
        result.Tax.ShouldBe(2_000m);
    }

    [Fact]
    public void Nothing_to_tax_gives_no_tax() => Tax().Calculate(default).ShouldBe(default(IncomeTaxResult));

    [Fact]
    public void Additions_are_taxed_on_top_of_the_own_income()
    {
        var result = Tax().Calculate(new IncomeTaxItems { OwnIncome = 15_000m, Additions = 5_000m });

        result.TaxableIncome.ShouldBe(20_000m);
        result.Tax.ShouldBe(3_000m);
    }

    [Fact]
    public void Deductions_lower_the_taxable_income()
    {
        var result = Tax().Calculate(new IncomeTaxItems { OwnIncome = 15_000m, Deductions = 5_000m });

        result.TaxableIncome.ShouldBe(10_000m);
        result.Tax.ShouldBe(1_000m);
    }

    [Fact]
    public void A_negative_taxable_income_is_not_taxed()
    {
        var result = Tax().Calculate(new IncomeTaxItems { OwnIncome = 15_000m, Deductions = 20_000m });

        result.TaxableIncome.ShouldBe(-5_000m);
        result.TaxBeforeCredits.ShouldBe(0m);
        result.Tax.ShouldBe(0m);
    }

    [Fact]
    public void Credits_are_subtracted()
    {
        var result = Tax(new TaxCredit { Amount = 300m }).Calculate(new IncomeTaxItems { OwnIncome = 15_000m });

        result.TaxBeforeCredits.ShouldBe(2_000m);
        result.Credits.ShouldBe(300m);
        result.Tax.ShouldBe(1_700m);
    }

    [Fact]
    public void Several_credits_add_up() =>
        Tax(new TaxCredit { Amount = 300m }, new TaxCredit { Amount = 200m })
            .Calculate(new IncomeTaxItems { OwnIncome = 15_000m }).Tax.ShouldBe(1_500m);

    [Fact]
    public void Credits_never_take_the_tax_below_0()
    {
        var result = Tax(new TaxCredit { Amount = 300m }).Calculate(new IncomeTaxItems { OwnIncome = 1_000m });

        result.TaxBeforeCredits.ShouldBe(100m);
        result.Credits.ShouldBe(100m);
        result.Tax.ShouldBe(0m);
    }

    [Fact]
    public void A_credit_on_the_taxable_income_follows_a_deduction()
    {
        var tax = Tax(PhasingOut);

        tax.Calculate(new IncomeTaxItems { OwnIncome = 15_000m }).Credits.ShouldBe(500m);
        tax.Calculate(new IncomeTaxItems { OwnIncome = 15_000m, Deductions = 5_000m }).Credits.ShouldBe(1_000m);
    }

    [Fact]
    public void A_credit_on_the_own_income_ignores_a_deduction()
    {
        var tax = Tax(PhasingOut with { Basis = TaxCreditBasis.OwnIncome });

        tax.Calculate(new IncomeTaxItems { OwnIncome = 15_000m }).Credits.ShouldBe(500m);
        tax.Calculate(new IncomeTaxItems { OwnIncome = 15_000m, Deductions = 5_000m }).Credits.ShouldBe(500m);
    }

    [Fact]
    public void A_credit_on_the_own_income_ignores_additions() =>
        Tax(PhasingOut with { Basis = TaxCreditBasis.OwnIncome })
            .Calculate(new IncomeTaxItems { OwnIncome = 10_000m, Additions = 5_000m }).Credits.ShouldBe(1_000m);

    [Fact]
    public void The_index_raises_the_thresholds_and_the_credits()
    {
        var result = Tax(new TaxCredit { Amount = 300m })
            .Calculate(new IncomeTaxItems { OwnIncome = 30_000m }, index: 2m);

        result.TaxBeforeCredits.ShouldBe(4_000m);
        result.Credits.ShouldBe(600m);
        result.Tax.ShouldBe(3_400m);
    }

    [Fact]
    public void Without_own_home_rules_the_home_does_not_count()
    {
        var result = Tax().Calculate(new IncomeTaxItems
        {
            OwnIncome = 15_000m,
            HomeValue = 400_000m,
            DeductibleInterest = 12_000m,
        });

        result.ImputedRent.ShouldBe(0m);
        result.OwnHomeIncome.ShouldBe(0m);
        result.TaxableIncome.ShouldBe(15_000m);
        result.Tax.ShouldBe(2_000m);
    }

    [Fact]
    public void The_2026_rules_tax_an_income_of_50000_at_10859_59()
    {
        var result = Dutch2026.IncomeTax.Calculate(new IncomeTaxItems { OwnIncome = 50_000m });

        result.TaxBeforeCredits.ShouldBe(18_076.2177m);
        result.Credits.ShouldBe(7_216.63078m);
        result.Tax.ShouldBe(10_859.58692m);
    }

    [Fact]
    public void The_2026_rules_tax_an_income_of_100000_at_37289_03() =>
        Dutch2026.IncomeTax.Calculate(new IncomeTaxItems { OwnIncome = 100_000m }).Tax.ShouldBe(37_289.0318m);

    [Fact]
    public void From_the_state_pension_age_the_2026_rules_tax_30000_at_1740_43()
    {
        var result = Dutch2026.IncomeTaxStatePensionAge.Calculate(new IncomeTaxItems { OwnIncome = 30_000m });

        result.TaxBeforeCredits.ShouldBe(5_355m);
        result.Credits.ShouldBe(3_614.5652m);
        result.Tax.ShouldBe(1_740.4348m);
    }

    [Fact]
    public void An_indexed_calculation_on_indexed_amounts_comes_to_as_much_more() =>
        Dutch2026.IncomeTax.Calculate(new IncomeTaxItems { OwnIncome = 55_000m }, index: 1.1m).Tax
            .ShouldBeApproximately(1.1m * 10_859.58692m);

    /// <summary>10 % up to 10,000 and 20 % above, with the given credits.</summary>
    private static IncomeTax Tax(params TaxCredit[] credits) => new() { Brackets = TwoRates, Credits = credits };
}
