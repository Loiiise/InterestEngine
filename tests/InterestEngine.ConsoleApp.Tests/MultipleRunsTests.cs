namespace InterestEngine.ConsoleApp.Tests;

// A command with several runs: the list before them, every run checked before the first one calculates, each run's
// files named after its engine and settings and written when it's done, each run's summary under its own line, one
// summary file and one settings file for the command, and Ctrl+C or an error that stops at a run and keeps the runs
// before it.
public class MultipleRunsTests : IDisposable
{
    private const string File = SettingsFiles.Name;

    private const string Prefix = TestConsole.Prefix;

    private readonly TestConsole _console = new();

    public MultipleRunsTests() => _console.Write(File, SettingsFiles.Six().ToJson());

    public void Dispose() => _console.Dispose();

    [Fact]
    public async Task The_runs_are_listed_before_they_run()
    {
        var result = await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2", "--tax-settings", "all", "--no-tables");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines[0].ShouldStartWith("6 runs, ");
        result.ErrorLines[0].ShouldEndWith(" in all: 2 engines × 3 tax settings × each engine's own inflation.");
        var runs = result.ErrorLines.Skip(1).Take(6).ToList();
        runs[0].Split(' ', StringSplitOptions.RemoveEmptyEntries)[0].ShouldBe("1");
        runs[0].ShouldContain("Loan");
        runs[0].ShouldContain("Netherlands (newest)");
        runs[0].ShouldContain("Dutch history");
        runs[5].Split(' ', StringSplitOptions.RemoveEmptyEntries)[0].ShouldBe("6");
        runs[5].ShouldContain("Mortgage 2");
        runs[5].ShouldContain("Belgium 2026");
        runs[5].ShouldContain("Sticky high prices");
        result.Error.ShouldContain("Loan isn't taxed, so its 3 runs with different tax settings come out the same.");
        result.ErrorLines[^1].ShouldBe("Ctrl+C stops it; runs that are done stay written.");
    }

    [Fact]
    public async Task The_list_says_how_the_runs_add_up()
    {
        var every = await _console.RunAsync("from-settings", File, "--inflation-settings", "all", "--no-tables", "--engine-settings", "Loan", "Mortgage");
        var named = await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "--tax-settings", "Germany 2025", "--no-tables");

