namespace InterestEngine.Runner.Tests;

// What importing each part would do here, for the page to show before anything is imported.
public class SettingsFileComparisonTests
{
    [Fact]
    public void Comparing_needs_what_is_here() =>
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().CompareWith(null!));

    [Fact]
    public void Each_part_of_the_file_is_compared_in_order() =>
        SettingsFiles.Changed().Only([SettingsPart.Plan, SettingsPart.SettingsPage]).CompareWith(SettingsFile.Examples())
            .Select(comparison => comparison.Part).ShouldBe([SettingsPart.SettingsPage, SettingsPart.Plan]);

    [Fact]
    public void The_examples_on_a_new_device_are_the_same_as_there()
    {
        foreach (var comparison in SettingsFile.Examples().CompareWith(SettingsFile.Examples()))
        {
            comparison.HoldsExample.ShouldBeTrue(comparison.Part.ToString());
            comparison.SameAsHere.ShouldBeTrue(comparison.Part.ToString());
            comparison.ReplacesOwn.ShouldBeFalse(comparison.Part.ToString());
            comparison.AddedPresets.ShouldBeEmpty();
            comparison.ReplacedPresets.ShouldBeEmpty();
        }
    }

    [Fact]
    public void Settings_of_ones_own_replace_nothing_on_a_new_device()
    {
        var comparisons = SettingsFiles.Changed().CompareWith(SettingsFile.Examples());

        comparisons.Count.ShouldBe(6);
        foreach (var comparison in comparisons)
        {
            comparison.HoldsExample.ShouldBeFalse(comparison.Part.ToString());
            comparison.SameAsHere.ShouldBeFalse(comparison.Part.ToString());
            comparison.ReplacesOwn.ShouldBeFalse(comparison.Part.ToString());
        }

        comparisons[0].AddedPresets.ShouldBe(["My rules", "Holiday home"]);
        comparisons[0].ReplacedPresets.ShouldBeEmpty();
        comparisons[1].AddedPresets.ShouldBeEmpty();
    }

    [Fact]
    public void The_examples_replace_settings_of_ones_own()
    {
        var comparisons = SettingsFile.Examples().CompareWith(SettingsFiles.Changed());

        foreach (var comparison in comparisons)
        {
            comparison.HoldsExample.ShouldBeTrue(comparison.Part.ToString());
            comparison.SameAsHere.ShouldBeFalse(comparison.Part.ToString());
            comparison.ReplacesOwn.ShouldBeTrue(comparison.Part.ToString());
        }

        // Presets join those here, so none of them is replaced by a file that holds none.
        comparisons[0].ReplacedPresets.ShouldBeEmpty();
        comparisons[0].AddedPresets.ShouldBeEmpty();
    }

    [Fact]
    public void Only_what_differs_replaces_settings_of_ones_own()
    {
        var file = SettingsFiles.Changed();
        file.Mortgage!.Amount = 290_000m;

        var comparisons = file.CompareWith(SettingsFiles.Changed());

        foreach (var comparison in comparisons)
        {
            var mortgage = comparison.Part == SettingsPart.Mortgage;
            comparison.SameAsHere.ShouldBe(!mortgage, comparison.Part.ToString());
            comparison.ReplacesOwn.ShouldBe(mortgage, comparison.Part.ToString());
        }
    }

    [Fact]
    public void What_a_page_takes_from_the_settings_page_doesnt_count()
    {
        var here = SettingsFiles.Changed();
        here.Mortgage!.StartYear = 1999;
        here.Mortgage.Inflation = Samples.Fixed(0.10m);
        here.Mortgage.TaxRules = new TaxSystemData();
        here.Mortgage.Scenarios = Samples.Runs(3);

        var mortgage = SettingsFiles.Changed().CompareWith(here).Single(comparison => comparison.Part == SettingsPart.Mortgage);

        mortgage.SameAsHere.ShouldBeTrue();
        mortgage.ReplacesOwn.ShouldBeFalse();
    }

    [Fact]
    public void A_page_that_only_takes_other_shared_settings_is_still_the_example()
    {
        var file = SettingsFile.Examples();
        file.Loan!.StartYear = 2030;
        file.Loan.Scenarios = Samples.Runs(3);

        file.CompareWith(SettingsFile.Examples()).Single(comparison => comparison.Part == SettingsPart.Loan).HoldsExample.ShouldBeTrue();
    }

    [Fact]
    public void Unchanged_rules_compare_by_where_they_came_from()
    {
        // The site brings unchanged rules in line with their preset anyway, so stale values don't make a difference.
        var here = SettingsFile.Examples();
        here.General!.TaxRules = new TaxSystemData();

        var settings = SettingsFile.Examples().CompareWith(here)[0];

        settings.SameAsHere.ShouldBeTrue();
        settings.ReplacesOwn.ShouldBeFalse();
    }

    [Fact]
    public void Changed_rules_are_settings_of_ones_own()
    {
        var here = SettingsFile.Examples();
        here.General!.TaxRules.AmountsIndexation.InflationLinkage = 0.5m;
        here.General.TaxRulesChanged = true;

        var settings = SettingsFile.Examples().CompareWith(here)[0];

        settings.SameAsHere.ShouldBeFalse();
        settings.ReplacesOwn.ShouldBeTrue();
    }

    [Fact]
    public void Presets_join_those_here()
    {
        var here = SettingsFiles.Changed();
        here.TaxPresets = SettingsFiles.Presets(SettingsFiles.Preset("Other"), SettingsFiles.Preset("My rules"));

        var settings = SettingsFiles.Changed().CompareWith(here)[0];

        settings.AddedPresets.ShouldBe(["Holiday home"]);
        settings.ReplacedPresets.ShouldBeEmpty();
        settings.SameAsHere.ShouldBeFalse();
        settings.ReplacesOwn.ShouldBeFalse();
    }

    [Fact]
    public void A_different_preset_with_the_same_name_replaces_the_one_here()
    {
        var here = SettingsFiles.Changed();
        here.TaxPresets = SettingsFiles.Presets(SettingsFiles.Preset(" my RULES", 0.03m), SettingsFiles.Preset("Holiday home", 0.02m));

        var settings = SettingsFiles.Changed().CompareWith(here)[0];

        settings.ReplacedPresets.ShouldBe([" my RULES"]);
        settings.AddedPresets.ShouldBeEmpty();
        settings.SameAsHere.ShouldBeFalse();
    }

    [Fact]
    public void The_same_presets_are_neither_added_nor_replaced()
    {
        var here = SettingsFiles.Changed();
        here.TaxPresets!.Presets.Add(SettingsFiles.Preset("Only here"));

        var settings = SettingsFiles.Changed().CompareWith(here)[0];

        settings.AddedPresets.ShouldBeEmpty();
        settings.ReplacedPresets.ShouldBeEmpty();
        settings.SameAsHere.ShouldBeTrue();
    }

    [Fact]
    public void A_part_this_device_doesnt_hold_replaces_nothing()
    {
        foreach (var comparison in SettingsFiles.Changed().CompareWith(new SettingsFile()))
        {
            comparison.SameAsHere.ShouldBeFalse(comparison.Part.ToString());
            comparison.ReplacesOwn.ShouldBeFalse(comparison.Part.ToString());
        }
    }

    [Fact]
    public void Comparing_changes_nothing()
    {
        var file = SettingsFiles.Changed();
        var here = SettingsFile.Examples();
        var (fileBefore, hereBefore) = (file.ToJson(), here.ToJson());

        file.CompareWith(here);

        file.ToJson().ShouldBe(fileBefore);
        here.ToJson().ShouldBe(hereBefore);
    }
}
