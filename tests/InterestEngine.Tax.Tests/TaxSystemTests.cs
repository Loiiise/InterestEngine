namespace InterestEngine.Tax.Tests;

// A tax system is a timeline of rules; it picks the rules that apply in a calendar year.
public class TaxSystemTests
{
    private static readonly IncomeTax UntilThe2028Reform = new() { UntilYear = 2027, Brackets = Brackets.Flat(0.3m) };

    private static readonly IncomeTax AfterThe2028Reform = new() { FromYear = 2028, Brackets = Brackets.Flat(0.4m) };

    private static readonly IncomeTax AtStatePensionAge = new() { Brackets = Brackets.Flat(0.2m) };

    public static TheoryData<AssetClass> AssetClasses => [.. Enum.GetValues<AssetClass>()];

    [Fact]
    public void A_new_system_taxes_nothing()
    {
        var system = new TaxSystem();

        system.IncomeTax.ShouldBeEmpty();
        system.IncomeTaxFromStatePensionAge.ShouldBeEmpty();
        system.OwnHome.ShouldBeEmpty();
        system.Savings.ShouldBeEmpty();
        system.Investments.ShouldBeEmpty();
        system.RealEstate.ShouldBeEmpty();
        system.PensionDeductionLimit.ShouldBeNull();
    }

    [Fact]
    public void The_amounts_follow_inflation_unless_set() =>
        new TaxSystem().AmountsIndexation.ShouldBe(Indexation.Inflation);

    [Fact]
    public void The_income_tax_of_a_year_is_the_rule_that_applies_in_it()
    {
        var system = new TaxSystem { IncomeTax = [UntilThe2028Reform, AfterThe2028Reform] };

        system.IncomeTaxIn(2026).ShouldBeSameAs(UntilThe2028Reform);
        system.IncomeTaxIn(2027).ShouldBeSameAs(UntilThe2028Reform);
        system.IncomeTaxIn(2028).ShouldBeSameAs(AfterThe2028Reform);
        system.IncomeTaxIn(2050).ShouldBeSameAs(AfterThe2028Reform);
    }

    [Fact]
    public void In_a_year_without_a_rule_there_is_no_income_tax() =>
        new TaxSystem { IncomeTax = [AfterThe2028Reform] }.IncomeTaxIn(2027).ShouldBeNull();

    [Fact]
    public void From_the_state_pension_age_its_own_rules_apply()
    {
        var system = new TaxSystem { IncomeTax = [AfterThe2028Reform], IncomeTaxFromStatePensionAge = [AtStatePensionAge] };

        system.IncomeTaxIn(2030, atStatePensionAge: true).ShouldBeSameAs(AtStatePensionAge);
        system.IncomeTaxIn(2030, atStatePensionAge: false).ShouldBeSameAs(AfterThe2028Reform);
    }

    [Fact]
    public void Without_rules_for_the_state_pension_age_the_income_tax_applies_at_every_age() =>
        new TaxSystem { IncomeTax = [AfterThe2028Reform] }.IncomeTaxIn(2030, atStatePensionAge: true)
            .ShouldBeSameAs(AfterThe2028Reform);

    [Fact]
    public void At_the_state_pension_age_a_year_without_one_of_its_rules_has_no_income_tax() =>
        new TaxSystem
            {
                IncomeTax = [UntilThe2028Reform, AfterThe2028Reform],
                IncomeTaxFromStatePensionAge = [AtStatePensionAge with { FromYear = 2030 }],
            }
            .IncomeTaxIn(2029, atStatePensionAge: true).ShouldBeNull();

    [Fact]
    public void The_own_home_rules_of_a_year_are_the_ones_that_apply_in_it()
    {
        var withHillen = new OwnHomeTax { UntilYear = 2040, ExcessImputedRentDeduction = 0.5m };
        var withoutHillen = new OwnHomeTax { FromYear = 2041 };
        var system = new TaxSystem { OwnHome = [withHillen, withoutHillen] };

        system.OwnHomeIn(2040).ShouldBeSameAs(withHillen);
        system.OwnHomeIn(2041).ShouldBeSameAs(withoutHillen);
    }

    [Fact]
    public void In_a_year_without_own_home_rules_the_home_does_not_count() =>
        new TaxSystem { OwnHome = [new OwnHomeTax { FromYear = 2041 }] }.OwnHomeIn(2040).ShouldBeNull();

    [Theory]
    [MemberData(nameof(AssetClasses))]
    public void Each_asset_class_has_its_own_capital_taxes(AssetClass assetClass)
    {
        var system = new TaxSystem
        {
            Savings = [Dutch2026.Box3Savings],
            Investments = [Dutch2026.Box3OtherAssets],
            RealEstate = [Dutch2026.CapitalGains2029],
        };

        system.CapitalTaxes(assetClass).ShouldBeSameAs(assetClass switch
        {
            AssetClass.Savings => system.Savings,
            AssetClass.Investments => system.Investments,
            _ => system.RealEstate,
        });
    }

    [Fact]
    public void Rejects_an_undefined_asset_class() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem().CapitalTaxes((AssetClass)42));

    [Fact]
    public void A_copy_with_a_change_keeps_the_rest()
    {
        var changed = Dutch2026.System with { Savings = [] };

        changed.Savings.ShouldBeEmpty();
        changed.Investments.ShouldBe([Dutch2026.Box3OtherAssets]);
        changed.IncomeTax.Single().Brackets.ShouldBe(Dutch2026.Box1);
    }
}
