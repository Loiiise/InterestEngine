using System.Text.Json.Nodes;

namespace InterestEngine.Runner.Tests;

// Everything a visitor set, as one file: which items it holds, what an export takes, and how the file writes them.
public class SettingsFileTests
{
    private static readonly string[] Applied = ["startYear", "inflation", "scenarios", "taxRules"];

    [Fact]
    public void The_examples_are_what_a_new_visitor_has()
    {
        var examples = SettingsFile.Examples();

        examples.ExportedOn.ShouldBeNull();
        SettingsFiles.Of(examples.General!).ShouldBe(SettingsFiles.Of(new GeneralSettings()));
        examples.InflationSettings.Select(SettingsFiles.Of).ShouldBe([SettingsFiles.Of(new InflationSetting())]);
        examples.TaxSettings.Select(SettingsFiles.Of).ShouldBe([SettingsFiles.Of(new TaxSetting())]);
        examples.Engines.All.Select(engine => engine.Name).ShouldBe(["Compound interest", "Mortgage", "Pension", "Loan", "Plan"]);
        examples.Engines.Plan.Single().Accounts.Count.ShouldBe(PlanSettings.Example().Accounts.Count);
        examples.Engines.Mortgage.Single().Amount.ShouldBe(new MortgageSettings().Amount);
    }

    [Fact]
    public void Every_example_engine_uses_the_example_settings()
    {
        foreach (var engine in SettingsFile.Examples().Engines.All)
        {
            engine.InflationSetting.ShouldBe("Dutch history");
            if (engine is ITaxedSettings taxed)
            {
                taxed.TaxSetting.ShouldBe("Netherlands (newest)");
            }
        }
    }

    [Fact]
    public void The_example_engines_have_taken_their_settings()
    {
        var examples = SettingsFile.Examples();

        foreach (var engine in examples.Engines.All)
        {
            SettingsFiles.Of(engine).ShouldBe(examples.AsCalculated(engine));
        }
    }

    [Fact]
    public void The_examples_take_the_names_given()
    {
        var dutch = new SettingsNames(kind => $"NL {kind}", "Nederlandse geschiedenis", _ => "Nederland (nieuwste)");

        var examples = SettingsFile.Examples(dutch);

        examples.Names.ShouldBeSameAs(dutch);
        examples.InflationSettings.Single().Name.ShouldBe("Nederlandse geschiedenis");
        examples.TaxSettings.Single().Name.ShouldBe("Nederland (nieuwste)");
        examples.Engines.Mortgage.Single().Name.ShouldBe("NL Mortgage");
        examples.Engines.Mortgage.Single().TaxSetting.ShouldBe("Nederland (nieuwste)");
        examples.Check().ShouldBeEmpty();
    }

    [Fact]
    public void A_new_file_names_in_english() => new SettingsFile().Names.ShouldBeSameAs(SettingsNames.English);

    [Fact]
    public void The_examples_hold_every_part_but_the_version_1_settings_page() =>
        SettingsFile.Examples().Parts.ShouldBe(Enum.GetValues<SettingsPart>().Where(part => part != SettingsPart.SettingsPage));

    [Fact]
    public void The_items_are_listed_in_the_order_of_the_parts_and_the_lists()
    {
        SettingsFiles.Changed().Items.ShouldBe([
            SettingsItem.General,
            SettingsItem.Inflation("Dutch history"),
            SettingsItem.Inflation("Sticky high prices"),
            SettingsItem.Tax("My rules"),
            SettingsItem.Tax("Germany 2025"),
            SettingsItem.Engine(EngineKind.CompoundInterest, "Compound interest"),
            SettingsItem.Engine(EngineKind.Mortgage, "Mortgage"),
            SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2"),
            SettingsItem.Engine(EngineKind.Pension, "Pension"),
            SettingsItem.Engine(EngineKind.Loan, "Loan"),
            SettingsItem.Engine(EngineKind.Plan, "Plan"),
        ]);
        new SettingsFile().Items.ShouldBeEmpty();
    }

    [Fact]
    public void A_file_holds_the_parts_it_has_items_of()
    {
        new SettingsFile { General = new(), Engines = new() { Plan = [new()] } }.Parts.ShouldBe([SettingsPart.General, SettingsPart.Plan]);
        new SettingsFile { TaxSettings = [new()], Engines = new() { Loan = [new()], Mortgage = [new()] } }.Parts
            .ShouldBe([SettingsPart.TaxSettings, SettingsPart.Mortgage, SettingsPart.Loan]);
        new SettingsFile().Parts.ShouldBeEmpty();
    }

