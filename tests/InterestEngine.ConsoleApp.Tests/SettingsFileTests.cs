using System.Text;
using InterestEngine.Data;

namespace InterestEngine.ConsoleApp.Tests;

// --settings: a website settings file, a share link or standard input as the base, imported over the website's examples
// the way the Export page imports it, with the values and flags over it. A file without the command's page, or one that
// can't be read, is refused with exit code 3, and a settings issue in a file names its place in the file.
public class SettingsFileTests : IDisposable
{
    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    /// <summary>A file with the Settings page and the compound interest page, both changed from the website's examples.</summary>
    private static SettingsFile SavingsFile()
    {
        var file = SettingsFile.Examples().Only([SettingsPart.SettingsPage, SettingsPart.CompoundInterest]);
        file.General!.StartYear = 2030;
        file.General.Inflation = Expected.Range(0.01m, 0.03m);
        file.General.Scenarios = new ScenarioSettings { IncludeRandomRuns = true, Runs = 300, Seed = 7 };
        file.CompoundInterest!.StartingAmount = 25_000m;
        file.CompoundInterest.Contribution = 150m;
        file.CompoundInterest.Years = 20;
        return file;
    }

    /// <summary>What the website's page shows after importing a file: the page, with the shared settings it then has.</summary>
    private static TSettings Imported<TSettings>(SettingsFile file, SettingsPart part, Func<SettingsFile, TSettings> page)
        where TSettings : IEngineSettings
    {
        var here = file.ImportInto(SettingsFile.Examples(), [SettingsPart.SettingsPage, part]);
        var settings = page(here);
        here.General!.ApplyTo(settings);
        return settings;
    }

    [Fact]
    public void A_settings_file_gives_its_page_with_its_shared_settings()
    {
        var file = SavingsFile();
        _console.Write("savings.json", file.ToJson());

        var settings = _console.SettingsOf<CompoundInterestSettings>("savings", "--settings", "savings.json");

        settings.ShouldBeSettings(Imported(file, SettingsPart.CompoundInterest, here => here.CompoundInterest!));
        settings.StartingAmount.ShouldBe(25_000m);
        settings.StartYear.ShouldBe(2030);
        settings.Scenarios.Runs.ShouldBe(300);
    }

    [Fact]
    public void The_short_flag_reads_the_same_file()
    {
        _console.Write("savings.json", SavingsFile().ToJson());

        _console.SettingsOf("savings", "-s", "savings.json").ShouldBeSettings(_console.SettingsOf("savings", "--settings", "savings.json"));
    }

    [Fact]
    public void A_file_in_another_folder_is_read_from_where_the_command_runs()
    {
        _console.Write(Path.Combine("my settings", "savings.json"), SavingsFile().ToJson());

        _console.SettingsOf<CompoundInterestSettings>("savings", "--settings", Path.Combine("my settings", "savings.json"))
            .StartingAmount.ShouldBe(25_000m);
    }

    [Fact]
    public void A_share_link_is_read_as_the_file_it_carries()
    {
        var file = SavingsFile();

        var settings = _console.SettingsOf("savings", "--settings", "https://example.org/compound-interest#settings=" + file.ToLinkData());

        settings.ShouldBeSettings(Imported(file, SettingsPart.CompoundInterest, here => here.CompoundInterest!));
    }

    [Fact]
    public void A_dash_reads_the_file_from_standard_input()
    {
        var file = SavingsFile();
        _console.Input = file.ToJson();

        var settings = _console.SettingsOf("savings", "--settings", "-");

        settings.ShouldBeSettings(Imported(file, SettingsPart.CompoundInterest, here => here.CompoundInterest!));
    }

    [Fact]
    public void The_values_and_flags_change_the_files_settings()
    {
        _console.Write("savings.json", SavingsFile().ToJson());

        var settings = _console.SettingsOf<CompoundInterestSettings>("savings", "30000", "--settings", "savings.json", "--years", "25");

        settings.StartingAmount.ShouldBe(30_000m);
        settings.Years.ShouldBe(25);
        settings.Contribution.ShouldBe(150m);
        settings.StartYear.ShouldBe(2030);
    }

    [Fact]
    public void A_file_without_shared_settings_takes_the_websites()
    {
        var file = SettingsFile.Examples().Only([SettingsPart.CompoundInterest]);
        file.CompoundInterest!.StartingAmount = 12_345m;
        _console.Write("page.json", file.ToJson());

        var settings = _console.SettingsOf("savings", "--settings", "page.json");

        var expected = new CompoundInterestSettings { StartingAmount = 12_345m };
        settings.ShouldBeSettings(Expected.Example(expected));
    }

    [Fact]
    public void Every_engine_reads_its_own_page_of_the_websites_examples()
    {
        _console.Write("examples.json", SettingsFile.Examples().ToJson());

        _console.SettingsOf("savings", "--settings", "examples.json").ShouldBeSettings(Expected.Example(new CompoundInterestSettings()));
        _console.SettingsOf("loan", "--settings", "examples.json").ShouldBeSettings(Expected.Example(new LoanSettings()));
        _console.SettingsOf("mortgage", "--settings", "examples.json").ShouldBeSettings(Expected.Example(new MortgageSettings()));
        _console.SettingsOf("pension", "--settings", "examples.json").ShouldBeSettings(Expected.Example(new PensionSettings()));
        _console.SettingsOf("plan", "--settings", "examples.json").ShouldBeSettings(Expected.Example(PlanSettings.Example()));
    }

