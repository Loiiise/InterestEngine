using System.Text.Json.Nodes;

namespace InterestEngine.Runner.Tests;

// Reading a file back: what makes the whole file unusable, what only one item or list, and what is fine.
public class SettingsFileReadingTests
{
    [Fact]
    public void Reading_needs_the_json() => Should.Throw<ArgumentNullException>(() => SettingsFile.Read(null!));

    [Fact]
    public void A_file_longer_than_the_limit_is_too_large()
    {
        var read = SettingsFile.Read(new string(' ', SettingsFile.MaximumLength + 1));

        read.Problem.ShouldBe(ImportProblem.TooLarge);
        read.Items.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"format\": \"interestengine.settings\", ")]
    [InlineData("[]")]
    [InlineData("42")]
    [InlineData("{}")]
    [InlineData("{\"format\": \"something.else\", \"version\": 2}")]
    [InlineData("{\"format\": 7, \"version\": 2}")]
    [InlineData("{\"format\": \"interestengine.settings\", \"version\": \"two\"}")]
    public void What_isnt_a_settings_file_of_this_site_is_no_settings(string json)
    {
        var read = SettingsFile.Read(json);

        read.Problem.ShouldBe(ImportProblem.NotSettings);
        read.File.Items.ShouldBeEmpty();
        read.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void One_engines_remembered_settings_are_no_settings_file() =>
        SettingsFile.Read(RunnerJson.Serialize(new LoanSettings())).Problem.ShouldBe(ImportProblem.NotSettings);

    [Fact]
    public void A_file_of_a_later_version_is_refused_whole()
    {
        var json = SettingsFiles.Changed().Json();
        json["version"] = 3;

        var read = SettingsFiles.Read(json);

        read.Problem.ShouldBe(ImportProblem.LaterVersion);
        read.Items.ShouldBeEmpty();
    }

    [Fact]
    public void A_file_with_nothing_in_it_has_nothing_to_import()
    {
        var read = SettingsFile.Read($"{{\"format\": \"{SettingsFile.Format}\", \"version\": 2}}");

        read.Problem.ShouldBeNull();
        read.Items.ShouldBeEmpty();
        read.Parts.ShouldBeEmpty();
    }

    [Fact]
    public void A_file_says_the_day_it_was_exported_when_it_can()
    {
        SettingsFile.Read(SettingsFiles.Changed().ToJson()).File.ExportedOn.ShouldBe(SettingsFiles.Today);

        var json = SettingsFiles.Changed().Json();
        json["exportedOn"] = "the fourth";
        SettingsFiles.Read(json).File.ExportedOn.ShouldBeNull();
        json.Remove("exportedOn");
        SettingsFiles.Read(json).File.ExportedOn.ShouldBeNull();
    }

    [Fact]
    public void An_item_of_a_later_version_is_reported_and_the_others_can_be_imported()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("mortgage", 1)["version"] = 3;

        var read = SettingsFiles.Read(json);

        read.Problem.ShouldBeNull();
        read.Problems.ShouldBe([new ItemProblem(SettingsPart.Mortgage, "Mortgage 2", 1, ImportProblem.LaterVersion)]);
        read.File.Engines.Mortgage.Select(engine => engine.Name).ShouldBe(["Mortgage"]);
        read.File.Engines.Loan.ShouldNotBeEmpty();
        read.Parts.ShouldContain(SettingsPart.Mortgage);
    }

    [Fact]
    public void Shared_settings_of_a_later_version_are_reported()
    {
        var json = SettingsFiles.Changed().Json();
        json.General()["version"] = 3;

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBe([new ItemProblem(SettingsPart.General, null, null, ImportProblem.LaterVersion)]);
        read.File.General.ShouldBeNull();
        read.File.Engines.Plan.ShouldNotBeEmpty();
        read.Parts.ShouldContain(SettingsPart.General);
    }

    [Fact]
    public void Settings_of_a_later_version_are_reported_one_by_one()
    {
        var json = SettingsFiles.Changed().Json();
        json.Inflation(1)["version"] = 3;
        json.Tax()["version"] = 3;

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBe([
            new ItemProblem(SettingsPart.InflationSettings, "Sticky high prices", 1, ImportProblem.LaterVersion),
            new ItemProblem(SettingsPart.TaxSettings, "My rules", 0, ImportProblem.LaterVersion),
        ]);
        read.File.InflationSettings.Select(setting => setting.Name).ShouldBe(["Dutch history"]);
        read.File.TaxSettings.Select(setting => setting.Name).ShouldBe(["Germany 2025"]);
    }

    [Fact]
    public void An_engine_under_another_kind_is_damaged()
    {
        var json = SettingsFiles.Changed().Json();
        json["engines"]!["mortgage"]!.AsArray().Add(json.Engine("loan").DeepClone());

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBe([new ItemProblem(SettingsPart.Mortgage, "Loan", 2, ImportProblem.Damaged)]);
        read.File.Engines.Loan.ShouldNotBeEmpty();
    }

    [Fact]
    public void A_value_of_the_wrong_kind_damages_its_item_only()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("loan")["amount"] = "lots";
        json.Inflation()["movement"] = "Sometimes";

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBe([
            new ItemProblem(SettingsPart.InflationSettings, "Dutch history", 0, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.Loan, "Loan", 0, ImportProblem.Damaged),
        ]);
        read.File.Items.Count.ShouldBe(SettingsFiles.Changed().Items.Count - 2);
    }

    [Fact]
    public void A_choice_the_program_doesnt_know_damages_its_item()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("loan")["repaymentType"] = "Whenever";
        json.Tax(1)["basedOn"]!["country"] = "Atlantis";

        SettingsFiles.Read(json).Problems.Select(problem => (problem.Part, problem.Problem)).ShouldBe([
            (SettingsPart.TaxSettings, ImportProblem.Damaged), (SettingsPart.Loan, ImportProblem.Damaged),
        ]);
    }

    [Fact]
    public void An_item_that_isnt_an_object_is_damaged_without_a_name()
    {
        var json = SettingsFiles.Changed().Json();
        json["engines"]!["pension"]![0] = "my pension";

        SettingsFiles.Read(json).Problems.ShouldBe([new ItemProblem(SettingsPart.Pension, null, 0, ImportProblem.Damaged)]);
    }

    [Fact]
    public void An_item_without_a_name_is_damaged()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("pension").Remove("name");
        json.Inflation()["name"] = 5;
        json.Tax()["name"] = null;

        SettingsFiles.Read(json).Problems.ShouldBe([
            new ItemProblem(SettingsPart.InflationSettings, null, 0, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.TaxSettings, null, 0, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.Pension, null, 0, ImportProblem.Damaged),
        ]);
    }

    [Fact]
    public void A_list_that_isnt_a_list_is_damaged_whole()
    {
        var json = SettingsFiles.Changed().Json();
        json["taxSettings"] = "Dutch";
        json["engines"]!["loan"] = new JsonObject();

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBe([
            new ItemProblem(SettingsPart.TaxSettings, null, null, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.Loan, null, null, ImportProblem.Damaged),
        ]);
        read.File.TaxSettings.ShouldBeEmpty();
        read.File.Engines.Plan.ShouldNotBeEmpty();
        read.Parts.ShouldContain(SettingsPart.TaxSettings);
    }

    [Fact]
    public void Engines_that_arent_listed_by_kind_damage_every_kind()
    {
        var json = SettingsFiles.Changed().Json();
        json["engines"] = new JsonArray();

        var read = SettingsFiles.Read(json);

        read.Problems.Select(problem => problem.Part).ShouldBe([
            SettingsPart.CompoundInterest, SettingsPart.Mortgage, SettingsPart.Pension, SettingsPart.Loan, SettingsPart.Plan,
        ]);
        read.File.General.ShouldNotBeNull();
    }

    [Fact]
    public void Shared_settings_that_arent_an_object_are_damaged()
    {
        var json = SettingsFiles.Changed().Json();
        json["general"] = 2026;

        SettingsFiles.Read(json).Problems.ShouldBe([new ItemProblem(SettingsPart.General, null, null, ImportProblem.Damaged)]);
    }

    [Fact]
    public void Nothing_where_a_value_is_needed_damages_its_item()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("plan")["accounts"] = null;
        json.Engine("mortgage")["income"] = null;
        json.General()["history"] = null;
        json.Inflation(1)["inflation"] = null;

        SettingsFiles.Read(json).Problems.ShouldBe([
            new ItemProblem(SettingsPart.General, null, null, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.InflationSettings, "Sticky high prices", 1, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.Mortgage, "Mortgage", 0, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.Plan, "Plan", 0, ImportProblem.Damaged),
        ]);
    }

    [Fact]
    public void Nothing_in_a_list_damages_its_item_or_its_place()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("plan")["accounts"]!.AsArray().Add(null);
        json["inflationSettings"]!.AsArray().Add(null);

        SettingsFiles.Read(json).Problems.ShouldBe([
            new ItemProblem(SettingsPart.InflationSettings, null, 2, ImportProblem.Damaged),
            new ItemProblem(SettingsPart.Plan, "Plan", 0, ImportProblem.Damaged),
        ]);
    }

    [Fact]
    public void Nothing_where_nothing_is_allowed_is_fine()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("mortgage")["followUpRate"] = null;
        json.Engine("mortgage")["taxSetting"] = null;
        json.Engine("mortgage")["inflationSetting"] = null;

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        var mortgage = read.File.Engines.Mortgage[0];
        mortgage.FollowUpRate.ShouldBeNull();
        (mortgage.TaxSetting, mortgage.InflationSetting).ShouldBe((null, null));
    }

    [Fact]
    public void Settings_an_engine_doesnt_name_are_none_not_a_standard_name()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("pension").Remove("taxSetting");
        json.Engine("pension").Remove("inflationSetting");

        var pension = SettingsFiles.Read(json).File.Engines.Pension[0];

        (pension.TaxSetting, pension.InflationSetting).ShouldBe((null, null));
    }

    [Fact]
    public void Values_that_break_a_rule_are_read_as_they_are()
    {
        // A page shows these problems as it does for anything typed in.
        var json = SettingsFiles.Changed().Json();
        json.Engine("loan")["termInMonths"] = -5;
        json.Engine("loan")["name"] = "";
        json.Engine("loan")["inflationSetting"] = "Nobody's";
        json.Tax()["name"] = "all";

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        (read.File.Engines.Loan[0].TermInMonths, read.File.Engines.Loan[0].Name).ShouldBe((-5, ""));
        read.File.Engines.Loan[0].InflationSetting.ShouldBe("Nobody's");
        read.File.TaxSettings[0].Name.ShouldBe("all");
    }

    [Fact]
    public void Names_given_twice_are_read_as_they_are()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("mortgage", 1)["name"] = "mortgage";

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        read.File.Engines.Mortgage.Select(engine => engine.Name).ShouldBe(["Mortgage", "mortgage"]);
    }

    [Fact]
    public void Rules_left_out_of_a_tax_setting_that_follows_its_figures_are_the_programs_figures()
    {
        var json = SettingsFiles.Changed().Json();
        json.Tax(1).Remove("rules");

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        SettingsFiles.Of(read.File.TaxSettings[1].Rules).ShouldBe(SettingsFiles.Of(TaxSystemPresets.Version(Country.Germany, 2025).Rules));
        read.File.TaxSettings[1].Changed.ShouldBeFalse();
    }

    [Theory]
    [InlineData("{\"kind\": \"Country\", \"country\": \"Croatia\", \"year\": 2010}", false)]
    [InlineData("{\"kind\": \"Country\", \"country\": \"Netherlands\"}", true)]
    public void Rules_left_out_that_cant_be_rebuilt_damage_their_tax_setting(string choice, bool changed)
    {
        var json = SettingsFiles.Changed().Json();
        json.Tax(1)["basedOn"] = JsonNode.Parse(choice);
        json.Tax(1)["changed"] = changed;
        json.Tax(1).Remove("rules");

        SettingsFiles.Read(json).Problems.ShouldBe([new ItemProblem(SettingsPart.TaxSettings, "Germany 2025", 1, ImportProblem.Damaged)]);
    }

    [Fact]
    public void Rules_written_out_are_read_as_they_are_even_when_the_program_has_other_figures()
    {
        var json = SettingsFiles.Changed().Json();
        json.Tax(1)["basedOn"] = JsonNode.Parse("{\"kind\": \"Country\", \"country\": \"Croatia\", \"year\": 2010}");
        json.Tax(1)["rules"] = JsonNode.Parse(SettingsFiles.Of(SettingsFiles.MyRules().Rules))!["rules"]!.DeepClone();

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        SettingsFiles.Of(read.File.TaxSettings[1].Rules).ShouldBe(SettingsFiles.Of(SettingsFiles.MyRules().Rules));
        read.File.TaxSettings[1].Changed.ShouldBeFalse();
    }

    [Fact]
    public void Parts_and_kinds_this_program_doesnt_know_are_passed_over()
    {
        var json = SettingsFiles.Changed().Json();
        json["engines"]!["savingsGoal"] = new JsonArray(new JsonObject { ["version"] = 2, ["name"] = "Goal" });
        json["somethingNew"] = 1;

        var read = SettingsFiles.Read(json);

        read.Problem.ShouldBeNull();
        read.Problems.ShouldBeEmpty();
        read.Items.ShouldBe(SettingsFiles.Changed().Items);
    }

    [Fact]
    public void A_setting_the_file_doesnt_hold_keeps_its_default()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("compoundInterest").Remove("years");
        json.Engine("compoundInterest").Remove("version");
        json.Engine("compoundInterest").Remove("currency");
        json.Inflation(1).Remove("persistence");

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        var pot = read.File.Engines.CompoundInterest[0];
        (pot.Years, pot.StartingAmount, pot.Currency).ShouldBe((new CompoundInterestSettings().Years, 2_500m, Currency.EUR));
        read.File.InflationSettings[1].Persistence.ShouldBe(RateMovement.Default.Persistence);
    }

    [Fact]
    public void A_file_edited_by_hand_may_hold_comments_and_trailing_commas()
    {
        var json = $$"""
            {
              // Written by hand.
              "format": "{{SettingsFile.Format}}",
              "version": 2,
              "engines": { "loan": [ { "name": "Car", "amount": 1234, }, ], },
            }
            """;

        var read = SettingsFile.Read(json);

        read.Problem.ShouldBeNull();
        read.File.Engines.Loan.Single().Amount.ShouldBe(1_234m);
    }

    [Fact]
    public void The_parts_list_everything_the_file_holds_in_order()
    {
        var json = SettingsFiles.Changed().Only([SettingsPart.Plan, SettingsPart.Loan, SettingsPart.General]).Json();
        json.Engine("loan")["amount"] = "lots";

        var read = SettingsFiles.Read(json);

        read.Parts.ShouldBe([SettingsPart.General, SettingsPart.InflationSettings, SettingsPart.TaxSettings, SettingsPart.Loan, SettingsPart.Plan]);
        read.File.Parts.ShouldBe([SettingsPart.General, SettingsPart.InflationSettings, SettingsPart.TaxSettings, SettingsPart.Plan]);
        read.Items.ShouldBe(read.File.Items);
    }
}
