using System.Text.Json.Nodes;

namespace InterestEngine.Runner.Tests;

// Files written by version 1 of the format, as the site and the console app wrote them before there were lists, still read:
// each page becomes one engine named after its page, the shared inflation one inflation setting, and the rules in use and
// every preset of one's own a tax setting.
public class SettingsFileVersion1Tests
{
    [Fact]
    public void A_whole_file_of_version_1_reads()
    {
        var read = SettingsFile.Read(SettingsFiles.Version1("changed.json"));

        read.Problem.ShouldBeNull();
        read.Problems.ShouldBeEmpty();
        read.File.ExportedOn.ShouldBe(SettingsFiles.Today);
        read.Items.ShouldBe([
            SettingsItem.General,
            SettingsItem.Inflation("Dutch history"),
            SettingsItem.Tax("My rules"),
            SettingsItem.Tax("Holiday home"),
            SettingsItem.Engine(EngineKind.CompoundInterest, "Compound interest"),
            SettingsItem.Engine(EngineKind.Mortgage, "Mortgage"),
            SettingsItem.Engine(EngineKind.Pension, "Pension"),
            SettingsItem.Engine(EngineKind.Loan, "Loan"),
            SettingsItem.Engine(EngineKind.Plan, "Plan"),
        ]);
    }

    [Fact]
    public void The_shared_settings_keep_the_start_year_the_random_futures_and_the_history()
    {
        var general = SettingsFile.Read(SettingsFiles.Version1("changed.json")).File.General!;

        (general.StartYear, general.IncludeRandomRuns, general.Runs, general.Seed, general.PlanRuns).ShouldBe((2027, true, 300, 9, 150));
        (general.History.Country, general.History.FromYear, general.History.ToYear).ShouldBe((Country.Belgium, 2005, 2020));
    }

    [Fact]
    public void The_shared_inflation_and_movement_become_one_inflation_setting()
    {
        var inflation = SettingsFile.Read(SettingsFiles.Version1("changed.json")).File.InflationSettings.Single();

        inflation.Name.ShouldBe("Dutch history");
        (inflation.Inflation.Minimum, inflation.Inflation.Maximum).ShouldBe((0.015m, 0.045m));
        (inflation.Movement, inflation.Correlation, inflation.Persistence).ShouldBe((MovementKind.Custom, 0.3m, 0.5m));
    }

    [Fact]
    public void Every_preset_of_ones_own_becomes_a_tax_setting_under_its_own_name()
    {
        var taxes = SettingsFile.Read(SettingsFiles.Version1("changed.json")).File.TaxSettings;

        taxes.Select(tax => tax.Name).ShouldBe(["My rules", "Holiday home"]);
        taxes.ShouldAllBe(tax => tax.BasedOn == TaxChoice.Of(Country.Netherlands, 2026));
        taxes.ShouldAllBe(tax => tax.Changed);
        SettingsFiles.Of(taxes[0].Rules).ShouldBe(SettingsFiles.Of(SettingsFiles.MyRules().Rules));
        SettingsFiles.Of(taxes[1].Rules).ShouldBe(SettingsFiles.Of(SettingsFiles.MyRules(increase: 0.02m).Rules));
    }

    [Fact]
    public void Every_page_becomes_an_engine_named_after_it_using_the_settings_in_use()
    {
        var file = SettingsFile.Read(SettingsFiles.Version1("changed.json")).File;

        foreach (var engine in file.Engines.All)
        {
            engine.Currency.ShouldBe(Currency.EUR);
            engine.InflationSetting.ShouldBe("Dutch history");
            if (engine is ITaxedSettings taxed)
            {
                taxed.TaxSetting.ShouldBe("My rules");
            }
        }
    }

