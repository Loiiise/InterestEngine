using System.Globalization;

namespace InterestEngine.ConsoleApp.Tests;

// --columns, --drop-columns and --save-raw-output: every table a run writes keeps, or drops, the columns named, by the
// names on its first line, in any case; a name that changes nothing and a table left without columns are said before the
// run, which goes on; the raw files hold every column, in the run's style; and the flags that can't count are refused.
public class ColumnsTests : IDisposable
{
    private static readonly string[] Loan = ["loan", "15000", "7.9%", "5"];
    private static readonly string[] Plan = ["plan", "--example", "--runs", "100"];
    private static readonly string[] Savings = ["savings", "10000", "2%..8%", "2", "--contribution", "200", "--inflation", "1%..3%", "--runs", "100"];

    private static readonly string[] Mortgage =
    [
        "mortgage", "350000", "4%", "--fixed-period", "10y", "--follow-up-rate", "3%..6%",
        "--part", "principal=100000,rate=3.5%,repayment=interest-only", "--home-value", "400000", "--runs", "100",
    ];

    /// <summary>A taxed mortgage with a home value and inflation: twelve figures in the percentiles file, six of them real.</summary>
    private static readonly string[] WideMortgage =
    [
        "mortgage", "350000", "4%", "--fixed-period", "10y", "--follow-up-rate", "3%..6%", "--inflation", "1%..3%",
        "--tax", "nl", "--income", "65000", "--home-value", "400000", "--runs", "20000",
    ];

    private readonly TestConsole _console = new();

    /// <summary>The same command without the flags, in a folder of its own.</summary>
    private readonly TestConsole _plain = new();

    public void Dispose()
    {
        _console.Dispose();
        _plain.Dispose();
    }

    /// <summary>Every band there is: 0.1% to 99.9%, in steps of 0.1%.</summary>
    private static string[] EveryBand =>
        [.. Enumerable.Range(1, 999).Select(tenths => (tenths / 10m).ToString("0.#", CultureInfo.InvariantCulture) + "%")];

    /// <summary>Runs a command with --no-prefix, and returns the tables it wrote by their file names.</summary>
    private static async Task<Dictionary<string, string>> TablesOf(TestConsole console, params string[] args)
    {
        var result = await console.RunAsync([.. args, "--no-prefix"]);
        result.ExitCode.ShouldBe(ExitCodes.Done, result.ToString());
        return console.Files().Where(file => file.EndsWith(".csv", StringComparison.Ordinal)).ToDictionary(file => file, console.Read);
    }

    /// <summary>The labels of a table's first line.</summary>
    private static IReadOnlyList<string> Header(string table) => CsvTable.Parse(table).Header;

    /// <summary>Checks that a table is the whole one with only these columns, in this order, cell for cell.</summary>
    private static void ShouldHoldColumns(string written, string whole, IReadOnlyList<string> columns)
    {
        var table = CsvTable.Parse(written);
        var all = CsvTable.Parse(whole);
        table.Header.ShouldBe(columns);
        table.Rows.Count.ShouldBe(all.Rows.Count);
        for (var row = 0; row < all.Rows.Count; row++)
        {
            table.Rows[row].ShouldBe([.. columns.Select(column => all[row, column])]);
        }
    }

    // Choosing.

    [Fact]
    public async Task Columns_writes_only_the_columns_named_in_the_order_named()
    {
        var plain = await TablesOf(_plain, Loan);

        var chosen = await TablesOf(_console, [.. Loan, "--columns", "closing_balance", "period"]);

        chosen.Keys.ShouldBe(["loan.csv"]);
        ShouldHoldColumns(chosen["loan.csv"], plain["loan.csv"], ["closing_balance", "period"]);
    }

