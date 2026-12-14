namespace InterestEngine.Runner.Tests;

// What importing each item would do here, for the page to show before anything is imported.
public class SettingsFileComparisonTests
{
    [Fact]
    public void Comparing_needs_what_is_here() =>
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().CompareWith(null!));

    [Fact]
    public void Each_item_of_the_file_is_compared_in_order()
    {
        var file = SettingsFiles.Changed();

        file.CompareWith(SettingsFile.Examples()).Select(comparison => comparison.Item).ShouldBe(file.Items);
    }

    [Fact]
    public void The_examples_on_a_new_device_are_the_same_as_there()
    {
        foreach (var comparison in SettingsFile.Examples().CompareWith(SettingsFile.Examples()))
        {
            comparison.ShouldBe(new ItemComparison(comparison.Item, HoldsExample: true, SameAsHere: true, ReplacesOwn: false, IsNew: false));
        }
    }

    [Fact]
    public void Items_of_ones_own_replace_nothing_on_a_new_device()
    {
        var comparisons = SettingsFiles.Changed().CompareWith(SettingsFile.Examples()).ToDictionary(comparison => comparison.Item);

        comparisons[SettingsItem.General].ShouldBe(new ItemComparison(SettingsItem.General, false, false, false, false));
        comparisons[SettingsItem.Inflation("Dutch history")].ShouldBe(new ItemComparison(SettingsItem.Inflation("Dutch history"), false, false, false, false));
        comparisons[SettingsItem.Inflation("Sticky high prices")].IsNew.ShouldBeTrue();
        comparisons[SettingsItem.Tax("My rules")].IsNew.ShouldBeTrue();
        var mortgage = SettingsItem.Engine(EngineKind.Mortgage, "Mortgage");
        comparisons[mortgage].ShouldBe(new ItemComparison(mortgage, false, false, false, false));
        comparisons[SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2")].IsNew.ShouldBeTrue();
        comparisons.Values.ShouldAllBe(comparison => !comparison.ReplacesOwn);
    }

    [Fact]
    public void An_example_under_another_name_holds_the_example()
    {
        var mortgage2 = SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2");

        var comparison = SettingsFiles.Changed().Only([mortgage2]).CompareWith(SettingsFile.Examples()).Single(c => c.Item == mortgage2);

        comparison.HoldsExample.ShouldBeFalse();
        var example = new SettingsFile { Engines = new() { Mortgage = [new MortgageSettings { Name = "Second", InflationSetting = "Elsewhere" }] } };
        example.CompareWith(SettingsFile.Examples()).Single().ShouldBe(
            new ItemComparison(SettingsItem.Engine(EngineKind.Mortgage, "Second"), HoldsExample: true, SameAsHere: false, ReplacesOwn: false, IsNew: true));
    }

    [Fact]
    public void The_examples_replace_items_of_ones_own()
    {
        var comparisons = SettingsFile.Examples().CompareWith(SettingsFiles.Changed());

        // The changed file has no tax setting called Netherlands (newest), so that one is new there.
        comparisons.Where(comparison => comparison.IsNew).Select(comparison => comparison.Item).ShouldBe([SettingsItem.Tax("Netherlands (newest)")]);
        foreach (var comparison in comparisons.Where(comparison => !comparison.IsNew))
        {
            comparison.ShouldBe(new ItemComparison(comparison.Item, HoldsExample: true, SameAsHere: false, ReplacesOwn: true, IsNew: false));
        }
    }

    [Fact]
    public void Only_what_differs_replaces_items_of_ones_own()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Mortgage[0].Amount = 290_000m;
        file.TaxSettings[0].Rules.AmountsIndexation.AnnualIncrease = 0.05m;

        foreach (var comparison in file.CompareWith(SettingsFiles.Changed()))
        {
            var differs = comparison.Item == SettingsItem.Engine(EngineKind.Mortgage, "Mortgage") || comparison.Item == SettingsItem.Tax("My rules");
            comparison.SameAsHere.ShouldBe(!differs, comparison.Item.ToString());
            comparison.ReplacesOwn.ShouldBe(differs, comparison.Item.ToString());
            comparison.IsNew.ShouldBeFalse();
        }
    }

    [Fact]
    public void Items_meet_by_name_whatever_its_case()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Pension[0].Name = "PENSION";

        var comparison = file.CompareWith(SettingsFiles.Changed()).Single(c => c.Item.Part == SettingsPart.Pension);

        (comparison.IsNew, comparison.SameAsHere, comparison.ReplacesOwn).ShouldBe((false, false, true));
    }

    [Fact]
    public void What_an_engine_takes_from_its_settings_doesnt_count()
    {
        var here = SettingsFiles.Changed();
        foreach (var engine in here.Engines.All)
        {
            here.Apply(engine);
        }

        SettingsFiles.Changed().CompareWith(here).ShouldAllBe(comparison => comparison.SameAsHere);
    }

    [Fact]
    public void An_engine_that_names_other_settings_differs()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Plan[0].InflationSetting = "Sticky high prices";

        var comparison = file.CompareWith(SettingsFiles.Changed()).Single(c => c.Item.Part == SettingsPart.Plan);

        (comparison.SameAsHere, comparison.ReplacesOwn).ShouldBe((false, true));
    }

    [Fact]
    public void An_engine_that_only_names_other_settings_is_still_the_example()
    {
        var file = SettingsFile.Examples();
        file.Engines.Loan[0].InflationSetting = "Sticky high prices";

        var comparison = file.CompareWith(SettingsFile.Examples()).Single(c => c.Item.Part == SettingsPart.Loan);

        (comparison.HoldsExample, comparison.SameAsHere, comparison.ReplacesOwn).ShouldBe((true, false, false));
    }

    [Fact]
    public void A_tax_setting_with_changed_rules_is_one_of_ones_own()
    {
        var file = SettingsFile.Examples();
        file.TaxSettings[0].Rules.AmountsIndexation.AnnualIncrease = 0.05m;
        file.TaxSettings[0].Changed = true;

        var comparison = file.CompareWith(SettingsFile.Examples()).Single(c => c.Item.Part == SettingsPart.TaxSettings);

        (comparison.HoldsExample, comparison.SameAsHere, comparison.ReplacesOwn).ShouldBe((false, false, false));
        file.CompareWith(file).Single(c => c.Item.Part == SettingsPart.TaxSettings).SameAsHere.ShouldBeTrue();
    }

    [Fact]
    public void Shared_settings_here_are_new_when_there_are_none()
    {
        var here = SettingsFile.Examples();
        here.General = null;

        SettingsFiles.Changed().CompareWith(here).First().ShouldBe(new ItemComparison(SettingsItem.General, false, false, false, IsNew: true));
    }

    [Fact]
    public void Comparing_changes_nothing()
    {
        var file = SettingsFiles.Changed();
        var here = SettingsFile.Examples();
        var before = (file.ToJson(), here.ToJson());

        file.CompareWith(here);

        (file.ToJson(), here.ToJson()).ShouldBe(before);
    }
}