    [Fact]
    public void A_page_keeps_what_was_its_own()
    {
        var file = SettingsFile.Read(SettingsFiles.Version1("changed.json")).File;

        file.Engines.CompoundInterest[0].StartingAmount.ShouldBe(2_500m);
        file.Engines.Mortgage[0].AdditionalParts.Single().InterestDeductionMonths.ShouldBe(120);
        file.Engines.Loan[0].Payment.ShouldBe(250m);
        file.Engines.Plan[0].Accounts.Count.ShouldBe(1);
    }

    [Fact]
    public void A_page_calculates_as_it_did_with_the_shared_settings()
    {
        var file = SettingsFile.Read(SettingsFiles.Version1("changed.json")).File;
        var mortgage = file.Resolve(file.Engines.Mortgage[0]);

        mortgage.StartYear.ShouldBe(2027);
        (mortgage.Inflation.Minimum, mortgage.Inflation.Maximum).ShouldBe((0.015m, 0.045m));
        (mortgage.Scenarios.IncludeRandomRuns, mortgage.Scenarios.Runs, mortgage.Scenarios.Seed).ShouldBe((true, 300, 9));
        (mortgage.Scenarios.Movement, mortgage.Scenarios.Correlation, mortgage.Scenarios.Persistence).ShouldBe((MovementKind.Custom, 0.3m, 0.5m));
        SettingsFiles.Of(((ITaxedSettings)mortgage).TaxRules).ShouldBe(SettingsFiles.Of(SettingsFiles.MyRules().Rules));
        file.Resolve(file.Engines.Plan[0]).Scenarios.Runs.ShouldBe(150);
        file.Resolve(file.Engines.Loan[0]).Inflation.IsFixed.ShouldBeTrue();
    }

    [Fact]
    public void The_converted_file_has_no_issues() => SettingsFile.Read(SettingsFiles.Version1("changed.json")).File.Check().ShouldBeEmpty();

    [Fact]
    public void Changed_rules_of_a_preset_become_a_tax_setting_of_their_own_first_in_the_list()
    {
        var json = SettingsFiles.Version1Json("changed.json");
        json.General()["taxRulesChanged"] = true;
        var rules = SettingsFiles.MyRules(increase: 0.03m).Rules;
        json.General()["taxRules"] = JsonNode.Parse(SettingsFiles.Of(rules))!["rules"]!.DeepClone();

        var file = SettingsFiles.Read(json).File;

        file.TaxSettings.Select(tax => tax.Name).ShouldBe(["My rules 2", "My rules", "Holiday home"]);
        (file.TaxSettings[0].BasedOn, file.TaxSettings[0].Changed).ShouldBe((TaxChoice.Of(Country.Netherlands, 2026), true));
        SettingsFiles.Of(file.TaxSettings[0].Rules).ShouldBe(SettingsFiles.Of(rules));
        file.Engines.Pension[0].TaxSetting.ShouldBe("My rules 2");
    }

    [Fact]
    public void Rules_of_a_country_become_a_tax_setting_named_after_them_first_in_the_list()
    {
        var json = SettingsFiles.Version1Json("changed.json");
        json.General()["taxChoice"] = JsonNode.Parse("{\"kind\": \"Country\", \"country\": \"Germany\", \"year\": 2025}");

        var file = SettingsFiles.Read(json).File;

        file.TaxSettings.Select(tax => tax.Name).ShouldBe(["Germany 2025", "My rules", "Holiday home"]);
        (file.TaxSettings[0].BasedOn, file.TaxSettings[0].Changed).ShouldBe((TaxChoice.Of(Country.Germany, 2025), false));
        SettingsFiles.Of(file.TaxSettings[0].Rules).ShouldBe(SettingsFiles.Of(TaxSystemPresets.Version(Country.Germany, 2025).Rules));
        file.Engines.Mortgage[0].TaxSetting.ShouldBe("Germany 2025");
    }

    [Fact]
    public void The_examples_of_version_1_read_as_the_examples()
    {
        var read = SettingsFile.Read(SettingsFiles.Version1("examples.json"));

        read.Problems.ShouldBeEmpty();
        read.File.ShouldHoldTheSameAs(SettingsFile.Examples());
    }

