namespace InterestEngine.Data.Tests;

// The Dutch version of 2026 holds the figures of 2026 and the changes decided for later years, as known on 20 November
// 2026. The rules are compared with the ones written out in Dutch2026.
public class NetherlandsTests
{
    private static TaxSystem Netherlands => TaxSystemPresets.For(Country.Netherlands, 2026);

    public static TheoryData<int> Years => [2026, 2027, 2030, 2041, 2060];

    // A calendar year and the share of an imputed rent above the interest that is deducted again (Wet Hillen).
    public static TheoryData<int, decimal> ExcessImputedRentDeductions => new()
    {
        { 2026, 0.71867m },
        { 2027, 0.67067m },
        { 2030, 0.52667m },
        { 2035, 0.28667m },
        { 2040, 0.04667m },
        { 2041, 0m },
        { 2060, 0m },
    };

    public static TheoryData<AssetClass, int> Box3Until2028 =>
        Grid.Of(Enum.GetValues<AssetClass>(), [2026, 2027, 2028]);

    public static TheoryData<AssetClass, int> FinancialAssetsFrom2029 =>
        Grid.Of([AssetClass.Savings, AssetClass.Investments], [2029, 2030, 2060]);

    public static TheoryData<int> From2029 => [2029, 2030, 2060];

    public static TheoryData<int> Until2028 => [2026, 2027, 2028];

    [Fact]
    public void Is_one_instance() =>
        TaxSystemPresets.For(Country.Netherlands, 2026).ShouldBeSameAs(TaxSystemPresets.For(Country.Netherlands, 2026));

    [Fact]
    public void Is_valid() => Should.NotThrow(() => Netherlands.Validate());

    [Fact]
    public void Its_amounts_follow_inflation() => Netherlands.AmountsIndexation.ShouldBe(Indexation.Inflation);

    [Theory]
    [MemberData(nameof(Years))]
    public void Box_1_has_the_brackets_and_credits_of_2026(int year)
    {
        var rule = Netherlands.IncomeTaxIn(year).ShouldNotBeNull();

        rule.Brackets.ShouldBe(Dutch2026.Box1);
        rule.Credits.ShouldBe([Dutch2026.GeneralCredit, Dutch2026.LabourCredit]);
    }

    [Theory]
    [MemberData(nameof(Years))]
    public void From_the_state_pension_age_box_1_has_its_own_brackets_and_credits(int year)
    {
        var rule = Netherlands.IncomeTaxIn(year, atStatePensionAge: true).ShouldNotBeNull();

        rule.Brackets.ShouldBe(Dutch2026.Box1StatePensionAge);
        rule.Credits.ShouldBe([Dutch2026.GeneralCreditStatePensionAge, Dutch2026.ElderlyCredit]);
    }

    [Theory]
    [MemberData(nameof(ExcessImputedRentDeductions))]
    public void The_own_home_rules_lose_4_8_points_of_the_hillen_deduction_a_year_until_2041(int year, decimal share) =>
        (Netherlands.OwnHomeIn(year).ShouldNotBeNull() with { FromYear = null, UntilYear = null })
            .ShouldBe(Dutch2026.OwnHome with { ExcessImputedRentDeduction = share });

    [Theory]
    [MemberData(nameof(Box3Until2028))]
    public void Until_2028_box_3_taxes_a_deemed_return(AssetClass assetClass, int year)
    {
        var rule = Netherlands.CapitalTaxes(assetClass).Where(tax => tax.AppliesIn(year)).ShouldHaveSingleItem();

        (rule with { FromYear = null, UntilYear = null }).ShouldBe(assetClass == AssetClass.Savings
            ? Dutch2026.Box3Savings
            : Dutch2026.Box3OtherAssets);
    }

    [Theory]
    [MemberData(nameof(FinancialAssetsFrom2029))]
    public void From_2029_savings_and_investments_pay_tax_on_their_actual_return(AssetClass assetClass, int year)
    {
        var rule = Netherlands.CapitalTaxes(assetClass).Where(tax => tax.AppliesIn(year)).ShouldHaveSingleItem();

        (rule with { FromYear = null, UntilYear = null }).ShouldBe(Dutch2026.ActualReturn2029);
    }

    [Theory]
    [MemberData(nameof(From2029))]
    public void From_2029_real_estate_pays_tax_on_its_realized_gain(int year)
    {
        var rule = Netherlands.RealEstate.Where(tax => tax.AppliesIn(year)).ShouldHaveSingleItem();

        (rule with { FromYear = null, UntilYear = null }).ShouldBe(Dutch2026.CapitalGains2029);
    }

    [Fact]
    public void The_jaarruimte_is_30_percent_of_last_years_income_above_the_franchise() =>
        Jaarruimte(previousYearIncome: 60_000m).ShouldBe(12_248.4m);

    [Fact]
    public void The_jaarruimte_counts_last_years_income_up_to_137800() =>
        Jaarruimte(previousYearIncome: 200_000m).ShouldBe(35_588.4m);

    [Fact]
    public void The_jaarruimte_is_lowered_by_6_27_times_the_pension_accrual() =>
        Jaarruimte(previousYearIncome: 60_000m, pensionAccrual: 1_200m).ShouldBe(4_724.4m);

