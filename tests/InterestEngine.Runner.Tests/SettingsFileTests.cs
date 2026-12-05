using System.Text.Json.Nodes;

namespace InterestEngine.Runner.Tests;

// Everything a visitor set, as one file: which parts it holds, and how it writes them.
public class SettingsFileTests
{
    private static readonly string[] Shared = ["startYear", "currency", "inflation", "scenarios", "taxRules"];

    [Fact]
    public void The_examples_are_what_a_new_visitor_has()
    {
        var examples = SettingsFile.Examples();

        examples.ExportedOn.ShouldBeNull();
        SettingsFiles.Of(examples.General!).ShouldBe(SettingsFiles.Of(new GeneralSettings()));
        examples.TaxPresets!.Presets.ShouldBeEmpty();
        SettingsFiles.Of(examples.CompoundInterest!).ShouldBe(SettingsFiles.Of(new CompoundInterestSettings()));
        SettingsFiles.Of(examples.Mortgage!).ShouldBe(SettingsFiles.Of(new MortgageSettings()));
        SettingsFiles.Of(examples.Pension!).ShouldBe(SettingsFiles.Of(new PensionSettings()));
        SettingsFiles.Of(examples.Loan!).ShouldBe(SettingsFiles.Of(new LoanSettings()));
        SettingsFiles.Of(examples.Plan!).ShouldBe(SettingsFiles.Of(PlanSettings.Example()));
    }

    [Fact]
    public void The_examples_hold_every_part() => SettingsFile.Examples().Parts.ShouldBe(Enum.GetValues<SettingsPart>());

    [Fact]
    public void A_file_holds_the_parts_that_are_set_in_the_order_of_the_parts()
    {
        new SettingsFile { Plan = new(), General = new() }.Parts.ShouldBe([SettingsPart.SettingsPage, SettingsPart.Plan]);
        new SettingsFile { Loan = new(), Mortgage = new() }.Parts.ShouldBe([SettingsPart.Mortgage, SettingsPart.Loan]);
        new SettingsFile().Parts.ShouldBeEmpty();
    }

    [Fact]
    public void Presets_alone_are_no_settings_page() =>
        new SettingsFile { TaxPresets = SettingsFiles.Presets(SettingsFiles.Preset("My rules")) }.Parts.ShouldBeEmpty();

    [Fact]
    public void Only_keeps_the_chosen_parts_it_holds()
    {
        var file = SettingsFiles.Changed();

        file.Only([SettingsPart.Plan, SettingsPart.Loan, SettingsPart.SettingsPage]).Parts
            .ShouldBe([SettingsPart.SettingsPage, SettingsPart.Loan, SettingsPart.Plan]);
        new SettingsFile { Loan = new() }.Only([SettingsPart.Plan]).Parts.ShouldBeEmpty();
        file.Only([]).Parts.ShouldBeEmpty();
    }

    [Fact]
    public void Only_keeps_the_day_and_the_presets()
    {
        var copy = SettingsFiles.Changed().Only([SettingsPart.SettingsPage]);

        copy.ExportedOn.ShouldBe(SettingsFiles.Today);
        copy.TaxPresets!.Presets.Select(preset => preset.Name).ShouldBe(["My rules", "Holiday home"]);
    }

    [Fact]
    public void Only_copies_the_settings()
    {
        var file = SettingsFiles.Changed();
        var before = file.ToJson();

        var copy = file.Only(Enum.GetValues<SettingsPart>());
        copy.General!.StartYear = 1999;
        copy.TaxPresets!.Presets.Clear();
        copy.Plan!.Years = 1;
        copy.Mortgage!.AdditionalParts.Clear();

        file.ToJson().ShouldBe(before);
    }

