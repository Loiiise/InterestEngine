namespace InterestEngine.Data.Tests;

// The Dutch file holds two versions. 2026 is the preset InterestEngine.Tax built in code, unchanged: every rule and the
// jaarruimte come out exactly the same. 2025 holds the figures of 2025 as known at its start: the final box 3 figures,
// the Wet Hillen still on its first schedule, and no new box 3 yet, so its rules go on in later years.
public class NetherlandsVersionsTests
{
    private static TaxSystem Netherlands2025 => TaxSystemPresets.For(Country.Netherlands, 2025);

    public static TheoryData<int> YearsFrom2025 => [2025, 2026, 2029, 2048, 2060];

    // A calendar year and the Wet Hillen share of the version of 2025: 3⅓ percentage points less every year from 2019.
    public static TheoryData<int, decimal> Hillen2025 => new()
    {
        { 2025, 0.76667m },
        { 2026, 0.73333m },
        { 2027, 0.70m },
        { 2030, 0.60m },
        { 2040, 0.26667m },
        { 2047, 0.03333m },
        { 2048, 0m },
        { 2060, 0m },
    };

    public static TheoryData<AssetClass, int> AssetClassesFrom2025 =>
        Grid.Of(Enum.GetValues<AssetClass>(), [2025, 2028, 2029, 2060]);

    [Fact]
    public void The_version_of_2026_has_every_rule_of_the_preset_it_replaces() =>
        TaxSystemPresets.For(Country.Netherlands, 2026).ShouldHaveTheRulesOf(Preset2026.System);

    [Fact]
    public void The_jaarruimte_of_2026_is_the_formula_the_preset_had() =>
        TaxSystemPresets.For(Country.Netherlands, 2026).ShouldHaveTheLimitOf(Preset2026.Jaarruimte);

    [Fact]
    public void The_version_of_2026_names_its_credits()
    {
        var rules = TaxSystemPresets.Version(Country.Netherlands, 2026).Rules;

        rules.IncomeTax[0].Credits.Select(credit => credit.Name).ShouldBe(["Algemene heffingskorting", "Arbeidskorting"]);
        rules.IncomeTaxFromStatePensionAge[0].Credits.Select(credit => credit.Name)
            .ShouldBe(["Algemene heffingskorting", "Ouderenkorting"]);
    }

    [Fact]
    public void The_version_of_2025_was_known_at_the_start_of_2025() =>
        TaxSystemPresets.Version(Country.Netherlands, 2025).KnownOn.ShouldBe(new DateOnly(2025, 1, 1));

    [Fact]
    public void Its_notes_are_in_english_and_dutch() =>
        TaxSystemPresets.Version(Country.Netherlands, 2025).Notes
            .ShouldAllBe(note => note.En.Length > 0 && !string.IsNullOrWhiteSpace(note.Nl));

    [Theory]
    [MemberData(nameof(YearsFrom2025))]
    public void In_2025_box_1_has_the_brackets_and_credits_of_2025(int year)
    {
        var rule = Netherlands2025.IncomeTaxIn(year).ShouldNotBeNull();

        rule.Brackets.ShouldBe(Dutch2025.Box1);
        rule.Credits.ShouldBe([Dutch2025.GeneralCredit, Dutch2025.LabourCredit]);
    }

    [Theory]
    [MemberData(nameof(YearsFrom2025))]
    public void In_2025_box_1_from_the_state_pension_age_has_its_own_brackets_and_credits(int year)
    {
        var rule = Netherlands2025.IncomeTaxIn(year, atStatePensionAge: true).ShouldNotBeNull();

        rule.Brackets.ShouldBe(Dutch2025.Box1StatePensionAge);
        rule.Credits.ShouldBe([Dutch2025.GeneralCreditStatePensionAge, Dutch2025.ElderlyCredit]);
    }

    [Theory]
    [MemberData(nameof(Hillen2025))]
    public void In_2025_the_wet_hillen_still_goes_down_3_and_a_third_points_a_year_until_2048(int year, decimal share) =>
        (Netherlands2025.OwnHomeIn(year).ShouldNotBeNull() with { FromYear = null, UntilYear = null })
            .ShouldBe(Dutch2025.OwnHome with { ExcessImputedRentDeduction = share });

    [Theory]
    [MemberData(nameof(AssetClassesFrom2025))]
    public void In_2025_box_3_taxes_a_deemed_return_in_every_later_year(AssetClass assetClass, int year)
    {
        var rule = Netherlands2025.CapitalTaxes(assetClass).Where(tax => tax.AppliesIn(year)).ShouldHaveSingleItem();

        (rule with { FromYear = null, UntilYear = null }).ShouldBe(assetClass == AssetClass.Savings
            ? Dutch2025.Box3Savings
            : Dutch2025.Box3OtherAssets);
    }

    [Theory]
    [MemberData(nameof(YearsFrom2025))]
    public void In_2025_debts_above_3800_count_with_a_deemed_return_of_2_70_percent(int year) =>
        (Netherlands2025.DebtsIn(year).ShouldNotBeNull() with { FromYear = null, UntilYear = null })
            .ShouldBe(Dutch2025.Box3Debts);

    // 30 % of what last year's income leaves above the AOW-franchise of €18,475, up to €137,800, less 6.27 × the accrual.
    [Theory]
    [InlineData(60_000, 0, 12_457.5)]
    [InlineData(200_000, 0, 35_797.5)]
    [InlineData(60_000, 1_200, 4_933.5)]
    [InlineData(60_000, 5_000, 0)]
    [InlineData(15_000, 0, 0)]
    public void The_jaarruimte_of_2025(decimal previousYearIncome, decimal pensionAccrual, decimal limit) =>
        Netherlands2025.PensionDeductionLimit.ShouldNotBeNull()(
                new DeductionLimitContext(2025, previousYearIncome, previousYearIncome, pensionAccrual))
            .ShouldBe(limit);

    [Fact]
    public void Its_amounts_follow_inflation() => Netherlands2025.AmountsIndexation.ShouldBe(Indexation.Inflation);
}
