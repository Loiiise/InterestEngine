using System.Text;
using InterestEngine.Data;

namespace InterestEngine.ConsoleApp.Tests;

// --settings: a website settings file, a share link or standard input as the base, imported over the website's own
// settings the way the Export page imports it, with the values and flags over it. A file without an engine of the
// command's kind, or one that can't be read, is refused with exit code 3, and a settings issue in a file names its place
// in the file. A file of version 1 still runs.
public class SettingsFileTests : IDisposable
{
    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    /// <summary>
    /// A file with the shared settings and the compound interest engine with its inflation and tax setting, changed from the
    /// website's examples.
    /// </summary>
    private static SettingsFile SavingsFile()
    {
        var file = SettingsFiles.WithEngine(EngineKind.CompoundInterest);
        file.General!.StartYear = 2030;
        file.General.IncludeRandomRuns = true;
        file.General.Runs = 300;
        file.General.Seed = 7;
        file.InflationSettings[0].Inflation = Expected.Range(0.01m, 0.03m);
        var pot = file.Engine<CompoundInterestSettings>();
        pot.StartingAmount = 25_000m;
        pot.Contribution = 150m;
        pot.Years = 20;
        return file;
    }

    [Fact]
    public void A_settings_file_gives_its_engine_with_its_settings()
    {
        var file = SavingsFile();
        _console.Write("savings.json", file.ToJson());

        var settings = _console.SettingsOf<CompoundInterestSettings>("savings", "--settings", "savings.json");

        settings.ShouldBeSettings(SettingsFiles.Imported<CompoundInterestSettings>(file));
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

        settings.ShouldBeSettings(SettingsFiles.Imported<CompoundInterestSettings>(file));
    }

    [Fact]
    public void A_dash_reads_the_file_from_standard_input()
    {
        var file = SavingsFile();
        _console.Input = file.ToJson();

        var settings = _console.SettingsOf("savings", "--settings", "-");

        settings.ShouldBeSettings(SettingsFiles.Imported<CompoundInterestSettings>(file));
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
        file.Engine<CompoundInterestSettings>().StartingAmount = 12_345m;
        _console.Write("page.json", file.ToJson());

        var settings = _console.SettingsOf("savings", "--settings", "page.json");

        var expected = new CompoundInterestSettings { StartingAmount = 12_345m };
        settings.ShouldBeSettings(Expected.Example(expected));
    }

    [Fact]
    public void Every_engine_reads_its_own_engine_of_the_websites_examples()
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
        var file = SettingsFiles.WithEngine(EngineKind.Pension);
        file.PickFigures(file.TaxSettings[0].Name, TaxChoice.Of(Country.Netherlands, 2025));
        _console.Write("pension.json", file.ToJson());

        var expected = Expected.Example(new PensionSettings());
        expected.TaxSetting = "Netherlands 2025";
        expected.TaxRules = Expected.Rules(Country.Netherlands, 2025);
        _console.SettingsOf("pension", "--settings", "pension.json").ShouldBeSettings(expected);

        _console.SettingsOf<PensionSettings>("pension", "--settings", "pension.json", "--tax", "none").Taxed.ShouldBeFalse();
    }

    [Fact]
    public async Task A_file_without_an_engine_of_the_commands_kind_is_refused()
    {
        _console.Write("loan.json", SettingsFiles.WithEngine(EngineKind.Loan).ToJson());

        var result = await _console.RunAsync("savings", "--settings", "loan.json");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("'loan.json' has no compound interest engine");
        result.Error.ShouldContain("interestengine from-settings loan.json");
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
        var first = json.IndexOf("\"version\": 2", StringComparison.Ordinal);
        _console.Write("later.json", json[..first] + "\"version\": 99" + json[(first + "\"version\": 2".Length)..]);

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
    public async Task An_engine_that_cant_be_read_is_refused()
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
        file.Engine<CompoundInterestSettings>().Years = 0;
        _console.Write("savings.json", file.ToJson());

        var result = await _console.RunAsync("savings", "--settings", "savings.json");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("engines.compoundInterest[0].years");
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
        result.Error.ShouldNotContain("engines.compoundInterest[0].years");
    }

    [Fact]
    public async Task An_issue_in_an_inflation_setting_names_its_place_there()
    {
        var file = SavingsFile();
        file.InflationSettings[0].Inflation = Expected.Range(0.03m, 0.01m);
        _console.Write("savings.json", file.ToJson());

        var result = await _console.RunAsync("savings", "--settings", "savings.json");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("inflationSettings[0].inflation");
    }

    [Fact]
    public async Task An_issue_in_the_shared_settings_names_its_place_there()
    {
        var file = SavingsFile();
        file.General!.Runs = 50;
        _console.Write("savings.json", file.ToJson());

        var result = await _console.RunAsync("savings", "--settings", "savings.json");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("general.runs");
    }

    [Fact]
    public void A_file_of_version_1_still_runs()
    {
        _console.Write(
            "old.json",
            """{ "format": "interestengine.settings", "version": 1, "pages": { "loan": { "engine": "Loan", "version": 1, "amount": 12345 } } }""");

        var settings = _console.SettingsOf<LoanSettings>("loan", "-s", "old.json");

        settings.ShouldBeSettings(Expected.Example(new LoanSettings { Amount = 12_345m }));
    }

    [Fact]
    public void A_file_with_a_byte_order_mark_reads_the_same()
    {
        var file = SavingsFile();
        File.WriteAllText(Path.Combine(_console.Folder, "bom.json"), file.ToJson(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        _console.SettingsOf("savings", "--settings", "bom.json")
            .ShouldBeSettings(SettingsFiles.Imported<CompoundInterestSettings>(file));
    }
}
