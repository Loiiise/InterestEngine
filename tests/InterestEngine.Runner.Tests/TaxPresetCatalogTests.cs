namespace InterestEngine.Runner.Tests;

// The catalog lists the countries' versions (made by the site, never stored), blank rules, and presets of one's own (made
// by a visitor, kept in the browser), and moves the general settings between them.
public class TaxPresetCatalogTests
{
    private static readonly DateOnly Today = new(2026, 11, 28);

    private static readonly DateOnly Later = new(2026, 12, 3);

    [Fact]
    public void A_catalog_needs_the_presets_of_ones_own() =>
        Should.Throw<ArgumentNullException>(() => new TaxPresetCatalog(null!));

    [Fact]
    public void It_lists_every_country_newest_first_then_blank_rules_then_ones_own()
    {
        var catalog = Catalog(Own("Mine", TaxChoice.Of(Country.Netherlands, 2025)), Own("Also mine", null));
        TaxPresetEntry[] countries =
        [
            .. from country in TaxSystemPresets.Countries
               from choice in TaxSystemPresets.Years(country).Reverse().Select(year => TaxChoice.Of(country, year))
                   .Prepend(TaxChoice.Newest(country))
               select new TaxPresetEntry(choice, PresetOrigin.System),
        ];

        catalog.Entries.ShouldBe([
            .. countries,
            new TaxPresetEntry(TaxChoice.Blank(), PresetOrigin.System),
            new TaxPresetEntry(TaxChoice.Own("Mine"), PresetOrigin.User),
            new TaxPresetEntry(TaxChoice.Own("Also mine"), PresetOrigin.User),
        ]);
        countries.Where(entry => entry.Choice.Country == Country.Netherlands).Take(3).ShouldBe([
            new TaxPresetEntry(TaxChoice.Newest(Country.Netherlands), PresetOrigin.System),
            new TaxPresetEntry(TaxChoice.Of(Country.Netherlands, 2026), PresetOrigin.System),
            new TaxPresetEntry(TaxChoice.Of(Country.Netherlands, 2025), PresetOrigin.System),
        ]);
    }

