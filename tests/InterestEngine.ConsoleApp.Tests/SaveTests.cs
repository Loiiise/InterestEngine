using InterestEngine.Data;

namespace InterestEngine.ConsoleApp.Tests;

// --save-settings writes what a command ran as a website settings file of version 2: the shared settings, the engine and
// the inflation and tax setting it ran with. It reads without a problem and runs to the same result, the plan's too.
// --save-summary writes the summary with the command and the time it started.
public class SaveTests : IDisposable
{
    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    public static TheoryData<string[]> Commands => new()
    {
        new[] { "savings", "10000", "2%..8%", "30", "--contribution", "200", "--inflation", "1%..3%", "--runs", "100", "--seed", "7", "--start-year", "2030" },
        new[] { "loan", "15000", "7.9%", "5", "--inflation", "2%", "--repayment", "linear" },
        new[] { "mortgage", "--example", "--income", "70000", "--part", "principal=50000,rate=3%,repayment=interest-only" },
        new[] { "pension", "5000", "2%..8%", "25", "20", "--tax", "nl:2025", "--salary", "60000", "--state-pension", "19500" },
        new[] { "plan", "--example", "--years", "30", "--starting-cash", "2000", "--tax", "nl:2025" },
    };

    private static string NameOf(string engine) => engine == "savings" ? "compound-interest" : engine;