    [Fact]
    public void Converted_settings_take_the_names_given()
    {
        var dutch = new SettingsNames(kind => $"NL {kind}", "Nederlandse geschiedenis", choice => $"NL {choice.Country}");

        var file = SettingsFile.Read(SettingsFiles.Version1("examples.json"), dutch).File;

        file.Items.ShouldBe([
            SettingsItem.General,
            SettingsItem.Inflation("Nederlandse geschiedenis"),
            SettingsItem.Tax("NL Netherlands"),
            SettingsItem.Engine(EngineKind.CompoundInterest, "NL CompoundInterest"),
            SettingsItem.Engine(EngineKind.Mortgage, "NL Mortgage"),
            SettingsItem.Engine(EngineKind.Pension, "NL Pension"),
            SettingsItem.Engine(EngineKind.Loan, "NL Loan"),
            SettingsItem.Engine(EngineKind.Plan, "NL Plan"),
        ]);
        file.Engines.Mortgage[0].TaxSetting.ShouldBe("NL Netherlands");
    }

    [Fact]
    public void A_link_of_version_1_with_one_page_reads_as_an_engine_that_names_no_settings()
    {
        var read = SettingsFile.ReadLinkData(SettingsFiles.Version1("mortgage-only.link"));

        read.Problems.ShouldBeEmpty();
        read.Items.ShouldBe([SettingsItem.Engine(EngineKind.Mortgage, "Mortgage")]);
        var mortgage = read.File.Engines.Mortgage[0];
        (mortgage.TaxSetting, mortgage.InflationSetting, mortgage.Currency).ShouldBe((null, null, Currency.EUR));
        mortgage.Amount.ShouldBe(300_000m);
    }

    [Fact]
    public void An_engine_of_version_1_without_settings_takes_the_first_of_each_list_here_when_imported()
    {
        var here = SettingsFiles.Changed();
        var file = SettingsFile.ReadLinkData(SettingsFiles.Version1("mortgage-only.link")).File;

        var result = file.ImportInto(here, file.Items);

        var mortgage = result.Engines.Mortgage[0];
        (mortgage.Amount, mortgage.InflationSetting, mortgage.TaxSetting).ShouldBe((300_000m, "Dutch history", "My rules"));
        result.Engines.Mortgage.Select(engine => engine.Name).ShouldBe(["Mortgage", "Mortgage 2"]);
    }

    [Fact]
    public void A_damaged_settings_page_of_version_1_damages_the_shared_settings_and_the_lists()
    {
        var json = SettingsFiles.Version1Json("changed.json");
        json.General()["startYear"] = "soon";

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBe([
            new ItemProblem(SettingsPart.General, null, null, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.InflationSettings, null, null, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.TaxSettings, null, null, ImportProblem.Damaged),
        ]);
        read.File.Engines.All.Count.ShouldBe(5);
        read.File.Engines.Mortgage[0].TaxSetting.ShouldBeNull();
    }

    [Fact]
    public void A_damaged_page_of_version_1_is_reported_as_its_engine()
    {
        var json = SettingsFiles.Version1Json("changed.json");
        json["pages"]!["loan"]!["amount"] = "lots";

        SettingsFiles.Read(json).Problems.ShouldBe([new ItemProblem(SettingsPart.Loan, null, null, ImportProblem.Damaged)]);
    }

    [Fact]
    public void Written_again_a_file_of_version_1_is_a_file_of_version_2()
    {
        var file = SettingsFile.Read(SettingsFiles.Version1("changed.json")).File;

        var json = file.Json();

        json["version"]!.GetValue<int>().ShouldBe(2);
        json.ContainsKey("pages").ShouldBeFalse();
        json.ContainsKey("taxPresets").ShouldBeFalse();
        SettingsFile.Read(file.ToJson()).File.ShouldHoldTheSameAs(file);
    }
}