    [Fact]
    public void The_files_tax_rules_come_with_it_and_tax_none_takes_them_off()
    {
        var file = SettingsFile.Examples().Only([SettingsPart.SettingsPage, SettingsPart.Pension]);
        file.General!.TaxChoice = TaxChoice.Of(Country.Netherlands, 2025);
        file.General.TaxRules = Expected.Rules(Country.Netherlands, 2025);
        _console.Write("pension.json", file.ToJson());

        var expected = Expected.Example(new PensionSettings());
        expected.TaxRules = Expected.Rules(Country.Netherlands, 2025);
        _console.SettingsOf("pension", "--settings", "pension.json").ShouldBeSettings(expected);

        _console.SettingsOf<PensionSettings>("pension", "--settings", "pension.json", "--tax", "none").Taxed.ShouldBeFalse();
    }

    [Fact]
    public async Task A_file_without_the_commands_page_is_refused()
    {
        _console.Write("loan.json", SettingsFile.Examples().Only([SettingsPart.SettingsPage, SettingsPart.Loan]).ToJson());

        var result = await _console.RunAsync("savings", "--settings", "loan.json");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("loan.json");
        result.Error.ShouldContain("has no compound-interest page");
        result.Out.ShouldBeEmpty();
        _console.Files().ShouldBe(["loan.json"]);
    }

    [Fact]
    public async Task A_file_that_isnt_there_is_named()
    {
        var result = await _console.RunAsync("savings", "--settings", "missing.json");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("missing.json");
        result.Out.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("hello")]
    [InlineData("{}")]
    [InlineData("{ \"engine\": \"CompoundInterest\", \"version\": 1 }")]
    public async Task A_file_that_isnt_a_settings_file_is_refused(string text)
    {
        _console.Write("notes.json", text);

        var result = await _console.RunAsync("savings", "--settings", "notes.json");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("'notes.json' isn't a settings file");
    }

    [Fact]
    public async Task A_link_that_doesnt_unpack_is_refused()
    {
        var result = await _console.RunAsync("savings", "--settings", "https://example.org/#settings=not-a-settings-link");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("isn't a settings link");
    }

    [Fact]
    public async Task A_file_of_a_newer_version_is_refused()
    {
        var json = SavingsFile().ToJson();
        var first = json.IndexOf("\"version\": 1", StringComparison.Ordinal);
        _console.Write("later.json", json[..first] + "\"version\": 99" + json[(first + "\"version\": 1".Length)..]);

        var result = await _console.RunAsync("savings", "--settings", "later.json");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("newer version");
    }

    [Fact]
    public async Task A_file_larger_than_a_settings_file_can_be_is_refused()
    {
        _console.Write("large.json", "{" + new string(' ', SettingsFile.MaximumLength) + "}");

        var result = await _console.RunAsync("savings", "--settings", "large.json");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("too large");
    }

    [Fact]
    public async Task A_page_that_cant_be_read_is_refused()
    {
        var json = SavingsFile().ToJson().Replace("\"years\": 20", "\"years\": \"twenty\"", StringComparison.Ordinal);
        _console.Write("damaged.json", json);

        var result = await _console.RunAsync("savings", "--settings", "damaged.json");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("damaged.json");
        result.Error.ShouldContain("can't be read");
    }

    [Fact]
    public async Task A_settings_issue_in_the_file_names_its_place_in_the_file()
    {
        var file = SavingsFile();
        file.CompoundInterest!.Years = 0;
        _console.Write("savings.json", file.ToJson());

        var result = await _console.RunAsync("savings", "--settings", "savings.json");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("pages.compoundInterest.years");
        result.Error.ShouldContain("savings.json");
        _console.Files().ShouldBe(["savings.json"]);
    }

    [Fact]
    public async Task A_settings_issue_a_flag_caused_names_the_flag()
    {
        _console.Write("savings.json", SavingsFile().ToJson());

        var result = await _console.RunAsync("savings", "--settings", "savings.json", "--years", "0");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("--years");
        result.Error.ShouldNotContain("pages.compoundInterest.years");
    }

    [Fact]
    public async Task An_issue_in_the_shared_settings_names_its_place_there()
    {
        var file = SavingsFile();
        file.General!.Inflation = Expected.Range(0.03m, 0.01m);
        _console.Write("savings.json", file.ToJson());

        var result = await _console.RunAsync("savings", "--settings", "savings.json");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("general.inflation");
    }

    [Fact]
    public void A_file_with_a_byte_order_mark_reads_the_same()
    {
        var file = SavingsFile();
        File.WriteAllText(Path.Combine(_console.Folder, "bom.json"), file.ToJson(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        _console.SettingsOf("savings", "--settings", "bom.json")
            .ShouldBeSettings(Imported(file, SettingsPart.CompoundInterest, here => here.CompoundInterest!));
    }
}
