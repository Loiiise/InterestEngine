namespace InterestEngine.Runner.Tests;

// What a front end does to the lists of a file: adding, copying, renaming and removing items, with the names they get and
// the settings the engines name following along.
public class SettingsFileEditingTests
{
    [Theory]
    [InlineData(EngineKind.CompoundInterest, "Compound interest")]
    [InlineData(EngineKind.Pension, "Pension")]
    [InlineData(EngineKind.Plan, "Plan")]
    public void A_new_engine_of_a_kind_the_file_lacks_is_named_after_its_page(EngineKind kind, string name)
    {
        var file = new SettingsFile { InflationSettings = [new()], TaxSettings = [new()] };

        var engine = file.AddEngine(kind);

        (engine.Engine, engine.Name).ShouldBe((kind, name));
        file.Engines.Of(kind).ShouldBe([engine]);
    }

    [Fact]
    public void A_new_engine_gets_the_lowest_free_number()
    {
        var file = SettingsFile.Examples();

        file.AddEngine(EngineKind.Mortgage).Name.ShouldBe("Mortgage 2");
        file.AddEngine(EngineKind.Mortgage).Name.ShouldBe("Mortgage 3");
        file.Remove(SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2"));
        file.AddEngine(EngineKind.Mortgage).Name.ShouldBe("Mortgage 2");
        file.Engines.Mortgage.Select(engine => engine.Name).ShouldBe(["Mortgage", "Mortgage 3", "Mortgage 2"]);
    }

    [Fact]
    public void A_new_engine_is_the_example_using_the_first_settings_which_it_has_taken()
    {
        var file = SettingsFiles.Changed();

        var plan = (PlanSettings)file.AddEngine(EngineKind.Plan);

        plan.Accounts.Count.ShouldBe(PlanSettings.Example().Accounts.Count);
        (plan.InflationSetting, plan.TaxSetting).ShouldBe(("Dutch history", "My rules"));
        plan.StartYear.ShouldBe(2027);
        SettingsFiles.Of(plan).ShouldBe(file.AsCalculated(plan));
        file.AddEngine(EngineKind.Loan).InflationSetting.ShouldBe("Dutch history");
    }

    [Fact]
    public void A_new_engine_in_a_file_without_settings_names_none()
    {
        var engine = (MortgageSettings)new SettingsFile().AddEngine(EngineKind.Mortgage);

        (engine.InflationSetting, engine.TaxSetting).ShouldBe((null, null));
    }

    [Fact]
    public void New_items_take_the_files_names()
    {
        var file = SettingsFile.Examples(new SettingsNames(kind => $"NL {kind}", "Geschiedenis", choice => $"NL {choice.Year}"));

        file.AddEngine(EngineKind.Loan).Name.ShouldBe("NL Loan 2");
        file.AddInflationSetting().Name.ShouldBe("Geschiedenis 2");
        file.AddTaxSetting(TaxChoice.Of(Country.Germany, 2025)).Name.ShouldBe("NL 2025");
    }

    [Fact]
    public void A_new_inflation_setting_has_the_defaults()
    {
        var file = SettingsFiles.Changed();

        var setting = file.AddInflationSetting();

        setting.Name.ShouldBe("Dutch history 2");
        SettingsFiles.Of(setting).ShouldBe(SettingsFiles.Of(new InflationSetting { Name = "Dutch history 2" }));
        file.InflationSettings[^1].ShouldBeSameAs(setting);
    }

    [Fact]
    public void A_new_tax_setting_has_the_rules_of_its_figures_and_is_named_after_them()
    {
        var file = SettingsFiles.Changed();

        var setting = file.AddTaxSetting(TaxChoice.Newest(Country.Belgium));

        setting.Name.ShouldBe("Belgium (newest)");
        (setting.BasedOn, setting.Changed).ShouldBe((TaxChoice.Newest(Country.Belgium), false));
        setting.Rules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Belgium));
        file.AddTaxSetting(TaxChoice.Of(Country.Germany, 2025)).Name.ShouldBe("Germany 2025 2");
        Should.Throw<ArgumentException>(() => file.AddTaxSetting(TaxChoice.Of(Country.Germany, 1990)));
        Should.Throw<ArgumentNullException>(() => file.AddTaxSetting(null!));
    }

    [Fact]
    public void A_copy_is_numbered_from_the_name_without_its_number()
    {
        var file = SettingsFiles.Changed();

        file.Copy(SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2")).ShouldBe(SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 3"));
        file.Copy(SettingsItem.Engine(EngineKind.Mortgage, "mortgage")).ShouldBe(SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 4"));
        file.Copy(SettingsItem.Tax("Germany 2025")).ShouldBe(SettingsItem.Tax("Germany 2025 2"));
        file.Copy(SettingsItem.Inflation("Sticky high prices")).ShouldBe(SettingsItem.Inflation("Sticky high prices 2"));
    }

    [Fact]
    public void A_copy_holds_the_same_and_is_a_copy()
    {
        var file = SettingsFiles.Changed();

        var copy = file.Copy(SettingsItem.Engine(EngineKind.Mortgage, "Mortgage"));

        var original = file.Engines.Mortgage[0];
        var made = file.Engines.Mortgage[^1];
        made.Name.ShouldBe(copy.Name);
        made.ShouldNotBeSameAs(original);
        (made.Amount, made.InflationSetting, made.TaxSetting).ShouldBe((original.Amount, original.InflationSetting, original.TaxSetting));
        made.AdditionalParts.Clear();
        original.AdditionalParts.ShouldNotBeEmpty();
    }

    [Fact]
    public void Only_an_item_of_a_list_the_file_holds_can_be_copied()
    {
        var file = SettingsFiles.Changed();

        Should.Throw<ArgumentException>(() => file.Copy(SettingsItem.General));
        Should.Throw<ArgumentException>(() => file.Copy(SettingsItem.Tax("Nobody's")));
        Should.Throw<ArgumentException>(() => file.Copy(SettingsItem.Engine(EngineKind.Pension, "Mortgage")));
    }

    [Fact]
    public void Renaming_a_setting_follows_into_the_engines_that_use_it()
    {
        var file = SettingsFiles.Changed();

        file.Rename(SettingsItem.Tax("Germany 2025"), " German rules ");
        file.Rename(SettingsItem.Inflation("dutch history"), "History");

        file.TaxSettings[1].Name.ShouldBe("German rules");
        file.Engines.Mortgage.Select(engine => engine.TaxSetting).ShouldBe(["My rules", "German rules"]);
        file.Engines.Pension[0].TaxSetting.ShouldBe("German rules");
        file.Engines.Mortgage.Select(engine => engine.InflationSetting).ShouldBe(["History", "Sticky high prices"]);
        file.Check().ShouldBeEmpty();
    }

    [Fact]
    public void Renaming_an_engine_changes_only_its_name()
    {
        var file = SettingsFiles.Changed();

        file.Rename(SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2"), "House");

        file.Engines.Mortgage.Select(engine => engine.Name).ShouldBe(["Mortgage", "House"]);
    }

    [Fact]
    public void A_name_can_change_its_case()
    {
        var file = SettingsFiles.Changed();

        file.Rename(SettingsItem.Tax("My rules"), "MY RULES");

        file.TaxSettings[0].Name.ShouldBe("MY RULES");
        file.Engines.Plan[0].TaxSetting.ShouldBe("MY RULES");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("all")]
    [InlineData(" ALL ")]
    [InlineData("Germany 2025")]
    [InlineData("This name is far too long to be used for any item of a settings file")]
    public void Renaming_needs_a_free_name_that_can_be_used(string name)
    {
        var file = SettingsFiles.Changed();
        var before = file.ToJson();

        Should.Throw<ArgumentException>(() => file.Rename(SettingsItem.Tax("My rules"), name));

        file.ToJson().ShouldBe(before);
    }

    [Fact]
    public void Renaming_needs_an_item_of_a_list_the_file_holds()
    {
        var file = SettingsFiles.Changed();

        Should.Throw<ArgumentException>(() => file.Rename(SettingsItem.General, "Shared"));
        Should.Throw<ArgumentException>(() => file.Rename(SettingsItem.Inflation("Nobody's"), "Mine"));
        Should.Throw<ArgumentNullException>(() => file.Rename(SettingsItem.Tax("My rules"), null!));
    }

    [Fact]
    public void An_engines_name_must_be_free_across_every_kind()
    {
        var file = SettingsFiles.Changed();

        Should.Throw<ArgumentException>(() => file.Rename(SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2"), "pension"));
        file.Rename(SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2"), "Germany 2025");
        file.Engines.Mortgage[1].Name.ShouldBe("Germany 2025");
    }

    [Fact]
    public void Removing_a_setting_moves_its_engines_to_the_first_of_its_list_which_they_take()
    {
        var file = SettingsFiles.Changed();

        file.Remove(SettingsItem.Inflation("Sticky high prices"));
        file.Remove(SettingsItem.Tax("My rules"));

        file.InflationSettings.Select(setting => setting.Name).ShouldBe(["Dutch history"]);
        file.TaxSettings.Select(setting => setting.Name).ShouldBe(["Germany 2025"]);
        file.Engines.All.ShouldAllBe(engine => engine.InflationSetting == "Dutch history");
        file.Engines.Plan[0].TaxSetting.ShouldBe("Germany 2025");
        SettingsFiles.Of(file.Engines.Plan[0].TaxRules).ShouldBe(SettingsFiles.Of(TaxSystemPresets.Version(Country.Germany, 2025).Rules));
        (file.Engines.Loan[0].Inflation.Minimum, file.Engines.Loan[0].Inflation.IsFixed).ShouldBe((0.03m, true));
    }

    [Fact]
    public void Removing_an_engine_leaves_the_others()
    {
        var file = SettingsFiles.Changed();

        file.Remove(SettingsItem.Engine(EngineKind.Mortgage, "MORTGAGE"));

        file.Engines.Mortgage.Select(engine => engine.Name).ShouldBe(["Mortgage 2"]);
    }

    [Fact]
    public void The_last_of_a_list_cant_be_removed()
    {
        var file = SettingsFile.Examples();
        var before = file.ToJson();

        Should.Throw<InvalidOperationException>(() => file.Remove(SettingsItem.Inflation("Dutch history")));
        Should.Throw<InvalidOperationException>(() => file.Remove(SettingsItem.Tax("Netherlands (newest)")));
        Should.Throw<InvalidOperationException>(() => file.Remove(SettingsItem.Engine(EngineKind.Pension, "Pension")));

        file.ToJson().ShouldBe(before);
    }

    [Fact]
    public void Removing_needs_an_item_of_a_list_the_file_holds()
    {
        var file = SettingsFiles.Changed();

        Should.Throw<ArgumentException>(() => file.Remove(SettingsItem.General));
        Should.Throw<ArgumentException>(() => file.Remove(SettingsItem.Tax("Nobody's")));
    }

    [Fact]
    public void The_next_name_is_the_name_when_its_free()
    {
        var file = SettingsFiles.Changed();

        file.NextName(SettingsPart.TaxSettings, " Belgium 2026 ").ShouldBe("Belgium 2026");
        file.NextName(SettingsPart.TaxSettings, "Mortgage").ShouldBe("Mortgage");
        file.NextName(SettingsPart.Pension, "Mortgage").ShouldBe("Mortgage 3");
        file.NextName(SettingsPart.InflationSettings, "Dutch history").ShouldBe("Dutch history 2");
        file.NextName(SettingsPart.TaxSettings, "Germany 2025").ShouldBe("Germany 2025 2");
    }

    [Fact]
    public void The_next_name_stays_within_the_longest_name()
    {
        var file = SettingsFiles.Changed();
        var long1 = new string('x', SettingsNames.MaximumLength);
        file.Rename(SettingsItem.Tax("My rules"), long1);

        var next = file.NextName(SettingsPart.TaxSettings, long1);

        next.Length.ShouldBeLessThanOrEqualTo(SettingsNames.MaximumLength);
        next.ShouldEndWith(" 2");
        file.CheckName(SettingsPart.TaxSettings, next).ShouldBeEmpty();
    }

    [Fact]
    public void There_is_no_next_name_for_the_shared_settings() =>
        Should.Throw<ArgumentException>(() => SettingsFiles.Changed().NextName(SettingsPart.General, "Shared"));

    [Theory]
    [InlineData(null, IssueKind.Required)]
    [InlineData(" ", IssueKind.Required)]
    [InlineData("all", IssueKind.Reserved)]
    [InlineData(" All", IssueKind.Reserved)]
    [InlineData("germany 2025", IssueKind.Duplicate)]
    public void A_name_breaks_a_rule(string? name, IssueKind kind) =>
        SettingsFiles.Changed().CheckName(SettingsPart.TaxSettings, name).ShouldBe([new SettingsIssue("Name", kind)]);

    [Fact]
    public void A_name_is_at_most_60_characters() =>
        SettingsFiles.Changed().CheckName(SettingsPart.InflationSettings, new string('x', 61))
            .ShouldBe([new SettingsIssue("Name", IssueKind.MustBeAtMost, 60m)]);

    [Fact]
    public void A_name_may_be_the_one_being_renamed_or_one_of_another_list()
    {
        var file = SettingsFiles.Changed();

        file.CheckName(SettingsPart.TaxSettings, "GERMANY 2025", except: "Germany 2025").ShouldBeEmpty();
        file.CheckName(SettingsPart.InflationSettings, "Germany 2025").ShouldBeEmpty();
        file.CheckName(SettingsPart.Loan, "Dutch history").ShouldBeEmpty();
        file.CheckName(SettingsPart.Loan, "Pension").ShouldBe([new SettingsIssue("Name", IssueKind.Duplicate)]);
    }

    [Fact]
    public void Picking_figures_takes_their_rules_and_a_standard_name_follows_them()
    {
        var file = SettingsFile.Examples();

        file.PickFigures("Netherlands (newest)", TaxChoice.Of(Country.Germany, 2025));

        var tax = file.TaxSettings.Single();
        (tax.Name, tax.BasedOn, tax.Changed).ShouldBe(("Germany 2025", TaxChoice.Of(Country.Germany, 2025), false));
        tax.Rules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.For(Country.Germany, 2025));
        file.Engines.Mortgage[0].TaxSetting.ShouldBe("Germany 2025");
        SettingsFiles.Of(file.Engines.Mortgage[0].TaxRules).ShouldBe(SettingsFiles.Of(tax.Rules));
    }

    [Fact]
    public void A_numbered_standard_name_follows_the_figures_and_finds_a_free_one()
    {
        var file = SettingsFile.Examples();
        file.AddTaxSetting(TaxChoice.Newest(Country.Netherlands));
        file.AddTaxSetting(TaxChoice.Blank());

        file.PickFigures("Netherlands (newest) 2", TaxChoice.Blank());

        file.TaxSettings.Select(tax => tax.Name).ShouldBe(["Netherlands (newest)", "Blank rules 2", "Blank rules"]);
    }

    [Fact]
    public void A_name_of_ones_own_stays_when_picking_figures()
    {
        var file = SettingsFiles.Changed();

        file.PickFigures("My rules", TaxChoice.Blank());

        (file.TaxSettings[0].Name, file.TaxSettings[0].Changed).ShouldBe(("My rules", false));
        file.TaxSettings[0].Rules.IncomeTax.ShouldBeEmpty();
    }

    [Fact]
    public void Picking_needs_a_tax_setting_and_figures()
    {
        var file = SettingsFile.Examples();

        Should.Throw<ArgumentException>(() => file.PickFigures("Nobody's", TaxChoice.Blank()));
        Should.Throw<ArgumentException>(() => file.PickFigures("Netherlands (newest)", TaxChoice.Of(Country.Netherlands, 1990)));
        Should.Throw<ArgumentNullException>(() => file.PickFigures("Netherlands (newest)", null!));
        file.TaxSettings.Single().Name.ShouldBe("Netherlands (newest)");
    }

    [Fact]
    public void Settings_are_found_by_name_whatever_its_case()
    {
        var file = SettingsFiles.Changed();

        file.FindTaxSetting(" germany 2025")!.ShouldBeSameAs(file.TaxSettings[1]);
        file.FindInflationSetting("STICKY HIGH PRICES")!.ShouldBeSameAs(file.InflationSettings[1]);
        file.FindTaxSetting("Nobody's").ShouldBeNull();
        file.FindInflationSetting(null).ShouldBeNull();
    }
}
