namespace InterestEngine.Tax.Tests;

// The contributions on the own income are charged beside the tax and count in it, and the deductible share of them
// lowers the taxable income, as the income deductions do. A flat 40 % and a contribution of 10 % up to 50,000 keep the
// figures round.
public class ContributionsInIncomeTaxTests
{
    private static readonly SocialContribution TenPercentUpTo50000 = new() { Brackets = [new(0m, 0.1m), new(50_000m, 0m)] };

    /// <summary>3,000, less 10 % of the income above 30,000.</summary>
    private static readonly TaxCredit PhasingOut = new() { Amount = 3_000m, Brackets = [new(0m, 0m), new(30_000m, -0.1m)] };

    [Fact]
    public void A_rule_has_no_contributions_or_income_deductions_unless_set()
    {
        var tax = new IncomeTax { Brackets = Brackets.Flat(0.4m) };

        tax.Contributions.ShouldBeEmpty();
        tax.IncomeDeductions.ShouldBeEmpty();
    }

    [Fact]
    public void A_contribution_is_charged_beside_the_tax_and_counts_in_it()
    {
        var result = Flat(TenPercentUpTo50000).Calculate(new IncomeTaxItems { OwnIncome = 40_000m });

        result.Contributions.ShouldBe(4_000m);
        result.TaxableIncome.ShouldBe(40_000m);
        result.TaxBeforeCredits.ShouldBe(16_000m);
        result.Tax.ShouldBe(20_000m);
    }

    [Fact]
    public void A_contribution_stops_at_its_ceiling() =>
        Flat(TenPercentUpTo50000).Calculate(new IncomeTaxItems { OwnIncome = 80_000m }).Contributions.ShouldBe(5_000m);

    [Fact]
    public void Several_contributions_add_up() =>
        Flat(TenPercentUpTo50000, new SocialContribution { Brackets = Brackets.Flat(0.02m) })
            .Calculate(new IncomeTaxItems { OwnIncome = 40_000m })
            .Contributions.ShouldBe(4_800m);

    [Theory]
    [InlineData(1, 36_000, 18_400)]
    [InlineData(0.5, 38_000, 19_200)]
    [InlineData(0, 40_000, 20_000)]
    public void The_deductible_share_of_a_contribution_lowers_the_taxable_income(decimal share, decimal taxable, decimal tax)
    {
        var result = Flat(TenPercentUpTo50000 with { DeductibleShare = share }).Calculate(new IncomeTaxItems { OwnIncome = 40_000m });

        result.Contributions.ShouldBe(4_000m);
        result.TaxableIncome.ShouldBe(taxable);
        result.Tax.ShouldBe(tax);
    }

    [Fact]
    public void Contributions_are_charged_on_the_own_income_alone()
    {
        var result = Flat(TenPercentUpTo50000).Calculate(new IncomeTaxItems { OwnIncome = 40_000m, Additions = 10_000m });

        result.Contributions.ShouldBe(4_000m);
        result.Tax.ShouldBe(24_000m);
    }

    [Fact]
    public void Credits_never_take_off_the_contributions()
    {
        var tax = new IncomeTax
        {
            Brackets = Brackets.Flat(0.4m),
            Credits = [new TaxCredit { Amount = 50_000m }],
            Contributions = [TenPercentUpTo50000],
        };

        var result = tax.Calculate(new IncomeTaxItems { OwnIncome = 40_000m });

        result.Credits.ShouldBe(16_000m);
        result.Tax.ShouldBe(4_000m);
    }

    [Fact]
    public void A_credit_on_the_taxable_income_sees_what_the_contributions_take_off_it()
    {
        var tax = new IncomeTax
        {
            Brackets = Brackets.Flat(0.4m),
            Credits = [PhasingOut],
            Contributions = [TenPercentUpTo50000 with { DeductibleShare = 1m }],
        };

        tax.Calculate(new IncomeTaxItems { OwnIncome = 40_000m }).Credits.ShouldBe(2_400m);
    }

    [Fact]
    public void A_credit_on_the_own_income_doesnt()
    {
        var tax = new IncomeTax
        {
            Brackets = Brackets.Flat(0.4m),
            Credits = [PhasingOut with { Basis = TaxCreditBasis.OwnIncome }],
            Contributions = [TenPercentUpTo50000 with { DeductibleShare = 1m }],
        };

        tax.Calculate(new IncomeTaxItems { OwnIncome = 40_000m }).Credits.ShouldBe(2_000m);
    }

