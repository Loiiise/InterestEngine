namespace InterestEngine.Runner.Tests;

// Importing the chosen items of a file into what this device has: items meet those here by name.
public class SettingsFileImportTests
{
    private static readonly SettingsItem Mortgage2 = SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2");

    [Fact]
    public void Importing_needs_what_is_here_and_the_items()
    {
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().ImportInto(null!, [SettingsItem.General]));
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().ImportInto(SettingsFile.Examples(), (IEnumerable<SettingsItem>)null!));
    }

    [Fact]
    public void Importing_everything_into_the_same_items_makes_this_device_hold_the_file()
    {
        var file = SettingsFiles.Changed();

        file.ImportInto(SettingsFiles.Changed(), file.Items).ShouldHoldTheSameAs(file);
    }

    [Fact]
    public void Importing_everything_replaces_the_items_with_the_same_names_and_adds_the_others()
    {
        var file = SettingsFiles.Changed();

        var result = file.ImportInto(SettingsFile.Examples(), file.Items);

        result.Items.ShouldBe([
            SettingsItem.General,
            SettingsItem.Inflation("Dutch history"),
            SettingsItem.Inflation("Sticky high prices"),
            SettingsItem.Tax("Netherlands (newest)"),
            SettingsItem.Tax("My rules"),
            SettingsItem.Tax("Germany 2025"),
            SettingsItem.Engine(EngineKind.CompoundInterest, "Compound interest"),
            SettingsItem.Engine(EngineKind.Mortgage, "Mortgage"),
            Mortgage2,
            SettingsItem.Engine(EngineKind.Pension, "Pension"),
            SettingsItem.Engine(EngineKind.Loan, "Loan"),
            SettingsItem.Engine(EngineKind.Plan, "Plan"),
        ]);
        SettingsFiles.Of(result.General!).ShouldBe(SettingsFiles.Of(file.General!));
        SettingsFiles.Of(result.InflationSettings[0]).ShouldBe(SettingsFiles.Of(file.InflationSettings[0]));
        result.AsCalculated(result.Engines.Mortgage[0]).ShouldBe(file.AsCalculated(file.Engines.Mortgage[0]));
    }

    [Fact]
    public void Importing_keeps_the_day_and_the_names_of_what_is_here()
    {
        var file = SettingsFiles.Changed();
        var here = SettingsFile.Examples(new SettingsNames(_ => "x", "y", _ => "z"));

        var result = file.ImportInto(here, file.Items);

        result.ExportedOn.ShouldBeNull();
        result.Names.ShouldBeSameAs(here.Names);
        SettingsFile.Examples().ImportInto(SettingsFiles.Changed(), [SettingsItem.General]).ExportedOn.ShouldBe(SettingsFiles.Today);
    }

    [Fact]
    public void An_item_not_chosen_stays_as_it_is()
    {
        var here = SettingsFiles.Changed();
        here.Engines.Loan[0].Amount = 1m;
        var file = SettingsFiles.Changed();
        file.Engines.Plan[0].Years = 3;

        var result = file.ImportInto(here, [SettingsItem.Engine(EngineKind.Plan, "Plan")]);

        result.Engines.Loan[0].Amount.ShouldBe(1m);
        result.Engines.Plan[0].Years.ShouldBe(3);
        SettingsFiles.Of(result.General!).ShouldBe(SettingsFiles.Of(here.General!));
    }

    [Fact]
    public void An_item_the_file_doesnt_hold_is_passed_over()
    {
        var here = SettingsFile.Examples();

        var result = SettingsFiles.Changed().Only([SettingsItem.Engine(EngineKind.Loan, "Loan")])
            .ImportInto(here, [SettingsItem.General, SettingsItem.Engine(EngineKind.Loan, "Loan"), SettingsItem.Tax("Nobody's")]);

        SettingsFiles.Of(result.General!).ShouldBe(SettingsFiles.Of(here.General!));
        result.Engines.Loan[0].Amount.ShouldBe(9_000m);
        result.TaxSettings.Select(tax => tax.Name).ShouldBe(["Netherlands (newest)"]);
    }

    [Fact]
    public void A_new_item_is_added_at_the_end_of_its_list()
    {
        var result = SettingsFiles.Changed().ImportInto(SettingsFile.Examples(), [Mortgage2]);

        result.Engines.Mortgage.Select(engine => engine.Name).ShouldBe(["Mortgage", "Mortgage 2"]);
        result.Engines.Mortgage[1].Amount.ShouldBe(250_000m);
    }

    [Fact]
    public void An_item_with_a_name_here_replaces_it_where_it_is_and_takes_the_files_name()
    {
        var here = SettingsFiles.Changed();
        here.InflationSettings.Reverse();
        var file = SettingsFiles.Changed();
        file.InflationSettings[1].Name = "STICKY HIGH PRICES";
        file.InflationSettings[1].Persistence = 0.95m;

        var result = file.ImportInto(here, [SettingsItem.Inflation("STICKY HIGH PRICES")]);

        result.InflationSettings.Select(setting => setting.Name).ShouldBe(["STICKY HIGH PRICES", "Dutch history"]);
        result.InflationSettings[0].Persistence.ShouldBe(0.95m);
    }

    [Fact]
    public void A_chosen_engine_brings_the_settings_it_uses()
    {
        var result = SettingsFiles.Changed().ImportInto(SettingsFile.Examples(), [Mortgage2]);

        result.InflationSettings.Select(setting => setting.Name).ShouldBe(["Dutch history", "Sticky high prices"]);
        result.TaxSettings.Select(setting => setting.Name).ShouldBe(["Netherlands (newest)", "Germany 2025"]);
    }

    [Fact]
    public void Settings_an_engine_brings_replace_those_with_the_same_name()
    {
        var here = SettingsFiles.Changed();
        here.InflationSettings[1].Persistence = 0.1m;

        var result = SettingsFiles.Changed().ImportInto(here, [Mortgage2]);

        result.InflationSettings[1].Persistence.ShouldBe(0.85m);
    }

    [Fact]
    public void An_imported_engine_takes_its_settings_as_they_are_after_the_import()
    {
        var here = SettingsFile.Examples();
        here.General!.StartYear = 2040;

        var result = SettingsFiles.Changed().ImportInto(here, [Mortgage2]);

        var mortgage = result.Engines.Mortgage[1];
        mortgage.StartYear.ShouldBe(2040);
        (mortgage.Inflation.Minimum, mortgage.Inflation.Maximum).ShouldBe((0.03m, 0.06m));
        mortgage.Scenarios.Persistence.ShouldBe(0.85m);
        SettingsFiles.Of(mortgage.TaxRules).ShouldBe(SettingsFiles.Of(TaxSystemPresets.Version(Country.Germany, 2025).Rules));
    }

    [Fact]
    public void An_engine_takes_the_imported_shared_settings()
    {
        var file = SettingsFiles.Changed();

        var result = file.ImportInto(SettingsFile.Examples(), [SettingsItem.General, Mortgage2]);

        result.Engines.Mortgage[1].StartYear.ShouldBe(2027);
        result.Engines.Mortgage[1].Scenarios.Runs.ShouldBe(300);
    }

    [Fact]
    public void An_engine_under_a_name_another_kind_has_here_replaces_that_one()
    {
        var file = new SettingsFile { Engines = new() { Pension = [new PensionSettings { Name = "Mortgage", InflationSetting = "Dutch history", TaxSetting = "Netherlands (newest)" }] } };

        var result = file.ImportInto(SettingsFile.Examples(), file.Items);

        result.Engines.Mortgage.ShouldBeEmpty();
        result.Engines.Pension.Select(engine => engine.Name).ShouldBe(["Pension", "Mortgage"]);
    }

    [Fact]
    public void A_tax_setting_whose_rules_differ_from_its_figures_counts_as_changed()
    {
        var file = SettingsFiles.Changed();
        file.TaxSettings[1].Rules.IncomeTax[0].Brackets[0].Rate = 0.5m;

        var result = file.ImportInto(SettingsFile.Examples(), [SettingsItem.Tax("Germany 2025")]);

        var germany = result.TaxSettings.Single(tax => tax.Name == "Germany 2025");
        germany.Changed.ShouldBeTrue();
        germany.Rules.IncomeTax[0].Brackets[0].Rate.ShouldBe(0.5m);
    }

    [Fact]
    public void A_tax_setting_that_follows_its_figures_stays_unchanged()
    {
        var result = SettingsFiles.Changed().ImportInto(SettingsFile.Examples(), [SettingsItem.Tax("Germany 2025")]);

        result.TaxSettings.Single(tax => tax.Name == "Germany 2025").Changed.ShouldBeFalse();
    }

    [Fact]
    public void A_tax_setting_whose_figures_are_gone_keeps_its_rules_as_changed_ones()
    {
        var file = SettingsFiles.Changed();
        file.TaxSettings[1].BasedOn = TaxChoice.Of(Country.Croatia, 1990);

        var result = file.ImportInto(SettingsFile.Examples(), [SettingsItem.Tax("Germany 2025")]);

        var germany = result.TaxSettings.Single(tax => tax.Name == "Germany 2025");
        germany.Changed.ShouldBeTrue();
        SettingsFiles.Of(germany.Rules).ShouldBe(SettingsFiles.Of(TaxSystemPresets.Version(Country.Germany, 2025).Rules));
    }

    [Fact]
    public void Changed_rules_stay_as_they_are()
    {
        var result = SettingsFiles.Changed().ImportInto(SettingsFile.Examples(), [SettingsItem.Tax("My rules")]);

        var mine = result.TaxSettings.Single(tax => tax.Name == "My rules");
        mine.Changed.ShouldBeTrue();
        SettingsFiles.Of(mine.Rules).ShouldBe(SettingsFiles.Of(SettingsFiles.MyRules().Rules));
    }

    [Fact]
    public void Engines_here_take_settings_that_an_import_replaced()
    {
        var file = SettingsFiles.Changed();
        file.InflationSettings[0].Inflation = Samples.Between(0.04m, 0.05m);

        var result = file.ImportInto(SettingsFile.Examples(), [SettingsItem.Inflation("Dutch history")]);

        result.Engines.All.Where(engine => engine is not LoanSettings)
            .ShouldAllBe(engine => engine.Inflation.Minimum == 0.04m && engine.Inflation.Maximum == 0.05m);
    }

    [Fact]
    public void What_is_here_isnt_changed()
    {
        var here = SettingsFile.Examples();
        var before = here.ToJson();

        SettingsFiles.Changed().ImportInto(here, SettingsFiles.Changed().Items);

        here.ToJson().ShouldBe(before);
    }

    [Fact]
    public void The_result_shares_nothing_with_the_file_or_what_is_here()
    {
        var file = SettingsFiles.Changed();
        var here = SettingsFile.Examples();
        var result = file.ImportInto(here, [SettingsItem.General, Mortgage2, SettingsItem.Tax("My rules")]);
        var before = (file.ToJson(), here.ToJson());

        result.General!.StartYear = 1999;
        result.Engines.Mortgage[1].AdditionalParts.Add(new());
        result.Engines.Loan[0].Amount = 1m;
        result.TaxSettings[0].Rules.IncomeTax.Clear();
        result.TaxSettings[^1].Rules.IncomeTax.Clear();

        (file.ToJson(), here.ToJson()).ShouldBe(before);
    }

    [Fact]
    public void Importing_the_examples_puts_the_examples_back_and_keeps_the_other_items()
    {
        var examples = SettingsFile.Examples();

        var result = examples.ImportInto(SettingsFiles.Changed(), examples.Items);

        SettingsFiles.Of(result.General!).ShouldBe(SettingsFiles.Of(new GeneralSettings()));
        result.InflationSettings.Select(SettingsFiles.Of).ShouldBe([SettingsFiles.Of(new InflationSetting()), SettingsFiles.Of(SettingsFiles.StickyPrices())]);
        result.TaxSettings.Select(tax => tax.Name).ShouldBe(["My rules", "Germany 2025", "Netherlands (newest)"]);
        result.Engines.Mortgage.Select(engine => engine.Name).ShouldBe(["Mortgage", "Mortgage 2"]);
        result.Engines.Mortgage[0].Amount.ShouldBe(new MortgageSettings().Amount);
    }
}