    [Fact]
    public async Task The_settings_file_is_written_with_the_tables()
    {
        var result = await _console.RunAsync("loan", "15000", "7.9%", "5", "--save-settings");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        _console.Files().ShouldBe([$"{TestConsole.Prefix}loan-settings.json", $"{TestConsole.Prefix}loan.csv"]);
        result.Out.ShouldContain($"{TestConsole.Prefix}loan-settings.json");
    }

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task The_settings_file_holds_the_shared_settings_the_engine_and_its_settings_and_reads_without_a_problem(string[] command)
    {
        await _console.RunAsync([.. command, "--no-tables", "--save-settings"]);

        var json = _console.Read($"{TestConsole.Prefix}{NameOf(command[0])}-settings.json");
        var read = SettingsFile.Read(json);

        json.ShouldContain("\"version\": 2");
        read.Problem.ShouldBeNull();
        read.Problems.ShouldBeEmpty();
        read.File.General.ShouldNotBeNull();
        read.File.InflationSettings.Count.ShouldBe(1);
        read.File.TaxSettings.Count.ShouldBe(command[0] == "loan" ? 0 : 1);
        read.File.Engines.All.Count.ShouldBe(1);
        read.File.Check().ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task The_settings_file_gives_the_settings_that_ran(string[] command)
    {
        await _console.RunAsync([.. command, "--no-tables", "--save-settings"]);
        var file = $"{TestConsole.Prefix}{NameOf(command[0])}-settings.json";

        _console.SettingsOf(command[0], "--settings", file).ShouldRunTheSameAs(_console.SettingsOf(command));
    }

    [Fact]
    public async Task The_settings_file_runs_to_the_same_result()
    {
        string[] command = ["savings", "10000", "2%..8%", "30", "--contribution", "200", "--runs", "100", "--no-tables"];
        var first = await _console.RunAsync([.. command, "--save-settings"]);

        var again = await _console.RunAsync("savings", "--settings", $"{TestConsole.Prefix}compound-interest-settings.json", "--no-tables");

        Before(again.OutLines, "No files written").ShouldBe(Before(first.OutLines, "Wrote"));
    }

    [Fact]
    public async Task Tax_rules_without_a_year_keep_following_the_newest()
    {
        await _console.RunAsync("savings", "10000", "5%", "30", "--tax", "nl", "--no-tables", "--save-settings");
        await _console.RunAsync("pension", "5000", "5%", "25", "20", "--tax", "nl:2025", "--salary", "60000", "--no-tables", "--save-settings");

        SettingsFile.Read(_console.Read($"{TestConsole.Prefix}compound-interest-settings.json")).File.TaxSettings.Single().BasedOn
            .ShouldBe(TaxChoice.Newest(Country.Netherlands));
        SettingsFile.Read(_console.Read($"{TestConsole.Prefix}pension-settings.json")).File.TaxSettings.Single().BasedOn
            .ShouldBe(TaxChoice.Of(Country.Netherlands, 2025));
    }

    [Fact]
    public async Task The_settings_file_keeps_the_names_of_the_file_that_ran()
    {
        _console.Write(SettingsFiles.Name, SettingsFiles.Six().ToJson());

        await _console.RunAsync("mortgage", "-s", SettingsFiles.Name, "--engine-settings", "Mortgage 2", "--no-tables", "--save-settings");

        var read = SettingsFile.Read(_console.Read($"{TestConsole.Prefix}mortgage-settings.json")).File;
        read.Engines.All.Select(engine => engine.Name).ShouldBe(["Mortgage 2"]);
        read.TaxSettings.Select(setting => setting.Name).ShouldBe(["Germany 2025"]);
        read.InflationSettings.Select(setting => setting.Name).ShouldBe(["Sticky high prices"]);
    }

    [Fact]
    public async Task The_settings_file_goes_with_the_runs_other_files()
    {
        await _console.RunAsync("loan", "15000", "7.9%", "5", "--save-settings", "--run-folder", "--name", "car");

        _console.Files().ShouldBe([$"{TestConsole.Prefix}car/car-settings.json", $"{TestConsole.Prefix}car/car.csv"]);
    }

    [Fact]
    public async Task The_summary_file_holds_the_command_the_time_and_the_summary()
    {
        var result = await _console.RunAsync("savings", "10000", "5%", "30", "--contribution", "200", "--save-summary");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        var file = $"{TestConsole.Prefix}compound-interest-summary.txt";
        _console.Files().ShouldBe([$"{TestConsole.Prefix}compound-interest-summary.txt", $"{TestConsole.Prefix}compound-interest.csv"]);
        _console.Read(file).ShouldBe(
            "interestengine savings 10000 5% 30 --contribution 200 --save-summary\n" +
            "Started 2026-12-07 14:32:07 +01:00\n" +
            "\n" +
            result.Out);
        result.Out.ShouldContain(file);
        Text.Words(_console.Read(file)).ShouldEndWith(Text.Disclaimer);
    }

    [Fact]
    public async Task The_command_in_the_summary_file_is_quoted_where_a_shell_needs_it()
    {
        await _console.RunAsync("loan", "15000", "7.9%", "5", "-o", "my results", "--save-summary");

        var summary = _console.Read($"my results/{TestConsole.Prefix}loan-summary.txt");
        Text.Lines(summary)[0].ShouldBe("interestengine loan 15000 7.9% 5 -o 'my results' --save-summary");
    }

    [Fact]
    public async Task Without_tables_the_summary_file_is_the_only_file()
    {
        var result = await _console.RunAsync("loan", "15000", "7.9%", "5", "--no-tables", "--save-summary");

        _console.Files().ShouldBe([$"{TestConsole.Prefix}loan-summary.txt"]);
        result.Out.ShouldContain($"Wrote {TestConsole.Prefix}loan-summary.txt");
    }

    [Fact]
    public async Task Quiet_leaves_the_summary_off_the_screen_but_in_its_file()
    {
        var result = await _console.RunAsync("loan", "15000", "7.9%", "5", "--quiet", "--save-summary");

        result.Out.ShouldBeEmpty();
        var summary = _console.Read($"{TestConsole.Prefix}loan-summary.txt");
        summary.ShouldContain("Total paid");
        Text.Words(summary).ShouldEndWith(Text.Disclaimer);
    }

    private static List<string> Before(IReadOnlyList<string> lines, string start) =>
        [.. lines.TakeWhile(line => !line.StartsWith(start, StringComparison.Ordinal))];
}