    [Fact]
    public void The_newest_figures_are_the_newest_version() =>
        Catalog().RulesOf(TaxChoice.Newest(Country.Netherlands)).ToTaxSystem()
            .ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));

    [Fact]
    public void A_year_gives_the_version_in_force_then()
    {
        Catalog().RulesOf(TaxChoice.Of(Country.Netherlands, 2025)).ToTaxSystem()
            .ShouldHaveTheRulesOf(TaxSystemPresets.For(Country.Netherlands, 2025));
        Catalog().RulesOf(TaxChoice.Of(Country.Netherlands, 2030)).ToTaxSystem()
            .ShouldHaveTheRulesOf(TaxSystemPresets.For(Country.Netherlands, 2026));
    }

    [Fact]
    public void Blank_rules_have_no_rules() => Catalog().RulesOf(TaxChoice.Blank()).ToTaxSystem().ShouldBe(new TaxSystem());

    [Fact]
    public void A_preset_of_ones_own_gives_its_rules_whatever_the_case_of_the_name()
    {
        var mine = Own("Mine", null);
        mine.Rules.IncomeTax.Add(new IncomeTaxData { Brackets = [new BracketData { Rate = 0.25m }] });

        Catalog(mine).RulesOf(TaxChoice.Own(" mine ")).IncomeTax[0].Brackets[0].Rate.ShouldBe(0.25m);
    }

    [Fact]
    public void Every_call_gives_rules_of_their_own()
    {
        var mine = Own("Mine", null);
        var catalog = Catalog(mine);

        catalog.RulesOf(TaxChoice.Own("Mine")).IncomeTax.Add(new IncomeTaxData());
        catalog.RulesOf(TaxChoice.Newest(Country.Netherlands)).IncomeTax.Clear();

        mine.Rules.IncomeTax.ShouldBeEmpty();
        catalog.RulesOf(TaxChoice.Own("Mine")).IncomeTax.ShouldBeEmpty();
        catalog.RulesOf(TaxChoice.Newest(Country.Netherlands)).IncomeTax.Count.ShouldBe(1);
    }

    [Fact]
    public void A_choice_that_names_no_preset_is_rejected()
    {
        var catalog = Catalog();

        Should.Throw<ArgumentException>(() => catalog.RulesOf(TaxChoice.Own("Nobody's")));
        Should.Throw<ArgumentException>(() => catalog.RulesOf(TaxChoice.Of(Country.Netherlands, 2000)));
        Should.Throw<ArgumentNullException>(() => catalog.RulesOf(null!));
    }

    [Fact]
    public void Picking_takes_the_presets_rules_unchanged()
    {
        var settings = new GeneralSettings { TaxRulesChanged = true };

        Catalog().Pick(settings, TaxChoice.Of(Country.Netherlands, 2025));

        settings.TaxChoice.ShouldBe(TaxChoice.Of(Country.Netherlands, 2025));
        settings.TaxRulesChanged.ShouldBeFalse();
        settings.TaxRules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.For(Country.Netherlands, 2025));
    }

    [Fact]
    public void Picking_keeps_a_choice_of_its_own()
    {
        var choice = TaxChoice.Of(Country.Netherlands, 2025);
        var settings = new GeneralSettings();

        Catalog().Pick(settings, choice);
        choice.Year = 2026;

        settings.TaxChoice.Year.ShouldBe(2025);
    }

    [Fact]
    public void Refreshing_brings_rules_that_werent_changed_in_line_with_their_preset()
    {
        var settings = new GeneralSettings { TaxRules = new TaxSystemData() };

        Catalog().Refresh(settings);

        settings.TaxRules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));
        settings.TaxRulesChanged.ShouldBeFalse();
    }

    [Fact]
    public void Refreshing_leaves_changed_rules_as_they_are()
    {
        var settings = new GeneralSettings { TaxRules = new TaxSystemData(), TaxRulesChanged = true };

        Catalog().Refresh(settings);

        settings.TaxRules.IncomeTax.ShouldBeEmpty();
        settings.TaxRulesChanged.ShouldBeTrue();
    }

    [Fact]
    public void When_the_preset_is_gone_refreshing_keeps_the_rules_as_changed_ones()
    {
        var rules = new TaxSystemData { Debts = [new DebtDeductionData { Threshold = 1m }] };
        var settings = new GeneralSettings { TaxChoice = TaxChoice.Own("Deleted elsewhere"), TaxRules = rules };

        Catalog().Refresh(settings);

        settings.TaxRules.ShouldBeSameAs(rules);
        settings.TaxRulesChanged.ShouldBeTrue();
    }

    [Fact]
    public void Undoing_takes_the_presets_rules_again()
    {
        var settings = new GeneralSettings();
        settings.TaxRules.Savings.Clear();
        settings.TaxRulesChanged = true;

        Catalog().Revert(settings);

        settings.TaxRules.Savings.Count.ShouldBe(2);
        settings.TaxRulesChanged.ShouldBeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_name_is_needed(string? name) =>
        Catalog().CheckName(name).ShouldBe([new SettingsIssue("Name", IssueKind.Required)]);

    [Fact]
    public void A_name_is_at_most_60_characters()
    {
        Catalog().CheckName(new string('x', TaxPresetCatalog.MaximumNameLength)).ShouldBeEmpty();
        Catalog().CheckName(new string('x', TaxPresetCatalog.MaximumNameLength + 1))
            .ShouldBe([new SettingsIssue("Name", IssueKind.MustBeAtMost, TaxPresetCatalog.MaximumNameLength)]);
    }

    [Fact]
    public void A_name_is_taken_whatever_its_case_and_spaces()
    {
        var catalog = Catalog(Own("Mine", null));

        catalog.CheckName(" MINE ").ShouldBe([new SettingsIssue("Name", IssueKind.Duplicate)]);
        catalog.CheckName("mine", except: "Mine").ShouldBeEmpty();
        catalog.CheckName("Yours").ShouldBeEmpty();
    }

    [Fact]
    public void Saving_as_keeps_a_copy_of_the_rules_under_a_name_and_picks_it()
    {
        var catalog = Catalog();
        var settings = new GeneralSettings { TaxRulesChanged = true };
        settings.TaxRules.Savings[0].Allowance = 1m;

        catalog.SaveAs(settings, "  Lower box 3 ", Today);

        var saved = catalog.Own.Presets.ShouldHaveSingleItem();
        saved.Name.ShouldBe("Lower box 3");
        saved.BasedOn.ShouldBe(TaxChoice.Newest(Country.Netherlands));
        saved.Saved.ShouldBe(Today);
        saved.Rules.Savings[0].Allowance.ShouldBe(1m);
        saved.Rules.ShouldNotBeSameAs(settings.TaxRules);
        settings.TaxChoice.ShouldBe(TaxChoice.Own("Lower box 3"));
        settings.TaxRulesChanged.ShouldBeFalse();
    }

    [Fact]
    public void A_preset_saved_from_ones_own_is_based_on_what_that_was_based_on()
    {
        var catalog = Catalog(Own("Mine", TaxChoice.Of(Country.Netherlands, 2025)));
        var settings = new GeneralSettings { TaxChoice = TaxChoice.Own("Mine") };

        catalog.SaveAs(settings, "Mine too", Today);

        catalog.Own.Presets[1].BasedOn.ShouldBe(TaxChoice.Of(Country.Netherlands, 2025));
    }

    [Fact]
    public void A_preset_saved_from_blank_rules_is_based_on_nothing()
    {
        var catalog = Catalog();
        var settings = new GeneralSettings { TaxChoice = TaxChoice.Blank(), TaxRules = new TaxSystemData() };

        catalog.SaveAs(settings, "From scratch", Today);

        catalog.Own.Presets[0].BasedOn.ShouldBeNull();
    }

    [Fact]
    public void Saving_as_with_a_bad_name_saves_nothing()
    {
        var catalog = Catalog(Own("Mine", null));
        var settings = new GeneralSettings { TaxRulesChanged = true };

        Should.Throw<ArgumentException>(() => catalog.SaveAs(settings, "mine", Today));
        Should.Throw<ArgumentException>(() => catalog.SaveAs(settings, "", Today));

        catalog.Own.Presets.Count.ShouldBe(1);
        settings.TaxChoice.ShouldBe(TaxChoice.Newest(Country.Netherlands));
        settings.TaxRulesChanged.ShouldBeTrue();
    }

    [Fact]
    public void Saving_writes_the_rules_over_the_preset_of_ones_own_they_came_from()
    {
        var mine = Own("Mine", null);
        var catalog = Catalog(mine);
        var settings = new GeneralSettings { TaxChoice = TaxChoice.Own("Mine"), TaxRules = new TaxSystemData(), TaxRulesChanged = true };
        settings.TaxRules.Debts.Add(new DebtDeductionData { Threshold = 5m });

        catalog.Save(settings, Later);

        mine.Rules.Debts.ShouldHaveSingleItem().Threshold.ShouldBe(5m);
        mine.Rules.ShouldNotBeSameAs(settings.TaxRules);
        mine.Saved.ShouldBe(Later);
        settings.TaxRulesChanged.ShouldBeFalse();
    }

    [Fact]
    public void A_countrys_figures_are_never_written_over()
    {
        var catalog = Catalog();

        Should.Throw<InvalidOperationException>(() => catalog.Save(new GeneralSettings { TaxRulesChanged = true }, Today));
        Should.Throw<InvalidOperationException>(() => catalog.Save(new GeneralSettings { TaxChoice = TaxChoice.Own("Gone") }, Today));
    }

    [Fact]
    public void Renaming_follows_into_the_settings_that_picked_it()
    {
        var catalog = Catalog(Own("Mine", null));
        var settings = new GeneralSettings { TaxChoice = TaxChoice.Own("Mine") };

        catalog.Rename("mine", "  Ours ", settings);

        catalog.Own.Presets[0].Name.ShouldBe("Ours");
        settings.TaxChoice.ShouldBe(TaxChoice.Own("Ours"));
    }

    [Fact]
    public void Renaming_another_preset_leaves_the_settings_alone()
    {
        var catalog = Catalog(Own("Mine", null), Own("Other", null));
        var settings = new GeneralSettings { TaxChoice = TaxChoice.Own("Mine") };

        catalog.Rename("Other", "Others", settings);

        settings.TaxChoice.ShouldBe(TaxChoice.Own("Mine"));
    }

    [Fact]
    public void A_name_can_change_its_case()
    {
        var catalog = Catalog(Own("mine", null));

        catalog.Rename("mine", "Mine", new GeneralSettings());

        catalog.Own.Presets[0].Name.ShouldBe("Mine");
    }

    [Fact]
    public void Renaming_needs_a_preset_and_a_free_name()
    {
        var catalog = Catalog(Own("Mine", null), Own("Other", null));

        Should.Throw<ArgumentException>(() => catalog.Rename("Nobody's", "New", new GeneralSettings()));
        Should.Throw<ArgumentException>(() => catalog.Rename("Mine", "other", new GeneralSettings()));
        catalog.Own.Presets[0].Name.ShouldBe("Mine");
    }

    [Fact]
    public void Deleting_keeps_the_rules_of_settings_that_picked_it_as_changed_rules_of_what_it_was_based_on()
    {
        var mine = Own("Mine", TaxChoice.Of(Country.Netherlands, 2025));
        var catalog = Catalog(mine);
        var settings = new GeneralSettings { TaxChoice = TaxChoice.Own("Mine"), TaxRules = mine.Rules.Copy() };
        var rules = settings.TaxRules;

        catalog.Delete("MINE", settings);

        catalog.Own.Presets.ShouldBeEmpty();
        settings.TaxChoice.ShouldBe(TaxChoice.Of(Country.Netherlands, 2025));
        settings.TaxRules.ShouldBeSameAs(rules);
        settings.TaxRulesChanged.ShouldBeTrue();
    }

    [Fact]
    public void Deleting_a_preset_that_began_blank_leaves_changed_blank_rules()
    {
        var catalog = Catalog(Own("Mine", null));
        var settings = new GeneralSettings { TaxChoice = TaxChoice.Own("Mine") };

        catalog.Delete("Mine", settings);

        settings.TaxChoice.ShouldBe(TaxChoice.Blank());
        settings.TaxRulesChanged.ShouldBeTrue();
    }

    [Fact]
    public void Deleting_another_preset_leaves_the_settings_alone()
    {
        var catalog = Catalog(Own("Mine", null), Own("Other", null));
        var settings = new GeneralSettings();

        catalog.Delete("Other", settings);

        catalog.Own.Presets.ShouldHaveSingleItem().Name.ShouldBe("Mine");
        settings.TaxChoice.ShouldBe(TaxChoice.Newest(Country.Netherlands));
        settings.TaxRulesChanged.ShouldBeFalse();
    }

    [Fact]
    public void Deleting_needs_a_preset() =>
        Should.Throw<ArgumentException>(() => Catalog().Delete("Nobody's", new GeneralSettings()));

    private static TaxPresetCatalog Catalog(params OwnTaxPreset[] presets) => new(new OwnTaxPresets { Presets = [.. presets] });

    private static OwnTaxPreset Own(string name, TaxChoice? basedOn) =>
        new() { Name = name, BasedOn = basedOn, Saved = Today, Rules = new TaxSystemData() };
}