    [Fact]
    public void The_jaarruimte_is_never_negative()
    {
        Jaarruimte(previousYearIncome: 60_000m, pensionAccrual: 5_000m).ShouldBe(0m);
        Jaarruimte(previousYearIncome: 10_000m).ShouldBe(0m);
    }

    [Fact]
    public void The_jaarruimte_depends_on_last_years_income_not_this_years() =>
        Netherlands.PensionDeductionLimit.ShouldNotBeNull()(new DeductionLimitContext(
                Year: 2026,
                Income: 200_000m,
                PreviousYearIncome: 60_000m,
                PensionAccrual: 0m))
            .ShouldBe(12_248.4m);

    [Fact]
    public void A_deduction_of_12000_saves_4659_55_at_an_income_of_50000() =>
        TaxBenefitOfAMortgage(ownIncome: 50_000m).ShouldBe(4_659.548m);

    [Fact]
    public void At_an_income_of_100000_the_deduction_saves_37_56_percent() =>
        TaxBenefitOfAMortgage(ownIncome: 100_000m).ShouldBe(3_981.36m);

    [Fact]
    public void In_2026_box_3_on_100000_of_investments_comes_to_877_89() =>
        Netherlands.Investments.Single(tax => tax.AppliesIn(2026))
            .Calculate(new CapitalTaxYear { OpeningBalance = 100_000m, Return = 10_000m })
            .Tax.ShouldBe(877.8888m);

    [Fact]
    public void In_2029_a_return_of_10000_comes_to_2911() =>
        Netherlands.Investments.Single(tax => tax.AppliesIn(2029))
            .Calculate(new CapitalTaxYear { Return = 10_000m })
            .Tax.ShouldBe(2_911m);

    [Theory]
    [MemberData(nameof(Until2028))]
    public void Until_2028_debts_above_3800_count_with_a_deemed_return_of_2_70_percent(int year) =>
        (Netherlands.DebtsIn(year).ShouldNotBeNull() with { FromYear = null, UntilYear = null })
            .ShouldBe(Dutch2026.Box3Debts);

    [Theory]
    [MemberData(nameof(From2029))]
    public void From_2029_the_interest_on_every_debt_lowers_the_actual_return(int year) =>
        (Netherlands.DebtsIn(year).ShouldNotBeNull() with { FromYear = null, UntilYear = null })
            .ShouldBe(Dutch2026.Debts2029);

    // Two savings pots of €50,000, each below an allowance of its own, still pay together. A loan of €20,000 counts for
    // 16,200, which leaves 83,800 of capital, 24,443 of it above the allowance: the deemed return of 1,280 − 2.70 % ×
    // 16,200 counts for 24,443 / 83,800 of it.
    [Fact]
    public void In_2026_a_loan_of_20000_lowers_box_3_on_two_savings_pots_of_50000_from_187_28_to_88_48()
    {
        var items = new CapitalTaxItems { Holdings = [Savings(50_000m, 2_500m), Savings(50_000m, 2_500m)] };

        Netherlands.CapitalTaxOn(2026, items).Tax.ShouldBe(187.282944m);
        Netherlands.CapitalTaxOn(2026, items with { Debts = 20_000m, DebtInterest = 1_000m }).Tax
            .ShouldBeApproximately((1_280m - 437.4m) * 24_443m / 83_800m * 0.36m);
    }

    [Fact]
    public void In_2029_the_interest_on_a_loan_lowers_the_actual_return_on_savings() =>
        Netherlands.CapitalTaxOn(2029, new CapitalTaxItems
        {
            Holdings = [Savings(100_000m, 5_000m)],
            Debts = 20_000m,
            DebtInterest = 1_000m,
        }).ShouldBe(new CapitalTaxResult(TaxableAmount: 2_200m, Tax: 781m, LossesCarriedForward: 0m));

    /// <summary>A savings holding with its balance at the start of the year and its actual return.</summary>
    private static CapitalHolding Savings(decimal openingBalance, decimal actualReturn) =>
        new(AssetClass.Savings, new CapitalTaxYear { OpeningBalance = openingBalance, Return = actualReturn });

    /// <summary>The preset's jaarruimte in 2026 for an income that stays the same.</summary>
    private static decimal Jaarruimte(decimal previousYearIncome, decimal pensionAccrual = 0m) =>
        Netherlands.PensionDeductionLimit.ShouldNotBeNull()(
            new DeductionLimitContext(2026, previousYearIncome, previousYearIncome, pensionAccrual));

    /// <summary>
    /// What €12,000 of deductible interest on a home worth €400,000 saves in 2026, below the state pension age.
    /// </summary>
    private static decimal TaxBenefitOfAMortgage(decimal ownIncome)
    {
        var tax = Netherlands.IncomeTaxIn(2026).ShouldNotBeNull();
        var ownHome = Netherlands.OwnHomeIn(2026);

        var withHome = tax.Calculate(
            new IncomeTaxItems { OwnIncome = ownIncome, HomeValue = 400_000m, DeductibleInterest = 12_000m },
            ownHome);
        var withoutHome = tax.Calculate(new IncomeTaxItems { OwnIncome = ownIncome }, ownHome);
        return withoutHome.Tax - withHome.Tax;
    }
}
