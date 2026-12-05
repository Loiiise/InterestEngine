using System.Text.Json.Nodes;

namespace InterestEngine.Runner.Tests;

// Reading a file back: what makes the whole file unusable, what only one part, and what is fine.
public class SettingsFileReadingTests
{
    [Fact]
    public void Reading_needs_the_json() => Should.Throw<ArgumentNullException>(() => SettingsFile.Read(null!));

    [Fact]
    public void A_file_longer_than_the_limit_is_too_large()
    {
        var read = SettingsFile.Read(new string(' ', SettingsFile.MaximumLength + 1));

        read.Problem.ShouldBe(ImportProblem.TooLarge);
        read.Parts.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"format\": \"interestengine.settings\", ")]
    [InlineData("[]")]
    [InlineData("42")]
    [InlineData("{}")]
    [InlineData("{\"format\": \"something.else\", \"version\": 1}")]
    [InlineData("{\"format\": 7, \"version\": 1}")]
    public void What_isnt_a_settings_file_of_this_site_is_no_settings(string json)
    {
        var read = SettingsFile.Read(json);

        read.Problem.ShouldBe(ImportProblem.NotSettings);
        read.File.Parts.ShouldBeEmpty();
        read.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void One_pages_remembered_settings_are_no_settings_file() =>
        SettingsFile.Read(RunnerJson.Serialize(new LoanSettings())).Problem.ShouldBe(ImportProblem.NotSettings);

    [Fact]
    public void A_file_of_a_later_version_is_refused_whole()
    {
        var json = SettingsFiles.Changed().Json();
        json["version"] = RunnerJson.CurrentVersion + 1;

        var read = SettingsFiles.Read(json);

        read.Problem.ShouldBe(ImportProblem.LaterVersion);
        read.Parts.ShouldBeEmpty();
    }

    [Fact]
    public void A_file_with_nothing_in_it_has_nothing_to_import()
    {
        var read = SettingsFile.Read($"{{\"format\": \"{SettingsFile.Format}\", \"version\": 1}}");

        read.Problem.ShouldBeNull();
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
    public void A_part_of_a_later_version_is_reported_and_the_others_can_be_imported()
    {
        var json = SettingsFiles.Changed().Json();
        json.Page("mortgage")["version"] = RunnerJson.CurrentVersion + 1;

        var read = SettingsFiles.Read(json);

        read.Problem.ShouldBeNull();
        read.Problems.Keys.ShouldBe([SettingsPart.Mortgage]);
        read.Problems[SettingsPart.Mortgage].ShouldBe(ImportProblem.LaterVersion);
        read.File.Mortgage.ShouldBeNull();
        read.File.Parts.ShouldNotContain(SettingsPart.Mortgage);
        read.File.Loan.ShouldNotBeNull();
        read.Parts.ShouldBe(Enum.GetValues<SettingsPart>());
    }

    [Fact]
    public void Shared_settings_of_a_later_version_are_reported()
    {
        var json = SettingsFiles.Changed().Json();
        json.General()["version"] = RunnerJson.CurrentVersion + 1;

        var read = SettingsFiles.Read(json);

        read.Problems[SettingsPart.SettingsPage].ShouldBe(ImportProblem.LaterVersion);
        read.File.General.ShouldBeNull();
        read.File.TaxPresets.ShouldBeNull();
        read.File.Plan.ShouldNotBeNull();
    }

    [Fact]
    public void Presets_of_a_later_version_are_reported_for_the_settings_page()
    {
        var json = SettingsFiles.Changed().Json();
        json["taxPresets"]!["version"] = RunnerJson.CurrentVersion + 1;

        SettingsFiles.Read(json).Problems[SettingsPart.SettingsPage].ShouldBe(ImportProblem.LaterVersion);
    }

    [Fact]
    public void A_part_that_holds_another_pages_settings_is_damaged()
    {
        var json = SettingsFiles.Changed().Json();
        json["pages"]!["mortgage"] = json.Page("loan").DeepClone();

        var read = SettingsFiles.Read(json);

        read.Problems[SettingsPart.Mortgage].ShouldBe(ImportProblem.Damaged);
        read.File.Loan.ShouldNotBeNull();
    }

    [Fact]
    public void A_value_of_the_wrong_kind_damages_its_part_only()
    {
        var json = SettingsFiles.Changed().Json();
        json.Page("loan")["amount"] = "lots";

        var read = SettingsFiles.Read(json);

        read.Problems.Keys.ShouldBe([SettingsPart.Loan]);
        read.Problems[SettingsPart.Loan].ShouldBe(ImportProblem.Damaged);
        read.File.Parts.Count.ShouldBe(5);
    }

    [Fact]
    public void A_choice_the_site_doesnt_know_damages_its_part()
    {
        var json = SettingsFiles.Changed().Json();
        json.Page("loan")["repaymentType"] = "Whenever";

        SettingsFiles.Read(json).Problems[SettingsPart.Loan].ShouldBe(ImportProblem.Damaged);
    }

    [Fact]
    public void A_part_that_isnt_an_object_is_damaged()
    {
        var json = SettingsFiles.Changed().Json();
        json["pages"]!["pension"] = "my pension";

        SettingsFiles.Read(json).Problems[SettingsPart.Pension].ShouldBe(ImportProblem.Damaged);
    }

    [Fact]
    public void Nothing_where_a_value_is_needed_damages_its_part()
    {
        var json = SettingsFiles.Changed().Json();
        json.Page("plan")["accounts"] = null;
        json.Page("mortgage")["income"] = null;
        json.General()["history"] = null;

        var read = SettingsFiles.Read(json);

        read.Problems[SettingsPart.Plan].ShouldBe(ImportProblem.Damaged);
        read.Problems[SettingsPart.Mortgage].ShouldBe(ImportProblem.Damaged);
        read.Problems[SettingsPart.SettingsPage].ShouldBe(ImportProblem.Damaged);
    }

    [Fact]
    public void Nothing_in_a_list_damages_its_part()
    {
        var json = SettingsFiles.Changed().Json();
        json.Page("plan")["accounts"]!.AsArray().Add(null);

        SettingsFiles.Read(json).Problems[SettingsPart.Plan].ShouldBe(ImportProblem.Damaged);
    }

    [Fact]
    public void Nothing_where_nothing_is_allowed_is_fine()
    {
        var json = SettingsFiles.Changed().Json();
        json.Page("mortgage")["followUpRate"] = null;

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        read.File.Mortgage!.FollowUpRate.ShouldBeNull();
    }

    [Fact]
    public void Values_that_break_a_rule_are_read_as_they_are()
    {
        // A page shows these problems as it does for anything typed in.
        var json = SettingsFiles.Changed().Json();
        json.Page("loan")["termInMonths"] = -5;

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        read.File.Loan!.TermInMonths.ShouldBe(-5);
    }

    [Theory]
    [InlineData("My rules", "my rules ")]
    [InlineData("My rules", "")]
    [InlineData("My rules", "   ")]
    [InlineData("My rules", "This name is far too long to be used for a preset of one's own")]
    public void Presets_with_names_that_cant_be_used_damage_the_settings_page(string first, string second)
    {
        var file = SettingsFiles.Changed();
        file.TaxPresets = SettingsFiles.Presets(SettingsFiles.Preset(first), SettingsFiles.Preset("Other"));
        var json = file.Json();
        json["taxPresets"]!["presets"]![1]!["name"] = second;

        var read = SettingsFiles.Read(json);

        read.Problems[SettingsPart.SettingsPage].ShouldBe(ImportProblem.Damaged);
        read.File.General.ShouldBeNull();
        read.File.Plan.ShouldNotBeNull();
    }

    [Fact]
    public void Shared_settings_without_presets_have_none()
    {
        var json = SettingsFiles.Changed().Json();
        json.Remove("taxPresets");
        json.General()["taxChoice"] = JsonNode.Parse("{\"kind\": \"Country\", \"country\": \"Netherlands\"}");

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        read.File.TaxPresets!.Presets.ShouldBeEmpty();
    }

    [Fact]
    public void Presets_without_shared_settings_damage_the_settings_page()
    {
        var json = SettingsFiles.Changed().Json();
        json.Remove("general");

        var read = SettingsFiles.Read(json);

        read.Problems[SettingsPart.SettingsPage].ShouldBe(ImportProblem.Damaged);
        read.Parts.ShouldContain(SettingsPart.SettingsPage);
    }

    [Fact]
    public void Rules_named_by_a_country_are_the_sites_figures()
    {
        var file = new SettingsFile { General = new() { TaxChoice = TaxChoice.Of(Country.Germany, 2025), TaxRules = new() } };

        var read = SettingsFile.Read(file.ToJson());

        SettingsFiles.Of(read.File.General!.TaxRules).ShouldBe(SettingsFiles.Of(TaxSystemPresets.Version(Country.Germany, 2025).Rules));
        read.File.General.TaxRulesChanged.ShouldBeFalse();
    }

    [Fact]
    public void Rules_named_by_a_preset_in_the_file_are_that_presets()
    {
        var read = SettingsFile.Read(SettingsFiles.Changed().ToJson());

        SettingsFiles.Of(read.File.General!.TaxRules).ShouldBe(SettingsFiles.Of(SettingsFiles.Preset("My rules").Rules));
    }

    [Fact]
    public void Blank_rules_named_as_such_are_blank()
    {
        var file = new SettingsFile { General = new() { TaxChoice = TaxChoice.Blank(), TaxRules = new() } };

        SettingsFiles.Of(SettingsFile.Read(file.ToJson()).File.General!.TaxRules).ShouldBe(SettingsFiles.Of(new TaxSystemData()));
    }

    [Theory]
    [InlineData("{\"kind\": \"Country\", \"country\": \"Croatia\", \"year\": 2010}", false)]
    [InlineData("{\"kind\": \"Own\", \"name\": \"Not in the file\"}", false)]
    [InlineData("{\"kind\": \"Country\", \"country\": \"Netherlands\"}", true)]
    public void Rules_that_arent_written_out_and_cant_be_rebuilt_damage_the_settings_page(string choice, bool changed)
    {
        var json = SettingsFiles.Changed().Json();
        json.General()["taxChoice"] = JsonNode.Parse(choice);
        json.General()["taxRulesChanged"] = changed;
        json.General().Remove("taxRules");

        SettingsFiles.Read(json).Problems[SettingsPart.SettingsPage].ShouldBe(ImportProblem.Damaged);
    }

    [Fact]
    public void Rules_written_out_are_read_as_they_are_even_when_the_site_cant_rebuild_them()
    {
        var file = new SettingsFile { General = new() { TaxChoice = TaxChoice.Of(Country.Croatia, 2010), TaxRules = SettingsFiles.Preset("x").Rules } };

        var read = SettingsFile.Read(file.ToJson());

        read.Problems.ShouldBeEmpty();
        SettingsFiles.Of(read.File.General!.TaxRules).ShouldBe(SettingsFiles.Of(SettingsFiles.Preset("x").Rules));
    }

    [Fact]
    public void Parts_this_site_doesnt_know_are_passed_over()
    {
        var json = SettingsFiles.Changed().Json();
        json["pages"]!["savingsGoal"] = new JsonObject { ["version"] = 1, ["amount"] = 5 };
        json["somethingNew"] = 1;

        var read = SettingsFiles.Read(json);

        read.Problem.ShouldBeNull();
        read.Problems.ShouldBeEmpty();
        read.Parts.ShouldBe(Enum.GetValues<SettingsPart>());
    }

    [Fact]
    public void A_setting_the_file_doesnt_hold_keeps_its_default()
    {
        var json = SettingsFiles.Changed().Json();
        json.Page("compoundInterest").Remove("years");
        json.Page("compoundInterest").Remove("version");

        var read = SettingsFiles.Read(json);

        read.Problems.ShouldBeEmpty();
        read.File.CompoundInterest!.Years.ShouldBe(new CompoundInterestSettings().Years);
        read.File.CompoundInterest.StartingAmount.ShouldBe(2_500m);
    }

    [Fact]
    public void A_file_edited_by_hand_may_hold_comments_and_trailing_commas()
    {
        var json = $$"""
            {
              // Written by hand.
              "format": "{{SettingsFile.Format}}",
              "version": 1,
              "pages": { "loan": { "amount": 1234, }, },
            }
            """;

        var read = SettingsFile.Read(json);

        read.Problem.ShouldBeNull();
        read.File.Loan!.Amount.ShouldBe(1_234m);
    }

    [Fact]
    public void The_parts_list_everything_the_file_holds_in_order()
    {
        var json = SettingsFiles.Changed().Only([SettingsPart.Plan, SettingsPart.Loan, SettingsPart.SettingsPage]).Json();
        json.Page("loan")["amount"] = "lots";

        var read = SettingsFiles.Read(json);

        read.Parts.ShouldBe([SettingsPart.SettingsPage, SettingsPart.Loan, SettingsPart.Plan]);
        read.File.Parts.ShouldBe([SettingsPart.SettingsPage, SettingsPart.Plan]);
    }
}
