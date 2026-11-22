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

    [Fact]
    public void A_new_system_counts_no_debts() => new TaxSystem().Debts.ShouldBeEmpty();

    [Fact]
    public void A_debt_rule_has_no_years_threshold_or_deemed_return_unless_set()
    {
        var rule = new DebtDeduction();

        rule.FromYear.ShouldBeNull();
        rule.UntilYear.ShouldBeNull();
        rule.Threshold.ShouldBe(0m);
        rule.DeemedReturn.ShouldBe(0m);
    }

    [Fact]
    public void The_debt_rule_of_a_year_is_the_one_that_applies_in_it()
    {
        var withThreshold = new DebtDeduction { UntilYear = 2028, Threshold = 3_800m, DeemedReturn = 0.027m };
        var withoutThreshold = new DebtDeduction { FromYear = 2029 };
        var system = new TaxSystem { Debts = [withThreshold, withoutThreshold] };

        system.DebtsIn(2026).ShouldBeSameAs(withThreshold);
        system.DebtsIn(2028).ShouldBeSameAs(withThreshold);
        system.DebtsIn(2029).ShouldBeSameAs(withoutThreshold);
    }

    [Fact]
    public void In_a_year_without_a_debt_rule_debts_do_not_count()
    {
        new TaxSystem().DebtsIn(2026).ShouldBeNull();
        new TaxSystem { Debts = [new DebtDeduction { FromYear = 2029 }] }.DebtsIn(2028).ShouldBeNull();
    }

    [Fact]
    public void Systems_with_different_debt_rules_are_not_equal()
    {
        var system = new TaxSystem { Debts = [Dutch2026.Box3Debts] };

        system.ShouldNotBe(new TaxSystem());
        system.ShouldNotBe(new TaxSystem { Debts = [Dutch2026.Box3Debts with { Threshold = 4_000m }] });
    }

    [Fact]
    public void Systems_with_equal_debt_rules_built_apart_are_equal()
    {
        var first = new TaxSystem { Debts = [Dutch2026.Box3Debts] };
        var second = new TaxSystem { Debts = [Dutch2026.Box3Debts] };

        first.ShouldBe(second);
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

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
