using System.Text.RegularExpressions;

namespace InterestEngine.Runner.Tests;

// The same file as a link: compact, compressed and in base64url, and read back the same way.
public class SettingsFileLinkTests
{
    [Fact]
    public void Reading_a_link_needs_its_data() => Should.Throw<ArgumentNullException>(() => SettingsFile.ReadLinkData(null!));

    [Fact]
    public void Every_part_survives_a_trip_through_a_link()
    {
        var file = SettingsFiles.Changed();

        var read = SettingsFile.ReadLinkData(file.ToLinkData());

        read.Problem.ShouldBeNull();
        read.Problems.ShouldBeEmpty();
        read.File.ShouldHoldTheSameAs(file);
        read.File.ExportedOn.ShouldBe(SettingsFiles.Today);
    }

    [Fact]
    public void Each_item_survives_a_link_on_its_own()
    {
        foreach (var item in SettingsFiles.Changed().Items)
        {
            var file = SettingsFiles.Changed().Only([item]);

            SettingsFile.ReadLinkData(file.ToLinkData()).File.ShouldHoldTheSameAs(file);
        }
    }

    [Fact]
    public void A_link_can_stand_in_an_address_as_it_is() =>
        Regex.IsMatch(SettingsFiles.Changed().ToLinkData(), "^[A-Za-z0-9_-]+$").ShouldBeTrue();

    [Fact]
    public void The_examples_make_a_link_far_shorter_than_an_address_bar_shows() =>
        // The examples carry a country's tax rules, about 1,000 characters; this keeps the link from quietly growing.
        SettingsFile.Examples().ToLinkData().Length.ShouldBeLessThan(4_000);

    [Fact]
    public void An_engine_without_taxes_alone_makes_a_short_link() =>
        SettingsFiles.Changed().Only([SettingsItem.Engine(EngineKind.Loan, "Loan")]).ToLinkData().Length.ShouldBeLessThan(600);

    [Fact]
    public void An_engine_with_its_tax_rules_makes_a_link_far_shorter_than_an_address_bar_shows() =>
        SettingsFiles.Changed().Only([SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2")]).ToLinkData().Length.ShouldBeLessThan(4_000);

    [Fact]
    public void A_link_holds_the_same_json_as_the_file() =>
        SettingsFile.ReadLinkData(SettingsFiles.LinkOf(SettingsFiles.Changed().ToJson())).File
            .ShouldHoldTheSameAs(SettingsFiles.Changed());

    [Theory]
    [InlineData("")]
    [InlineData("not base64 at all!")]
    [InlineData("AAAA=")]
    [InlineData("A")]
    public void Data_that_isnt_base64url_is_no_settings(string data) =>
        SettingsFile.ReadLinkData(data).Problem.ShouldBe(ImportProblem.NotSettings);

    [Fact]
    public void Data_that_doesnt_unpack_is_no_settings() =>
        SettingsFile.ReadLinkData(SettingsFiles.Base64Url([0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF])).Problem
            .ShouldBe(ImportProblem.NotSettings);

    [Fact]
    public void A_link_that_unpacks_to_other_json_is_no_settings() =>
        SettingsFile.ReadLinkData(SettingsFiles.LinkOf(RunnerJson.Serialize(new LoanSettings()))).Problem
            .ShouldBe(ImportProblem.NotSettings);

    [Fact]
    public void A_link_that_unpacks_past_the_limit_is_too_large()
    {
        // A few kilobytes that would unpack to more than a file may hold: made to blow up, and stopped at the limit.
        var data = SettingsFiles.LinkOf(new string(' ', SettingsFile.MaximumLength + 1));

        data.Length.ShouldBeLessThan(100_000);
        SettingsFile.ReadLinkData(data).Problem.ShouldBe(ImportProblem.TooLarge);
    }

    [Fact]
    public void Data_longer_than_the_limit_is_too_large() =>
        SettingsFile.ReadLinkData(new string('A', SettingsFile.MaximumLength + 1)).Problem.ShouldBe(ImportProblem.TooLarge);

    [Fact]
    public void A_damaged_item_in_a_link_leaves_the_others()
    {
        var json = SettingsFiles.Changed().Json();
        json.Engine("loan")["amount"] = "lots";

        var read = SettingsFile.ReadLinkData(SettingsFiles.LinkOf(json.ToJsonString()));

        read.Problems.ShouldBe([new ItemProblem(SettingsPart.Loan, "Loan", 0, ImportProblem.Damaged)]);
        read.File.Engines.Plan.ShouldNotBeEmpty();
    }
}
