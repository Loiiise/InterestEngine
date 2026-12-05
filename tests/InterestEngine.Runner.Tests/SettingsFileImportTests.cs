namespace InterestEngine.Runner.Tests;

// Importing the chosen parts of a file into what this device has.
public class SettingsFileImportTests
{
    private static readonly SettingsPart[] Everything = Enum.GetValues<SettingsPart>();

    [Fact]
    public void Importing_needs_what_is_here_and_the_parts()
    {
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().ImportInto(null!, Everything));
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().ImportInto(SettingsFile.Examples(), null!));
    }

    [Fact]
    public void Importing_everything_makes_this_device_hold_the_file()
    {
        var file = SettingsFiles.Changed();

        var result = file.ImportInto(SettingsFile.Examples(), Everything);

        result.ShouldHoldTheSameAs(file);
    }

    [Fact]
    public void Importing_keeps_the_day_of_what_is_here()
    {
        SettingsFiles.Changed().ImportInto(SettingsFile.Examples(), Everything).ExportedOn.ShouldBeNull();
        SettingsFile.Examples().ImportInto(SettingsFiles.Changed(), Everything).ExportedOn.ShouldBe(SettingsFiles.Today);
    }

    [Fact]
    public void A_part_not_chosen_stays_as_it_is()
    {
        var here = SettingsFile.Examples();

        var result = SettingsFiles.Changed().ImportInto(here, [SettingsPart.Plan]);

        SettingsFiles.Of(result.General!).ShouldBe(SettingsFiles.Of(here.General!));
        SettingsFiles.Of(result.TaxPresets!).ShouldBe(SettingsFiles.Of(here.TaxPresets!));
        SettingsFiles.Of(result.Mortgage!).ShouldBe(SettingsFiles.Of(here.Mortgage!));
        SettingsFiles.Of(result.Loan!).ShouldBe(SettingsFiles.Of(here.Loan!));
        SettingsFiles.AsCalculated(result.Plan, here.General!).ShouldBe(SettingsFiles.AsCalculated(SettingsFiles.ChangedPlan(), here.General!));
    }

    [Fact]
    public void A_part_the_file_doesnt_hold_stays_as_it_is()
    {
        var here = SettingsFile.Examples();

        var result = SettingsFiles.Changed().Only([SettingsPart.Loan]).ImportInto(here, Everything);

        SettingsFiles.Of(result.General!).ShouldBe(SettingsFiles.Of(here.General!));
        SettingsFiles.Of(result.Plan!).ShouldBe(SettingsFiles.Of(here.Plan!));
        result.Loan!.Amount.ShouldBe(9_000m);
        result.Parts.ShouldBe(Everything);
    }

    [Fact]
    public void A_part_this_device_doesnt_hold_is_added()
    {
        var result = SettingsFiles.Changed().ImportInto(new SettingsFile(), [SettingsPart.Loan]);

        result.Parts.ShouldBe([SettingsPart.Loan]);
        result.Loan!.Amount.ShouldBe(9_000m);
    }

    [Fact]
    public void What_is_here_isnt_changed()
    {
        var here = SettingsFiles.Changed();
        var before = here.ToJson();

        SettingsFile.Examples().ImportInto(here, Everything);

        here.ToJson().ShouldBe(before);
    }

    [Fact]
    public void The_result_shares_nothing_with_the_file_or_what_is_here()
    {
        var file = SettingsFiles.Changed();
        var here = SettingsFiles.Changed();
        here.TaxPresets!.Presets.Add(SettingsFiles.Preset("Only here"));
        var (fileBefore, hereBefore) = (file.ToJson(), here.ToJson());

        var result = file.ImportInto(here, [SettingsPart.SettingsPage, SettingsPart.Mortgage]);
        result.General!.StartYear = 1999;
        result.General.TaxRules.AmountsIndexation.AnnualIncrease = 0.5m;
        result.TaxPresets!.Presets[0].Rules.AmountsIndexation.AnnualIncrease = 0.5m;
        result.TaxPresets.Presets.Clear();
        result.Mortgage!.AdditionalParts.Clear();
        result.Loan!.Amount = 1m;

        file.ToJson().ShouldBe(fileBefore);
        here.ToJson().ShouldBe(hereBefore);
    }

    [Fact]
    public void The_shared_settings_replace_those_here()
    {
        var result = SettingsFiles.Changed().ImportInto(SettingsFile.Examples(), [SettingsPart.SettingsPage]);

        SettingsFiles.Of(result.General!).ShouldBe(SettingsFiles.Of(SettingsFiles.ChangedGeneral()));
    }

    [Fact]
    public void A_chosen_page_takes_the_imported_shared_settings()
    {
        var result = SettingsFiles.Changed().ImportInto(SettingsFile.Examples(), [SettingsPart.SettingsPage, SettingsPart.Mortgage]);

        result.Mortgage!.StartYear.ShouldBe(2027);
        result.Mortgage.Inflation.Minimum.ShouldBe(0.015m);
        result.Mortgage.Scenarios.Seed.ShouldBe(9);
        SettingsFiles.Of(result.Mortgage.TaxRules).ShouldBe(SettingsFiles.Of(SettingsFiles.Preset("My rules").Rules));
    }

    [Fact]
    public void A_chosen_page_takes_the_shared_settings_here_when_the_settings_page_isnt_imported()
    {
        var here = SettingsFile.Examples();
        here.General!.StartYear = 2031;

        var result = SettingsFiles.Changed().ImportInto(here, [SettingsPart.Mortgage, SettingsPart.Plan]);

        result.Mortgage!.StartYear.ShouldBe(2031);
        result.Plan!.StartYear.ShouldBe(2031);
        result.Plan.Scenarios.Runs.ShouldBe(here.General.PlanRuns);
    }

    [Fact]
    public void Presets_join_those_here_and_one_with_the_same_name_is_replaced_where_it_is()
    {
        var here = SettingsFile.Examples();
        here.TaxPresets = SettingsFiles.Presets(SettingsFiles.Preset("my rules", 0.03m), SettingsFiles.Preset("Other", 0.04m));

        var result = SettingsFiles.Changed().ImportInto(here, [SettingsPart.SettingsPage]);

        result.TaxPresets!.Presets.Select(preset => preset.Name).ShouldBe(["My rules", "Other", "Holiday home"]);
        result.TaxPresets.Presets[0].Rules.AmountsIndexation.AnnualIncrease.ShouldBe(0.01m);
        result.TaxPresets.Presets[1].Rules.AmountsIndexation.AnnualIncrease.ShouldBe(0.04m);
    }

    [Fact]
    public void Presets_here_stay_when_the_settings_page_isnt_imported()
    {
        var here = SettingsFile.Examples();
        here.TaxPresets = SettingsFiles.Presets(SettingsFiles.Preset("Other"));

        var result = SettingsFiles.Changed().ImportInto(here, [SettingsPart.Loan]);

        result.TaxPresets!.Presets.Select(preset => preset.Name).ShouldBe(["Other"]);
    }

    [Fact]
    public void Rules_from_a_preset_the_file_doesnt_hold_stay_and_count_as_changed()
    {
        // Otherwise a preset here that happens to have the name would take their place.
        var rules = SettingsFiles.Preset("x", 0.07m).Rules;
        var file = new SettingsFile { General = new() { TaxChoice = TaxChoice.Own("Elsewhere"), TaxRules = rules } };
        var here = SettingsFile.Examples();
        here.TaxPresets = SettingsFiles.Presets(SettingsFiles.Preset("Elsewhere", 0.03m));

        var result = file.ImportInto(here, [SettingsPart.SettingsPage]);

        SettingsFiles.Of(result.General!.TaxRules).ShouldBe(SettingsFiles.Of(rules));
        result.General.TaxRulesChanged.ShouldBeTrue();
        result.General.TaxChoice.ShouldBe(TaxChoice.Own("Elsewhere"));
    }

    [Fact]
    public void Rules_that_werent_changed_follow_their_preset()
    {
        var file = new SettingsFile { General = new() { TaxChoice = TaxChoice.Of(Country.Netherlands, 2026), TaxRules = new TaxSystemData() } };

        var result = file.ImportInto(SettingsFile.Examples(), [SettingsPart.SettingsPage]);

        SettingsFiles.Of(result.General!.TaxRules).ShouldBe(SettingsFiles.Of(TaxSystemPresets.Version(Country.Netherlands, 2026).Rules));
        result.General.TaxRulesChanged.ShouldBeFalse();
    }

    [Fact]
    public void Changed_rules_stay_as_they_are()
    {
        var rules = SettingsFiles.Preset("x", 0.07m).Rules;
        var file = new SettingsFile { General = new() { TaxChoice = TaxChoice.Of(Country.Netherlands, 2026), TaxRules = rules, TaxRulesChanged = true } };

        var result = file.ImportInto(SettingsFile.Examples(), [SettingsPart.SettingsPage]);

        SettingsFiles.Of(result.General!.TaxRules).ShouldBe(SettingsFiles.Of(rules));
        result.General.TaxRulesChanged.ShouldBeTrue();
    }

    [Fact]
    public void Importing_the_examples_puts_the_examples_back_and_keeps_the_presets()
    {
        var here = SettingsFiles.Changed();

        var result = SettingsFile.Examples().ImportInto(here, Everything);

        var examples = SettingsFile.Examples();
        examples.TaxPresets = here.TaxPresets;
        result.ShouldHoldTheSameAs(examples);
    }
}