    [Fact]
    public void Only_keeps_the_chosen_items_it_holds()
    {
        var file = SettingsFiles.Changed();

        file.Only([SettingsItem.Tax("Germany 2025"), SettingsItem.General, SettingsItem.Inflation("Nobody's")]).Items
            .ShouldBe([SettingsItem.General, SettingsItem.Tax("Germany 2025")]);
        file.Only(Array.Empty<SettingsItem>()).Items.ShouldBeEmpty();
    }

    [Fact]
    public void Only_takes_along_the_settings_the_chosen_engines_use()
    {
        var file = SettingsFiles.Changed();

        file.Only([SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2")]).Items.ShouldBe([
            SettingsItem.Inflation("Sticky high prices"),
            SettingsItem.Tax("Germany 2025"),
            SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2"),
        ]);
        file.Only([SettingsItem.Engine(EngineKind.Loan, "Loan")]).Items.ShouldBe([
            SettingsItem.Inflation("Sticky high prices"), SettingsItem.Engine(EngineKind.Loan, "Loan"),
        ]);
    }

    [Fact]
    public void Only_takes_along_no_settings_an_engine_names_that_the_file_doesnt_have()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Loan[0].InflationSetting = "Nobody's";

        file.Only([SettingsItem.Engine(EngineKind.Loan, "Loan")]).Items.ShouldBe([SettingsItem.Engine(EngineKind.Loan, "Loan")]);
    }

    [Fact]
    public void Only_keeps_the_items_whatever_the_case_of_their_names() =>
        SettingsFiles.Changed().Only([SettingsItem.Tax(" germany 2025 ")]).Items.ShouldBe([SettingsItem.Tax("Germany 2025")]);

    [Fact]
    public void Only_by_part_keeps_every_item_of_the_chosen_parts()
    {
        var file = SettingsFiles.Changed();

        file.Only([SettingsPart.Plan, SettingsPart.TaxSettings, SettingsPart.General]).Items.ShouldBe([
            SettingsItem.General,
            SettingsItem.Inflation("Dutch history"),
            SettingsItem.Tax("My rules"),
            SettingsItem.Tax("Germany 2025"),
            SettingsItem.Engine(EngineKind.Plan, "Plan"),
        ]);
        new SettingsFile { Engines = new() { Loan = [new()] } }.Only([SettingsPart.Plan]).Items.ShouldBeEmpty();
    }

    [Fact]
    public void Only_keeps_the_day_and_the_names()
    {
        var file = SettingsFiles.Changed();
        file.Names = new SettingsNames(_ => "x", "y", _ => "z");

        var copy = file.Only([SettingsItem.General]);

        copy.ExportedOn.ShouldBe(SettingsFiles.Today);
        copy.Names.ShouldBeSameAs(file.Names);
    }

    [Fact]
    public void Only_copies_the_settings()
    {
        var file = SettingsFiles.Changed();
        var before = file.ToJson();

        var copy = file.Only(file.Items);
        copy.General!.StartYear = 1999;
        copy.InflationSettings[0].Inflation.Maximum = 0.2m;
        copy.TaxSettings[0].Rules.IncomeTax.Clear();
        copy.Engines.Plan[0].Years = 1;
        copy.Engines.Mortgage[0].AdditionalParts.Clear();

        file.ToJson().ShouldBe(before);
    }

    [Fact]
    public void Only_needs_the_items()
    {
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().Only((IEnumerable<SettingsItem>)null!));
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().Only((IEnumerable<SettingsPart>)null!));
    }

    [Fact]
    public void The_file_carries_the_marker_the_version_and_the_day()
    {
        var json = SettingsFiles.Changed().Json();

        json["format"]!.GetValue<string>().ShouldBe(SettingsFile.Format);
        json["version"]!.GetValue<int>().ShouldBe(2);
        json["exportedOn"]!.GetValue<string>().ShouldBe("2026-12-04");
    }

    [Fact]
    public void A_file_without_a_day_doesnt_name_one() =>
        new SettingsFile { General = new() }.Json().ContainsKey("exportedOn").ShouldBeFalse();

    [Fact]
    public void The_file_is_indented_to_be_read() => SettingsFiles.Changed().ToJson().ShouldContain("\n  \"format\"");

    [Fact]
    public void The_parts_are_written_in_their_order() =>
        SettingsFiles.Changed().Json().Select(part => part.Key)
            .ShouldBe(["format", "version", "exportedOn", "general", "inflationSettings", "taxSettings", "engines"]);

    [Fact]
    public void The_engines_are_written_under_their_kinds_in_the_order_of_the_kinds()
    {
        var engines = SettingsFiles.Changed().Json()["engines"]!.AsObject();

        engines.Select(kind => kind.Key).ShouldBe(["compoundInterest", "mortgage", "pension", "loan", "plan"]);
        engines["mortgage"]!.AsArray().Select(engine => engine!["name"]!.GetValue<string>()).ShouldBe(["Mortgage", "Mortgage 2"]);
    }

    [Fact]
    public void An_engine_leaves_out_what_it_takes_from_its_settings()
    {
        foreach (var (kind, list) in SettingsFiles.Changed().Json()["engines"]!.AsObject())
        {
            foreach (var engine in list!.AsArray())
            {
                foreach (var applied in Applied)
                {
                    engine!.AsObject().ContainsKey(applied).ShouldBeFalse($"{kind} holds {applied}");
                }
            }
        }
    }

    [Fact]
    public void An_engine_keeps_what_is_its_own()
    {
        var json = SettingsFiles.Changed().Json();

        json.Engine("compoundInterest")["startingAmount"]!.GetValue<decimal>().ShouldBe(2_500m);
        json.Engine("mortgage")["additionalParts"]!.AsArray().Count.ShouldBe(1);
        json.Engine("mortgage", 1)["amount"]!.GetValue<decimal>().ShouldBe(250_000m);
        json.Engine("loan")["engine"]!.GetValue<string>().ShouldBe("Loan");
        json.Engine("plan")["accounts"]!.AsArray().Count.ShouldBe(1);
    }

    [Fact]
    public void An_engine_writes_its_name_its_currency_and_the_settings_it_uses()
    {
        var json = SettingsFiles.Changed().Json();

        var mortgage = json.Engine("mortgage", 1);
        mortgage["name"]!.GetValue<string>().ShouldBe("Mortgage 2");
        mortgage["currency"]!.GetValue<string>().ShouldBe("EUR");
        mortgage["inflationSetting"]!.GetValue<string>().ShouldBe("Sticky high prices");
        mortgage["taxSetting"]!.GetValue<string>().ShouldBe("Germany 2025");
        json.Engine("loan").ContainsKey("taxSetting").ShouldBeFalse();
    }

    [Fact]
    public void Settings_an_engine_doesnt_name_arent_written()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Pension[0].TaxSetting = null;
        file.Engines.Pension[0].InflationSetting = null;

        var pension = file.Json().Engine("pension");

        pension.ContainsKey("taxSetting").ShouldBeFalse();
        pension.ContainsKey("inflationSetting").ShouldBeFalse();
    }

    [Fact]
    public void The_shared_settings_hold_the_start_year_the_random_futures_and_the_history()
    {
        var general = SettingsFiles.Changed().Json().General();

        general["startYear"]!.GetValue<int>().ShouldBe(2027);
        general["includeRandomRuns"]!.GetValue<bool>().ShouldBeTrue();
        general["runs"]!.GetValue<int>().ShouldBe(300);
        general["seed"]!.GetValue<int>().ShouldBe(9);
        general["planRuns"]!.GetValue<int>().ShouldBe(150);
        general["history"]!["country"]!.GetValue<string>().ShouldBe("Belgium");
        general.ContainsKey("currency").ShouldBeFalse();
        general.ContainsKey("inflation").ShouldBeFalse();
        general.ContainsKey("taxRules").ShouldBeFalse();
    }

    [Fact]
    public void An_inflation_setting_holds_its_range_and_how_the_rates_move()
    {
        var sticky = SettingsFiles.Changed().Json().Inflation(1);

        sticky["name"]!.GetValue<string>().ShouldBe("Sticky high prices");
        sticky["inflation"]!["minimum"]!.GetValue<decimal>().ShouldBe(0.03m);
        sticky["movement"]!.GetValue<string>().ShouldBe("Custom");
        sticky["correlation"]!.GetValue<decimal>().ShouldBe(0.5m);
        sticky["persistence"]!.GetValue<decimal>().ShouldBe(0.85m);
    }

    [Fact]
    public void A_tax_setting_is_written_whole_even_when_its_rules_follow_its_figures()
    {
        var germany = SettingsFiles.Changed().Json().Tax(1);

        germany["name"]!.GetValue<string>().ShouldBe("Germany 2025");
        germany["basedOn"]!["country"]!.GetValue<string>().ShouldBe("Germany");
        germany["basedOn"]!["year"]!.GetValue<int>().ShouldBe(2025);
        germany["changed"]!.GetValue<bool>().ShouldBeFalse();
        germany.ContainsKey("rules").ShouldBeTrue();
    }

    [Fact]
    public void Changed_rules_are_written_out_and_say_so()
    {
        var mine = SettingsFiles.Changed().Json().Tax();

        mine["changed"]!.GetValue<bool>().ShouldBeTrue();
        mine["rules"]!["amountsIndexation"]!["annualIncrease"]!.GetValue<decimal>().ShouldBe(0.01m);
    }

    [Fact]
    public void Parts_that_arent_held_arent_written()
    {
        var loanOnly = new SettingsFile { Engines = new() { Loan = [new()] } }.Json();
        loanOnly.ContainsKey("general").ShouldBeFalse();
        loanOnly.ContainsKey("inflationSettings").ShouldBeFalse();
        loanOnly.ContainsKey("taxSettings").ShouldBeFalse();
        loanOnly["engines"]!.AsObject().Select(kind => kind.Key).ShouldBe(["loan"]);

        new SettingsFile { General = new() }.Json().ContainsKey("engines").ShouldBeFalse();
    }

    [Fact]
    public void Every_item_survives_a_round_trip()
    {
        var file = SettingsFiles.Changed();

        var read = SettingsFile.Read(file.ToJson());

        read.Problem.ShouldBeNull();
        read.Problems.ShouldBeEmpty();
        read.File.ShouldHoldTheSameAs(file);
        read.File.ExportedOn.ShouldBe(SettingsFiles.Today);
    }

    [Fact]
    public void The_examples_survive_a_round_trip() =>
        SettingsFile.Read(SettingsFile.Examples().ToJson()).File.ShouldHoldTheSameAs(SettingsFile.Examples());

    [Fact]
    public void Each_item_survives_a_round_trip_on_its_own()
    {
        var changed = SettingsFiles.Changed();
        foreach (var item in changed.Items)
        {
            var file = changed.Only([item]);

            SettingsFile.Read(file.ToJson()).File.ShouldHoldTheSameAs(file);
        }
    }

    [Fact]
    public void An_engine_read_back_calculates_as_the_engine_that_was_written()
    {
        // The engines leave out exactly what their settings give them, so given those again they're whole.
        var file = SettingsFiles.Changed();
        var read = SettingsFile.Read(file.ToJson()).File;

        read.AsCalculated(read.Engines.Mortgage[1]).ShouldBe(file.AsCalculated(file.Engines.Mortgage[1]));
        read.AsCalculated(read.Engines.Plan[0]).ShouldBe(file.AsCalculated(file.Engines.Plan[0]));
        read.Engines.Mortgage[0].AdditionalParts.Single().InterestDeductionMonths.ShouldBe(120);
        read.Engines.Loan[0].Payment.ShouldBe(250m);
    }

    [Fact]
    public void Reading_names_with_the_names_given()
    {
        var dutch = new SettingsNames(_ => "x", "y", _ => "z");

        SettingsFile.Read(SettingsFiles.Changed().ToJson(), dutch).File.Names.ShouldBeSameAs(dutch);
        SettingsFile.Read(SettingsFiles.Changed().ToJson()).File.Names.ShouldBeSameAs(SettingsNames.English);
    }

    [Fact]
    public void Writing_leaves_the_settings_as_they_are()
    {
        var file = SettingsFiles.Changed();
        var mortgage = SettingsFiles.Of(file.Engines.Mortgage[0]);
        var tax = SettingsFiles.Of(file.TaxSettings[1]);

        file.ToJson();
        file.ToLinkData();

        SettingsFiles.Of(file.Engines.Mortgage[0]).ShouldBe(mortgage);
        SettingsFiles.Of(file.TaxSettings[1]).ShouldBe(tax);
    }
}