    [Fact]
    public void An_income_deduction_lowers_the_taxable_income()
    {
        var tax = new IncomeTax { Brackets = Brackets.Flat(0.4m), IncomeDeductions = [new IncomeDeduction { Amount = 1_230m }] };

        var result = tax.Calculate(new IncomeTaxItems { OwnIncome = 40_000m });

        result.IncomeDeductions.ShouldBe(1_230m);
        result.TaxableIncome.ShouldBe(38_770m);
        result.Contributions.ShouldBe(0m);
        result.Tax.ShouldBe(15_508m);
    }

    [Fact]
    public void Several_income_deductions_add_up()
    {
        var tax = new IncomeTax
        {
            Brackets = Brackets.Flat(0.4m),
            IncomeDeductions = [new IncomeDeduction { Amount = 1_230m }, new IncomeDeduction { Brackets = Brackets.Flat(0.1m) }],
        };

        tax.Calculate(new IncomeTaxItems { OwnIncome = 40_000m }).IncomeDeductions.ShouldBe(5_230m);
    }

    [Fact]
    public void Contributions_and_income_deductions_follow_the_index()
    {
        var tax = new IncomeTax
        {
            Brackets = Brackets.Flat(0.4m),
            Contributions = [TenPercentUpTo50000],
            IncomeDeductions = [new IncomeDeduction { Amount = 1_230m }],
        };

        var result = tax.Calculate(new IncomeTaxItems { OwnIncome = 80_000m }, index: 1.1m);

        result.Contributions.ShouldBe(5_500m);
        result.IncomeDeductions.ShouldBe(1_353m);
    }

    [Fact]
    public void What_an_engine_deducts_still_saves_the_rate_of_its_bracket()
    {
        var tax = Flat(TenPercentUpTo50000 with { DeductibleShare = 1m });

        var without = tax.Calculate(new IncomeTaxItems { OwnIncome = 40_000m });
        var with = tax.Calculate(new IncomeTaxItems { OwnIncome = 40_000m, Deductions = 5_000m });

        (without.Tax - with.Tax).ShouldBe(2_000m);
    }

    // 30 % up to 40,000 and 50 % above, and a contribution of 5,000 deducted in full: 45,000 before the home. Interest of
    // 10,000 takes it down to 35,000; the 5,000 of it in the bracket of 50 % saves only 30 %, so 1,000 comes back.
    [Fact]
    public void The_cap_on_a_deduction_for_the_own_home_counts_from_the_income_after_the_contributions()
    {
        var tax = new IncomeTax
        {
            Brackets = [new(0m, 0.3m), new(40_000m, 0.5m)],
            Contributions = [TenPercentUpTo50000 with { DeductibleShare = 1m }],
        };

        var result = tax.Calculate(
            new IncomeTaxItems { OwnIncome = 50_000m, DeductibleInterest = 10_000m },
            new OwnHomeTax { MaximumDeductionRate = 0.3m });

        result.TaxableIncome.ShouldBe(35_000m);
        result.DeductionCapSurcharge.ShouldBe(1_000m);
        result.TaxBeforeCredits.ShouldBe(11_500m);
        result.Tax.ShouldBe(16_500m);
    }

    [Fact]
    public void Income_taxes_with_equal_contributions_and_deductions_built_apart_are_equal()
    {
        static IncomeTax Build() => new()
        {
            Brackets = Brackets.Flat(0.4m),
            Contributions = [new SocialContribution { Brackets = [new(0m, 0.1m), new(50_000m, 0m)], DeductibleShare = 1m }],
            IncomeDeductions = [new IncomeDeduction { Amount = 1_230m }],
        };

        Build().ShouldBe(Build());
        Build().GetHashCode().ShouldBe(Build().GetHashCode());
    }

    [Fact]
    public void Income_taxes_with_other_contributions_or_deductions_are_not_equal()
    {
        var tax = new IncomeTax { Brackets = Brackets.Flat(0.4m) };

        (tax with { Contributions = [TenPercentUpTo50000] }).ShouldNotBe(tax);
        (tax with { IncomeDeductions = [new IncomeDeduction { Amount = 1_230m }] }).ShouldNotBe(tax);
        (tax with { Contributions = [TenPercentUpTo50000] }).ShouldNotBe(tax with { Contributions = [TenPercentUpTo50000 with { DeductibleShare = 1m }] });
    }

    /// <summary>A flat 40 % with the given contributions.</summary>
    private static IncomeTax Flat(params SocialContribution[] contributions) =>
        new() { Brackets = Brackets.Flat(0.4m), Contributions = contributions };
}