    [Fact]
    public async Task Drop_columns_writes_every_column_but_those_in_the_tables_order()
    {
        var plain = await TablesOf(_plain, Loan);

        var chosen = await TablesOf(_console, [.. Loan, "--drop-columns", "interest_rate", "currency"]);

        ShouldHoldColumns(
            chosen["loan.csv"], plain["loan.csv"], [.. Header(plain["loan.csv"]).Where(label => label is not ("interest_rate" or "currency"))]);
    }

    [Fact]
    public async Task A_column_is_named_in_any_case_and_written_as_the_table_writes_it()
    {
        var plain = await TablesOf(_plain, Loan);

        ShouldHoldColumns((await TablesOf(_console, [.. Loan, "--columns", "PERIOD", "Closing_Balance"]))["loan.csv"], plain["loan.csv"], ["period", "closing_balance"]);
        Header((await TablesOf(_console, [.. Loan, "--drop-columns", "INTEREST_RATE"]))["loan.csv"]).ShouldNotContain("interest_rate");
    }

    [Fact]
    public async Task Every_table_of_a_plan_keeps_the_columns_named_that_it_has()
    {
        string[] named = ["period", "account", "closing_balance"];
        var plain = await TablesOf(_plain, Plan);

        var chosen = await TablesOf(_console, [.. Plan, "--columns", .. named]);

        chosen.Keys.ShouldBe(plain.Keys, ignoreOrder: true);
        foreach (var (file, whole) in plain)
        {
            ShouldHoldColumns(chosen[file], whole, [.. named.Where(Header(whole).Contains)]);
        }

        Header(chosen["plan-minimum.csv"]).ShouldBe(["period", "closing_balance"]);
        Header(chosen["plan-accounts-maximum.csv"]).ShouldBe(["period", "account", "closing_balance"]);
        Header(chosen["plan-taxes.csv"]).ShouldBe(["period"]);
        Header(chosen["plan-milestones.csv"]).ShouldBe(["period"]);
        Header(chosen["plan-percentiles.csv"]).ShouldBe(["period"]);
    }

    [Fact]
    public async Task Every_table_of_a_mortgage_drops_the_columns_named_that_it_has()
    {
        string[] dropped = ["year", "month", "currency", "payment", "home_value_p10_0"];
        var plain = await TablesOf(_plain, Mortgage);

        var chosen = await TablesOf(_console, [.. Mortgage, "--drop-columns", .. dropped]);

        chosen.Keys.ShouldBe(plain.Keys, ignoreOrder: true);
        chosen.Keys.ShouldContain("mortgage-parts-minimum.csv");
        chosen.Keys.ShouldContain("mortgage-percentiles.csv");
        foreach (var (file, whole) in plain)
        {
            ShouldHoldColumns(chosen[file], whole, [.. Header(whole).Where(label => !dropped.Contains(label))]);
        }
    }

    [Fact]
    public async Task A_percentile_and_a_figure_in_todays_money_are_columns_of_their_own()
    {
        var plain = await TablesOf(_plain, Savings);

        var chosen = await TablesOf(_console, [.. Savings, "--columns", "period", "closing_balance_median", "closing_balance_real_p90_0", "closing_balance"]);

        ShouldHoldColumns(
            chosen["compound-interest-percentiles.csv"], plain["compound-interest-percentiles.csv"], ["period", "closing_balance_median", "closing_balance_real_p90_0"]);
        ShouldHoldColumns(chosen["compound-interest.csv"], plain["compound-interest.csv"], ["period", "closing_balance"]);
    }