    [Fact]
    public void Only_needs_the_parts() => Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().Only(null!));

    [Fact]
    public void The_file_carries_the_marker_the_version_and_the_day()
    {
        var json = SettingsFiles.Changed().Json();

        json["format"]!.GetValue<string>().ShouldBe(SettingsFile.Format);
        json["version"]!.GetValue<int>().ShouldBe(RunnerJson.CurrentVersion);
        json["exportedOn"]!.GetValue<string>().ShouldBe("2026-12-04");
    }

    [Fact]
    public void A_file_without_a_day_doesnt_name_one() =>
        new SettingsFile { Loan = new() }.Json().ContainsKey("exportedOn").ShouldBeFalse();

    [Fact]
    public void The_file_is_indented_to_be_read() => SettingsFiles.Changed().ToJson().ShouldContain("\n  \"format\"");

    [Fact]
    public void The_pages_are_written_under_their_names_in_the_order_of_the_parts() =>
        SettingsFiles.Changed().Json()["pages"]!.AsObject().Select(page => page.Key)
            .ShouldBe(["compoundInterest", "mortgage", "pension", "loan", "plan"]);

    [Fact]
    public void A_page_leaves_out_what_it_takes_from_the_settings_page()
    {
        var json = SettingsFiles.Changed().Json();

        foreach (var (name, page) in json["pages"]!.AsObject())
        {
            foreach (var shared in Shared)
            {
                page!.AsObject().ContainsKey(shared).ShouldBeFalse($"{name} holds {shared}");
            }
        }
    }

    [Fact]
    public void A_page_keeps_what_is_its_own()
    {
        var json = SettingsFiles.Changed().Json();

        json.Page("compoundInterest")["startingAmount"]!.GetValue<decimal>().ShouldBe(2_500m);
        json.Page("mortgage")["additionalParts"]!.AsArray().Count.ShouldBe(1);
        json.Page("loan")["engine"]!.GetValue<string>().ShouldBe("Loan");
        json.Page("plan")["accounts"]!.AsArray().Count.ShouldBe(1);
    }

    [Fact]
    public void The_settings_page_holds_the_shared_settings()
    {
        var general = SettingsFiles.Changed().Json().General();

        general["startYear"]!.GetValue<int>().ShouldBe(2027);
        general["inflation"]!["minimum"]!.GetValue<decimal>().ShouldBe(0.015m);
        general["scenarios"]!["seed"]!.GetValue<int>().ShouldBe(9);
        general["history"]!["country"]!.GetValue<string>().ShouldBe("Belgium");
    }

    [Fact]
    public void Parts_that_arent_held_arent_written()
    {
        var loanOnly = new SettingsFile { Loan = new() }.Json();
        loanOnly.ContainsKey("general").ShouldBeFalse();
        loanOnly.ContainsKey("taxPresets").ShouldBeFalse();
        loanOnly["pages"]!.AsObject().Select(page => page.Key).ShouldBe(["loan"]);

        new SettingsFile { General = new() }.Json().ContainsKey("pages").ShouldBeFalse();
    }

    [Fact]
    public void The_presets_go_with_the_shared_settings_even_when_there_are_none() =>
        new SettingsFile { General = new() }.Json()["taxPresets"]!["presets"]!.AsArray().ShouldBeEmpty();

    [Fact]
    public void Presets_without_shared_settings_arent_written() =>
        new SettingsFile { TaxPresets = SettingsFiles.Presets(SettingsFiles.Preset("My rules")) }.Json()
            .ContainsKey("taxPresets").ShouldBeFalse();

    [Fact]
    public void Unchanged_rules_of_a_country_are_named_not_written_out()
    {
        var general = new SettingsFile { General = new() { TaxChoice = TaxChoice.Of(Country.Germany, 2025), TaxRules = TaxSystemPresets.Version(Country.Germany, 2025).Rules } }
            .Json().General();

        general.ContainsKey("taxRules").ShouldBeFalse();
        general["taxChoice"]!["country"]!.GetValue<string>().ShouldBe("Germany");
    }

    [Fact]
    public void Unchanged_rules_of_a_preset_in_the_file_are_named_not_written_out() =>
        SettingsFiles.Changed().Json().General().ContainsKey("taxRules").ShouldBeFalse();

    [Fact]
    public void Unchanged_blank_rules_are_named_not_written_out() =>
        new SettingsFile { General = new() { TaxChoice = TaxChoice.Blank(), TaxRules = new() } }.Json().General()
            .ContainsKey("taxRules").ShouldBeFalse();

    [Fact]
    public void Changed_rules_are_written_out()
    {
        var file = SettingsFiles.Changed();
        file.General!.TaxRulesChanged = true;

        file.Json().General().ContainsKey("taxRules").ShouldBeTrue();
    }

    [Fact]
    public void Rules_of_a_preset_the_file_doesnt_hold_are_written_out()
    {
        var file = SettingsFiles.Changed().Only([SettingsPart.SettingsPage]);
        file.TaxPresets = new OwnTaxPresets();

        file.Json().General().ContainsKey("taxRules").ShouldBeTrue();
    }

    [Fact]
    public void Rules_the_site_cant_rebuild_are_written_out() =>
        new SettingsFile { General = new() { TaxChoice = TaxChoice.Of(Country.Croatia, 2010) } }.Json().General()
            .ContainsKey("taxRules").ShouldBeTrue();

    [Fact]
    public void Every_part_survives_a_round_trip()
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
    public void Changed_rules_survive_a_round_trip()
    {
        var file = SettingsFiles.Changed();
        file.General!.TaxRules.AmountsIndexation.InflationLinkage = 0.5m;
        file.General.TaxRulesChanged = true;

        SettingsFile.Read(file.ToJson()).File.ShouldHoldTheSameAs(file);
    }

    [Fact]
    public void Each_part_survives_a_round_trip_on_its_own()
    {
        foreach (var part in Enum.GetValues<SettingsPart>())
        {
            var file = SettingsFiles.Changed().Only([part]);

            SettingsFile.Read(file.ToJson()).File.ShouldHoldTheSameAs(file);
        }
    }

    [Fact]
    public void A_page_read_back_calculates_as_the_page_that_was_written()
    {
        // The pages leave out exactly what the shared settings give them, so given those again they're whole.
        var file = SettingsFiles.Changed();
        var general = SettingsFiles.ChangedGeneral();
        var read = SettingsFile.Read(file.ToJson()).File;

        SettingsFiles.AsCalculated(read.Mortgage, general).ShouldBe(SettingsFiles.AsCalculated(file.Mortgage, general));
        SettingsFiles.AsCalculated(read.Plan, general).ShouldBe(SettingsFiles.AsCalculated(file.Plan, general));
        read.Mortgage!.AdditionalParts.Single().InterestDeductionMonths.ShouldBe(120);
        read.Loan!.Payment.ShouldBe(250m);
    }

    [Fact]
    public void Writing_leaves_the_settings_as_they_are()
    {
        var file = SettingsFiles.Changed();
        var mortgage = SettingsFiles.Of(file.Mortgage!);
        var general = SettingsFiles.Of(file.General!);

        file.ToJson();
        file.ToLinkData();

        SettingsFiles.Of(file.Mortgage!).ShouldBe(mortgage);
        SettingsFiles.Of(file.General!).ShouldBe(general);
    }
}