        every.ErrorLines[0].ShouldEndWith(" in all: 2 engines × each engine's own tax setting × 2 inflation settings.");
        named.Error.ShouldNotContain("runs, ");
    }

    [Fact]
    public async Task Quiet_leaves_the_list_out()
    {
        var result = await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2", "--no-tables", "--quiet");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldBeEmpty();
        result.Out.ShouldBeEmpty();
    }

    [Fact]
    public async Task Each_runs_summary_comes_under_its_own_line_and_the_disclaimer_once_at_the_end()
    {
        var result = await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2", "--no-tables");

        var lines = result.OutLines;
        var first = lines.ToList().IndexOf("Run 1 of 2 · Loan · Dutch history");
        var second = lines.ToList().IndexOf("Run 2 of 2 · Mortgage 2 · Germany 2025 · Sticky high prices");
        first.ShouldBe(0);
        second.ShouldBeGreaterThan(first);
        lines.Take(second).ShouldContain(line => line.TrimStart().StartsWith("Total interest", StringComparison.Ordinal));
        lines.Skip(second).ShouldContain(line => line.TrimStart().StartsWith("Total interest", StringComparison.Ordinal));
        result.Out.Split("financial advice").Length.ShouldBe(2);
        Text.Words(result.Out).ShouldEndWith(Text.Disclaimer);
        result.Out.ShouldContain("No files written (--no-tables).");
    }

    [Fact]
    public async Task Each_run_writes_its_files_named_after_its_engine()
    {
        var result = await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        _console.Files().ShouldBe(
        [
            $"{Prefix}loan.csv",
            $"{Prefix}mortgage-2-maximum.csv",
            $"{Prefix}mortgage-2-minimum.csv",
            $"{Prefix}mortgage-2.csv",
            File,
        ]);
        result.Out.ShouldContain($"{Prefix}loan.csv");
        result.Out.ShouldContain($"{Prefix}mortgage-2.csv");
    }

    [Fact]
    public async Task More_than_one_tax_or_inflation_setting_adds_their_names_to_the_files()
    {
        await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "--tax-settings", "Germany 2025", "Belgium 2026", "--inflation-settings", "all");

        _console.Files().ShouldBe(
        [
            $"{Prefix}loan-belgium-2026-dutch-history.csv",
            $"{Prefix}loan-belgium-2026-sticky-high-prices.csv",
            $"{Prefix}loan-germany-2025-dutch-history.csv",
            $"{Prefix}loan-germany-2025-sticky-high-prices.csv",
            File,
        ]);
    }

    [Fact]
    public async Task A_name_is_written_in_the_characters_of_a_file_name()
    {
        var file = SettingsFiles.Six();
        file.Rename(SettingsItem.Engine(EngineKind.Loan, "Loan"), "Lening Één (auto)");
        _console.Write("names.json", file.ToJson());

        await _console.RunAsync("from-settings", "names.json", "--engine-settings", "Lening Één (auto)", "Mortgage 2", "--no-prefix");

        _console.Files().ShouldContain("lening-een-auto.csv");
    }

    [Fact]
    public async Task Runs_whose_names_come_out_the_same_get_a_number()
    {
        var file = SettingsFiles.Six();
        file.Rename(SettingsItem.Engine(EngineKind.Loan, "Loan"), "Car!");
        var copy = file.Copy(SettingsItem.Engine(EngineKind.Loan, "Car!"));
        file.Rename(copy, "Car?");
        _console.Write("cars.json", file.ToJson());

        await _console.RunAsync("from-settings", "cars.json", "--engine-settings", "Car!", "Car?");

        _console.Files().ShouldBe([$"{Prefix}car-2.csv", $"{Prefix}car.csv", "cars.json", File]);
    }

    [Fact]
    public async Task The_name_flag_comes_before_each_runs_name()
    {
        await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2", "--name", "house");

        _console.Files().ShouldContain($"{Prefix}house-loan.csv");
        _console.Files().ShouldContain($"{Prefix}house-mortgage-2.csv");
    }

    [Fact]
    public async Task A_run_folder_holds_every_run()
    {
        await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2", "--run-folder", "-o", "results");

        _console.Files().ShouldContain($"results/{Prefix}from-settings/loan.csv");
        _console.Files().ShouldContain($"results/{Prefix}from-settings/mortgage-2.csv");
    }

    [Fact]
    public async Task Every_run_of_the_command_takes_the_same_number_in_its_minute()
    {
        _console.Write($"{Prefix}mortgage-2.csv", "taken");

        await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2");

        _console.Files().ShouldContain("2026-12-07-1432-2-interestengine-loan.csv");
        _console.Files().ShouldContain("2026-12-07-1432-2-interestengine-mortgage-2.csv");
        _console.Files().ShouldNotContain($"{Prefix}loan.csv");
    }

    [Fact]
    public async Task A_name_too_long_for_a_file_is_refused_before_anything_runs()
    {
        var result = await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2", "--name", new string('a', 190));

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("run 2 (Mortgage 2)");
        result.Error.ShouldContain("201 characters");
        result.Error.ShouldContain("at most 195");
        _console.Files().ShouldBe([File]);
    }

    [Fact]
    public async Task Every_run_is_checked_before_the_first_one_calculates()
    {
        var file = SettingsFiles.Six();
        ((MortgageSettings)file.Engines.Find("Mortgage 2")!).TermYears = 0;
        _console.Write("broken.json", file.ToJson());
        var started = 0;
        _console.CalculationStarting = () => started++;

        var result = await _console.RunAsync("from-settings", "broken.json", "--engine-settings", "Loan", "Mortgage 2");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("Run 2 (Mortgage 2): ");
        result.Error.ShouldContain("engines.mortgage[1].termYears in broken.json");
        started.ShouldBe(0);
        _console.Files().ShouldBe(["broken.json", File]);
    }

    [Fact]
    public async Task Ctrl_c_stops_the_run_in_progress_and_keeps_the_runs_before_it()
    {
        using var stop = new CancellationTokenSource();
        var started = 0;
        _console.Cancellation = stop.Token;
        _console.CalculationStarting = () =>
        {
            if (++started == 2)
            {
                stop.Cancel();
            }
        };

        var result = await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "--inflation-settings", "all");

        result.ExitCode.ShouldBe(ExitCodes.Stopped);
        result.Error.ShouldContain("Stopped during run 2 of 2: run 1 was written, run 2 wasn't.");
        _console.Files().ShouldBe([$"{Prefix}loan-dutch-history.csv", File]);
    }

    [Fact]
    public async Task An_error_stops_at_its_run_and_keeps_the_runs_before_it()
    {
        var file = SettingsFiles.Six();
        var pot = (CompoundInterestSettings)file.Engines.Find("Compound interest")!;
        pot.Return = Expected.Fixed(0.08m);
        pot.Years = 800;
        _console.Write("large.json", file.ToJson());

        var result = await _console.RunAsync("from-settings", "large.json", "--engine-settings", "Loan", "Compound interest");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("The amounts grow too large to calculate");
        result.Error.ShouldContain("Stopped at run 2 of 2: run 1 was written, run 2 wasn't.");
        _console.Files().ShouldBe([$"{Prefix}loan.csv", "large.json", File]);
    }

    [Fact]
    public async Task Save_summary_writes_one_file_with_every_run()
    {
        var result = await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2", "--no-tables", "--save-summary");

        var name = $"{Prefix}from-settings-summary.txt";
        _console.Files().ShouldBe([name, File]);
        var summary = _console.Read(name);
        Text.Lines(summary)[0].ShouldBe("interestengine from-settings my-settings.json --engine-settings Loan 'Mortgage 2' --no-tables --save-summary");
        summary.ShouldContain("Run 1 of 2 · Loan · Dutch history");
        summary.ShouldContain("Run 2 of 2 · Mortgage 2 · Germany 2025 · Sticky high prices");
        Text.Words(summary).ShouldEndWith(Text.Disclaimer);
        result.Out.ShouldContain($"Wrote {name}");
    }

    [Fact]
    public async Task Save_settings_writes_one_file_with_the_engines_that_ran_and_their_settings()
    {
        await _console.RunAsync("from-settings", File, "--engine-settings", "Loan", "Mortgage 2", "--tax-settings", "all", "--no-tables", "--save-settings");

        var read = SettingsFile.Read(_console.Read($"{Prefix}from-settings-settings.json"));

        read.Problem.ShouldBeNull();
        read.Problems.ShouldBeEmpty();
        read.File.Engines.All.Select(engine => engine.Name).ShouldBe(["Mortgage 2", "Loan"]);
        read.File.TaxSettings.Select(setting => setting.Name).ShouldBe(["Netherlands (newest)", "Germany 2025", "Belgium 2026"]);
        read.File.InflationSettings.Select(setting => setting.Name).ShouldBe(["Dutch history", "Sticky high prices"]);
        read.File.Check().ShouldBeEmpty();
    }

    [Fact]
    public async Task The_saved_settings_make_the_same_runs_again()
    {
        string[] picks = ["--engine-settings", "Loan", "Mortgage 2", "--tax-settings", "all", "--start-year", "2030"];
        await _console.RunAsync(["from-settings", File, .. picks, "--no-tables", "--save-settings"]);

        var again = _console.RunsOf("from-settings", $"{Prefix}from-settings-settings.json", "--engine-settings", "Loan", "Mortgage 2", "--tax-settings", "all");
        var first = _console.RunsOf(["from-settings", File, .. picks]);

        SettingsFiles.Runs(again).ShouldBe(SettingsFiles.Runs(first));
        for (var index = 0; index < first.Runs.Count; index++)
        {
            again.Runs[index].Settings.ShouldBeSettings(first.Runs[index].Settings);
        }
    }

    [Fact]
    public async Task An_engine_command_with_several_runs_names_its_files_after_each_engine()
    {
        await _console.RunAsync("mortgage", "-s", File, "--engine-settings", "all", "--save-summary");

        _console.Files().ShouldContain($"{Prefix}mortgage.csv");
        _console.Files().ShouldContain($"{Prefix}mortgage-2.csv");
        _console.Files().ShouldContain($"{Prefix}mortgage-summary.txt");
    }

    [Fact]
    public async Task One_run_keeps_the_names_it_always_had()
    {
        var result = await _console.RunAsync("mortgage", "-s", File, "--engine-settings", "Mortgage 2");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldBeEmpty();
        _console.Files().ShouldContain($"{Prefix}mortgage.csv");
        result.Out.ShouldNotContain("Run 1 of 1");
    }
}