    [Fact]
    public async Task The_table_on_standard_output_has_the_columns_named()
    {
        var result = await _console.RunAsync([.. Loan, "-o", "-", "--columns", "period", "closing_balance"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines.Take(3).ShouldBe(["period;closing_balance", "1;14793.87", "2;14586.42"]);
        result.OutLines.Count.ShouldBe(61);
    }

    [Fact]
    public async Task The_columns_kept_are_written_in_the_runs_style()
    {
        var result = await _console.RunAsync([.. Loan, "-o", "-", "--columns", "period", "closing_balance", "--separator", ",", "--yearly"]);

        result.OutLines.Take(2).ShouldBe(["period,closing_balance", "1,12438.05"]);
    }

    // What's said before the run.

    [Fact]
    public async Task A_name_no_table_has_is_said_and_the_run_goes_on()
    {
        var plain = await TablesOf(_plain, Loan);

        var result = await _console.RunAsync([.. Loan, "--no-prefix", "--drop-columns", "inflation_rate"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldContain("--drop-columns inflation_rate: no table of this run has that column, so it drops nothing.");
        _console.Read("loan.csv").ShouldBe(plain["loan.csv"]);
    }

    [Fact]
    public async Task A_name_close_to_a_column_gets_a_suggestion()
    {
        var result = await _console.RunAsync([.. Loan, "--no-prefix", "--columns", "closing_balanse", "period"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldContain("--columns closing_balanse: no table of this run has that column. Did you mean 'closing_balance'?");
        Header(_console.Read("loan.csv")).ShouldBe(["period"]);
    }

    [Fact]
    public async Task A_yearly_table_has_no_month_so_naming_it_is_said()
    {
        var result = await _console.RunAsync([.. Loan, "--no-prefix", "--yearly", "--columns", "period", "month"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldContain("--columns month: no table of this run has that column.");
        Header(_console.Read("loan.csv")).ShouldBe(["period"]);
    }

    [Fact]
    public async Task A_name_named_twice_is_said_and_counts_once()
    {
        var columns = await _console.RunAsync([.. Loan, "--no-prefix", "--columns", "period", "closing_balance", "PERIOD"]);

        columns.ErrorLines.ShouldContain("--columns names period twice; it's written once.");
        Header(_console.Read("loan.csv")).ShouldBe(["period", "closing_balance"]);

        var dropped = await _console.RunAsync([.. Loan, "--no-prefix", "--drop-columns", "currency", "currency"]);

        dropped.ErrorLines.ShouldContain("--drop-columns names currency twice; it counts once.");
        Header(_console.Read("loan.csv")).ShouldNotContain("currency");
    }

    [Fact]
    public async Task Tables_left_without_columns_are_written_empty_and_said()
    {
        string[] empty = ["plan-taxes.csv", "plan-taxes-minimum.csv", "plan-taxes-maximum.csv", "plan-milestones.csv", "plan-percentiles.csv"];

        var result = await _console.RunAsync([.. Plan, "--no-prefix", "--columns", "closing_balance"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldContain(
            "--columns keeps no column of plan-taxes.csv, plan-taxes-minimum.csv, plan-taxes-maximum.csv, plan-milestones.csv and " +
            "plan-percentiles.csv, so they're written empty.");
        foreach (var file in empty)
        {
            _console.Bytes(file).ShouldBeEmpty();
        }

        Header(_console.Read("plan.csv")).ShouldBe(["closing_balance"]);
    }

    [Fact]
    public async Task One_table_left_without_columns_is_said_on_its_own_and_has_no_rows()
    {
        var header = Header((await TablesOf(_plain, Loan))["loan.csv"]);

        var result = await _console.RunAsync([.. Loan, "--no-prefix", "--drop-columns", .. header]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldBe(["--drop-columns keeps no column of loan.csv, so it's written empty."]);
        _console.Bytes("loan.csv").ShouldBeEmpty();
        result.OutLines.ShouldContain("Wrote loan.csv (0 rows).");
    }

    [Fact]
    public async Task A_table_on_standard_output_left_without_columns_writes_nothing()
    {
        var result = await _console.RunAsync([.. Loan, "-o", "-", "--columns", "inflation_rate"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Out.ShouldBeEmpty();
        result.ErrorLines.ShouldContain("--columns inflation_rate: no table of this run has that column.");
        result.ErrorLines.ShouldContain("--columns keeps no column of the table, so nothing is written to standard output.");
    }

    [Fact]
    public async Task Quiet_leaves_out_what_the_flags_say()
    {
        var result = await _console.RunAsync([.. Loan, "--quiet", "--columns", "period", "inflation_rate", "period", "--save-raw-output"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldBeEmpty();
    }

    public static TheoryData<string[]> Runs => new()
    {
        { ["savings", "10000", "2%..8%", "3", "--contribution", "-200", "--tax", "nl", "--inflation", "1%..3%", "--runs", "100"] },
        { ["savings", "10000", "5%", "3", "--period", "year"] },
        { ["loan", "15000", "5%..9%", "2", "--yearly", "--runs", "100"] },
        {
            [
                "mortgage", "350000", "4%", "--fixed-period", "10y", "--follow-up-rate", "3%..6%", "--part", "principal=100000,rate=3.5%",
                "--tax", "nl", "--income", "65000", "--home-value", "400000", "--inflation", "1%..3%", "--runs", "100",
            ]
        },
        { ["pension", "5000", "2%..8%", "5", "5", "--tax", "nl", "--salary", "60000", "--runs", "100"] },
        { ["plan", "--example", "--runs", "100", "--yearly"] },
    };

    [Theory]
    [MemberData(nameof(Runs))]
    public async Task Every_column_a_run_writes_can_be_named_without_a_word(string[] args)
    {
        var plain = await TablesOf(_plain, args);
        var every = plain.Values.SelectMany(Header).Distinct().ToArray();

        var result = await _console.RunAsync([.. args, "--no-prefix", "--columns", .. every]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldBeEmpty();
    }

    // The raw files.

    [Fact]
    public async Task Raw_output_writes_every_table_whole_next_to_the_chosen_one()
    {
        var plain = await TablesOf(_plain, Plan);

        var chosen = await TablesOf(_console, [.. Plan, "--columns", "period", "closing_balance", "--save-raw-output"]);

        chosen.Keys.ShouldBe([.. plain.Keys, .. plain.Keys.Select(Raw)], ignoreOrder: true);
        foreach (var (file, whole) in plain)
        {
            chosen[Raw(file)].ShouldBe(whole);
        }

        static string Raw(string file) => file[..^".csv".Length] + "_raw.csv";
    }

    [Fact]
    public async Task A_raw_file_is_written_in_the_runs_style()
    {
        string[] style = ["--separator", "|", "--decimal", ",", "--exact", "--yearly", "--negative-debt"];
        var plain = await TablesOf(_plain, [.. Loan, .. style]);

        var chosen = await TablesOf(_console, [.. Loan, .. style, "--columns", "period", "--save-raw-output"]);

        chosen["loan_raw.csv"].ShouldBe(plain["loan.csv"]);
        chosen["loan.csv"].ShouldStartWith("period\n1\n2\n");
    }

    [Fact]
    public async Task A_table_left_without_columns_has_its_whole_raw_file()
    {
        var plain = await TablesOf(_plain, Loan);

        var chosen = await TablesOf(_console, [.. Loan, "--columns", "inflation_rate", "--save-raw-output"]);

        chosen["loan.csv"].ShouldBeEmpty();
        chosen["loan_raw.csv"].ShouldBe(plain["loan.csv"]);
    }

    [Fact]
    public async Task Raw_output_without_a_column_flag_is_said_and_both_files_are_written()
    {
        var result = await _console.RunAsync([.. Loan, "--no-prefix", "--save-raw-output"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldContain(
            "--save-raw-output without --columns or --drop-columns: each _raw file is the same as its table. Both are written.");
        _console.Files().ShouldBe(["loan.csv", "loan_raw.csv"]);
        _console.Read("loan_raw.csv").ShouldBe(_console.Read("loan.csv"));
    }

    [Fact]
    public async Task The_files_written_include_the_raw_files()
    {
        var result = await _console.RunAsync([.. Loan, "--no-prefix", "--columns", "period", "--save-raw-output"]);

        result.OutLines.ShouldContain("Wrote 2 files, 60 rows each:");
        result.OutLines.ShouldContain("  loan.csv");
        result.OutLines.ShouldContain("  loan_raw.csv");
    }

    [Fact]
    public async Task A_raw_files_name_that_is_taken_moves_the_run_to_the_next_number()
    {
        _console.Write($"{TestConsole.Prefix}loan_raw.csv", "taken");

        var result = await _console.RunAsync([.. Loan, "--columns", "period", "--save-raw-output"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        _console.Files().ShouldContain("2026-12-07-1432-2-interestengine-loan.csv");
        _console.Files().ShouldContain("2026-12-07-1432-2-interestengine-loan_raw.csv");
    }

    [Fact]
    public async Task A_raw_files_long_path_is_warned_about()
    {
        // A name that makes loan.csv's whole path 216 characters long, and so loan_raw.csv's 220.
        var characters = 216 - Path.Combine(_console.Folder, $"{TestConsole.Prefix}.csv").Length;
        if (characters is < 1 or > 195)
        {
            Assert.Skip($"The temporary folder's path ({_console.Folder}) leaves no room for a name that makes a path of 216 characters.");
        }

        var name = new string('a', characters);

        var result = await _console.RunAsync([.. Loan, "--name", name, "--columns", "period", "--save-raw-output"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldContain($"{TestConsole.Prefix}{name}_raw.csv has a path of 220 characters");
        result.Error.ShouldNotContain($"{TestConsole.Prefix}{name}.csv has a path");
    }

    // Refused.

    [Fact]
    public void Columns_and_drop_columns_together_are_refused() =>
        _console.Refusal([.. Loan, "--columns", "period", "--drop-columns", "currency"]).ShouldBe(
            "--columns and --drop-columns don't go together: --columns writes only the columns it names, --drop-columns every " +
            "column but those. Leave one out.");

    public static TheoryData<string[]> TableFlags => new()
    {
        { ["--columns", "period"] },
        { ["--drop-columns", "currency"] },
        { ["--save-raw-output"] },
    };

    [Theory]
    [MemberData(nameof(TableFlags))]
    public void The_flags_only_count_when_tables_are_written(string[] flag) =>
        _console.Refusal([.. Loan, "--no-tables", .. flag]).ShouldBe($"{flag[0]} only counts when tables are written. Leave {flag[0]} out, or --no-tables.");

    [Fact]
    public void Raw_output_only_counts_when_files_are_written() =>
        _console.Refusal([.. Loan, "-o", "-", "--save-raw-output"]).ShouldBe(
            "--save-raw-output only counts when files are written, and -o - writes the table to standard output instead. Leave " +
            "--save-raw-output out, or -o -.");

    [Fact]
    public void A_column_flag_takes_at_least_one_name_and_is_given_once()
    {
        _console.Refusal([.. Loan, "--columns"]).ShouldStartWith("--columns needs a value: the names of the columns");
        _console.Refusal([.. Loan, "--drop-columns", "--yearly"]).ShouldStartWith("--drop-columns needs a value: the names of the columns");
        _console.Refusal([.. Loan, "--columns", "period", "--columns", "year"]).ShouldBe("--columns is given twice: give it once.");
    }

    [Fact]
    public void When_values_are_missing_after_two_lists_the_message_names_both() =>
        _console.Refusal("savings", "--runs", "1000", "--bands", "50%", "--columns", "period", "10000", "2%..8%", "30").ShouldEndWith(
            "--bands and --columns take every word up to the next flag: give the values before them, or end them with --.");

    // With the other flags.

    [Fact]
    public async Task The_summary_on_the_screen_is_the_same()
    {
        var plain = await _plain.RunAsync([.. Loan, "--no-prefix"]);

        var chosen = await _console.RunAsync([.. Loan, "--no-prefix", "--columns", "period", "closing_balance"]);

        chosen.Out.ShouldBe(plain.Out);
    }

    [Fact]
    public async Task The_settings_file_is_the_same_with_or_without_the_flags()
    {
        string[] args = [.. Loan, "--no-prefix", "--save-settings"];
        (await _plain.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        (await _console.RunAsync([.. args, "--columns", "period", "--save-raw-output"])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Read("loan-settings.json").ShouldBe(_plain.Read("loan-settings.json"));
    }

    [Fact]
    public async Task The_saved_summary_starts_with_the_command_as_typed()
    {
        (await _console.RunAsync([.. Loan, "--no-prefix", "--save-summary", "--columns", "period", "closing_balance"])).ExitCode.ShouldBe(ExitCodes.Done);

        Text.Lines(_console.Read("loan-summary.txt"))[0].ShouldBe("interestengine loan 15000 7.9% 5 --no-prefix --save-summary --columns period closing_balance");
    }

    [Fact]
    public async Task The_width_of_a_percentiles_file_counts_only_the_columns_written()
    {
        _console.Cancellation = new CancellationToken(canceled: true);

        var result = await _console.RunAsync([.. WideMortgage, "--bands", .. EveryBand, "--columns", "period", "payment_median"]);

        result.ExitCode.ShouldBe(ExitCodes.Stopped);
        result.Error.ShouldNotContain("more than a spreadsheet opens");
    }

    [Fact]
    public async Task A_raw_percentiles_file_wider_than_a_spreadsheet_is_announced()
    {
        _console.Cancellation = new CancellationToken(canceled: true);

        var result = await _console.RunAsync([.. WideMortgage, "--bands", .. EveryBand, "--columns", "period", "--save-raw-output"]);

        result.ExitCode.ShouldBe(ExitCodes.Stopped);
        result.ErrorLines.ShouldContain(
            "The raw percentiles file has 23,992 columns, more than a spreadsheet opens (16,384). It's written in full; Excel and " +
            "LibreOffice show the first 16,384.");
        result.Error.ShouldNotContain("The percentiles file has");
    }

    // Help.

    [Fact]
    public async Task The_help_of_columns_says_how_the_names_are_written_and_found()
    {
        var result = await _console.RunAsync("help", "--columns");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines[0].ShouldStartWith("--columns <column>...");
        result.Out.ShouldContain("in the order named");
        result.Out.ShouldContain("written empty");
        result.Out.ShouldContain("'interestengine help output'");
        result.Out.ShouldContain("interestengine loan 15000 7.9% 5 -o - | head -n 1");
    }

    [Fact]
    public async Task The_help_of_drop_columns_says_it_keeps_the_tables_order()
    {
        var result = await _console.RunAsync("help", "--drop-columns");

        result.OutLines[0].ShouldStartWith("--drop-columns <column>...");
        result.Out.ShouldContain("every column but the ones it names, in the table's own order");
    }

    [Fact]
    public async Task The_help_of_save_raw_output_names_the_raw_files()
    {
        var result = await _console.RunAsync("help", "--save-raw-output");

        result.OutLines[0].ShouldStartWith("--save-raw-output");
        result.Out.ShouldContain("<name>_raw.csv");
    }

    [Fact]
    public async Task The_help_of_no_tables_names_every_flag_about_tables()
    {
        var result = await _console.RunAsync("help", "--no-tables");

        result.Out.ShouldContain("--columns");
        result.Out.ShouldContain("--drop-columns");
        result.Out.ShouldContain("--save-raw-output");
    }

    [Fact]
    public async Task The_help_on_the_output_explains_choosing_columns_and_the_raw_files()
    {
        var result = await _console.RunAsync("help", "output");

        result.Out.ShouldContain("Choosing columns");
        result.Out.ShouldContain("--drop-columns");
        result.Out.ShouldContain("<name>_raw.csv");
    }
}
