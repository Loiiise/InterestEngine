namespace InterestEngine.ConsoleApp.Tests;

// Where a run's files go and what they're called: the prefix from the time it started, -o, --name, --run-folder,
// --no-prefix, --no-tables and -o -; the next number when a name is taken, for the whole run; nothing replaced without
// --no-prefix; names refused before anything is calculated; and the warning about long paths.
public class NamesAndFilesTests : IDisposable
{
    private const string Prefix = TestConsole.Prefix;

    private static readonly string[] Example = ["mortgage", "--example"];

    private static readonly string[] Loan = ["loan", "15000", "7.9%", "5"];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    [Fact]
    public async Task Every_file_of_a_run_starts_with_the_time_it_started_and_the_programs_name()
    {
        (await _console.RunAsync(Example)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"{Prefix}mortgage-maximum.csv", $"{Prefix}mortgage-minimum.csv", $"{Prefix}mortgage.csv"]);
    }

    [Fact]
    public async Task The_stamp_is_the_local_time()
    {
        _console.Time = new DateTimeOffset(2026, 12, 7, 23, 59, 30, TimeSpan.FromHours(-5));

        (await _console.RunAsync(Loan)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe(["2026-12-07-2359-interestengine-loan.csv"]);
    }

    [Fact]
    public async Task Output_puts_the_files_in_that_folder_and_makes_it()
    {
        (await _console.RunAsync([.. Example, "-o", "results"])).ExitCode.ShouldBe(ExitCodes.Done);
        (await _console.RunAsync([.. Loan, "--output", "a/b/c"])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe(
        [
            $"a/b/c/{Prefix}loan.csv",
            $"results/{Prefix}mortgage-maximum.csv", $"results/{Prefix}mortgage-minimum.csv", $"results/{Prefix}mortgage.csv",
        ]);
    }

    [Fact]
    public async Task Output_takes_any_folder_spaces_and_all()
    {
        var folder = Path.Combine(_console.Folder, "my results (2026)");

        (await _console.RunAsync([.. Loan, "-o", folder])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"my results (2026)/{Prefix}loan.csv"]);
    }

    [Fact]
    public async Task A_name_takes_the_engines_place()
    {
        (await _console.RunAsync([.. Example, "--name", "house"])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"{Prefix}house-maximum.csv", $"{Prefix}house-minimum.csv", $"{Prefix}house.csv"]);
    }

    [Fact]
    public async Task A_run_folder_holds_the_files_with_short_names()
    {
        (await _console.RunAsync([.. Example, "--run-folder"])).ExitCode.ShouldBe(ExitCodes.Done);
        (await _console.RunAsync([.. Loan, "--run-folder", "--name", "car", "-o", "results"])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe(
        [
            $"{Prefix}mortgage/mortgage-maximum.csv", $"{Prefix}mortgage/mortgage-minimum.csv", $"{Prefix}mortgage/mortgage.csv",
            $"results/{Prefix}car/car.csv",
        ]);
    }

    [Fact]
    public async Task No_prefix_gives_short_names_that_the_next_run_replaces()
    {
        (await _console.RunAsync([.. Loan, "--no-prefix"])).ExitCode.ShouldBe(ExitCodes.Done);
        (await _console.RunAsync(["loan", "20000", "7.9%", "5", "--no-prefix"])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe(["loan.csv"]);
        _console.Table("loan.csv")[0, "opening_balance"].ShouldBe("20000.00");
    }

    [Fact]
    public async Task No_tables_writes_no_files()
    {
        var result = await _console.RunAsync([.. Example, "--no-tables"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Out.ShouldContain("No files written (--no-tables).");
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_dash_writes_the_expected_table_to_standard_output_and_no_files()
    {
        var result = await _console.RunAsync([.. Example, "-o", "-"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        Text.Lines(result.Out).Count.ShouldBe(361);
        result.Out.ShouldStartWith("period;year;month;currency;");
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_second_run_in_the_same_minute_takes_the_next_number()
    {
        for (var run = 0; run < 3; run++)
        {
            (await _console.RunAsync(Loan)).ExitCode.ShouldBe(ExitCodes.Done);
        }

        _console.Files().ShouldBe(["2026-12-07-1432-2-interestengine-loan.csv", "2026-12-07-1432-3-interestengine-loan.csv", $"{Prefix}loan.csv"]);
    }

    [Fact]
    public async Task The_whole_run_moves_when_any_of_its_names_is_taken()
    {
        _console.Write($"{Prefix}mortgage-minimum.csv", "mine");

        var result = await _console.RunAsync(Example);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        _console.Files().ShouldBe(
        [
            "2026-12-07-1432-2-interestengine-mortgage-maximum.csv",
            "2026-12-07-1432-2-interestengine-mortgage-minimum.csv",
            "2026-12-07-1432-2-interestengine-mortgage.csv",
            $"{Prefix}mortgage-minimum.csv",
        ]);
        _console.Read($"{Prefix}mortgage-minimum.csv").ShouldBe("mine");
        result.Out.ShouldContain("2026-12-07-1432-2-interestengine-mortgage.csv");
    }

    [Fact]
    public async Task A_taken_run_folder_moves_to_the_next_number()
    {
        _console.Write($"{Prefix}mortgage/notes.txt", "mine");

        (await _console.RunAsync([.. Example, "--run-folder"])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldContain("2026-12-07-1432-2-interestengine-mortgage/mortgage.csv");
        _console.Files().ShouldContain($"{Prefix}mortgage/notes.txt");
        _console.Files().Count.ShouldBe(4);
    }

    [Fact]
    public async Task A_name_that_cannot_be_used_is_refused_before_anything_is_calculated()
    {
        var result = await _console.RunAsync([.. Loan, "--name", "my car.v2"]);

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("--name 'my car.v2' can't be used: ' ' and '.' can't be in a name.");
        result.Error.ShouldContain(Text.NameCharacters);
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_name_with_an_extension_is_told_the_program_adds_it()
    {
        var result = await _console.RunAsync([.. Loan, "--name", "car.csv"]);

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("--name takes a name without extension, like --name car: the program adds .csv, .json and .txt itself.");
    }

    [Fact]
    public async Task A_name_of_195_characters_is_written_with_the_longest_ending_and_one_of_196_refused()
    {
        var longest = new string('a', 195);

        // The plan's raw accounts of the minimum scenario have the longest ending: -accounts-minimum_raw.csv.
        (await _console.RunAsync("plan", "--example", "--name", longest, "--columns", "period", "--save-raw-output")).ExitCode.ShouldBe(ExitCodes.Done);
        _console.Files().ShouldContain($"{Prefix}{longest}-accounts-minimum_raw.csv");

        var refused = await _console.RunAsync([.. Loan, "--name", longest + "a"]);
        refused.ExitCode.ShouldBe(ExitCodes.Usage);
        refused.Error.ShouldContain("195");
    }

    [Fact]
    public async Task A_path_over_218_characters_is_warned_about_and_written_anyway()
    {
        var name = NameForPathOf(219);

        var result = await _console.RunAsync([.. Loan, "--name", name]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldContain("218 characters");
        _console.Files().ShouldBe([$"{Prefix}{name}.csv"]);
    }

    [Fact]
    public async Task A_path_of_218_characters_is_not_warned_about()
    {
        var result = await _console.RunAsync([.. Loan, "--name", NameForPathOf(218)]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldNotContain("218");
    }

    /// <summary>A name that makes the loan's one file's whole path this long.</summary>
    private string NameForPathOf(int length)
    {
        var rest = Path.Combine(_console.Folder, $"{Prefix}.csv").Length;
        var characters = length - rest;
        if (characters is < 1 or > 195)
        {
            Assert.Skip($"The temporary folder's path ({_console.Folder}) leaves no room for a name that makes a path of {length} characters.");
        }

        return new string('a', characters);
    }
}
