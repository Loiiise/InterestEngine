namespace InterestEngine.ConsoleApp.Tests;

// While it runs: the warning before a long run or one that needs a lot of memory, with stronger words when it needs more
// than the computer has; no progress line without a terminal; --verbose; and the runs that end early, each writing
// nothing: outgrowing decimals or memory, Ctrl+C, a folder that can't be made, settings that break an engine's rule.
public class RunningTests : IDisposable
{
    private static readonly string[] MillionFutures =
        ["mortgage", "350000", "4%", "--fixed-period", "10y", "--follow-up-rate", "3%..6%", "--runs", "1000000"];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    private static CancellationToken Cancelled => new(canceled: true);

    [Fact]
    public async Task A_long_run_is_announced_with_how_to_stop_it()
    {
        _console.DeviceFactor = 250;
        _console.Cancellation = Cancelled;

        var result = await _console.RunAsync("savings", "10000", "2%..8%", "30", "--runs", "100000");

        result.ExitCode.ShouldBe(ExitCodes.Stopped);
        result.Error.ShouldContain("This takes a while: 100,000 random futures over 30 years, about ");
        result.Error.ShouldContain("MB of memory.");
        result.Error.ShouldContain("Ctrl+C stops it.");
        result.Error.ShouldNotContain("more than this computer has");
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_short_run_is_not_announced()
    {
        var result = await _console.RunAsync("savings", "10000", "2%..8%", "30", "--runs", "100");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldNotContain("This takes a while");
    }

    [Fact]
    public async Task A_run_needing_more_memory_than_the_computer_has_will_most_likely_run_out()
    {
        _console.AvailableMemory = 4_000_000_000;
        _console.Cancellation = Cancelled;

        var result = await _console.RunAsync(MillionFutures);

        result.ExitCode.ShouldBe(ExitCodes.Stopped);
        result.Error.ShouldContain("1,000,000 random futures over 30 years");
        result.Error.ShouldContain("5.8 GB of memory");
        result.Error.ShouldContain("That's more than this computer has (4.0 GB), so it will most likely run out: fewer --runs needs less.");
        result.Error.ShouldContain("Ctrl+C stops it.");
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task On_a_computer_with_enough_memory_it_only_says_how_much_it_needs()
    {
        _console.Cancellation = Cancelled;

        var result = await _console.RunAsync(MillionFutures);

        result.Error.ShouldContain("5.8 GB of memory");
        result.Error.ShouldNotContain("more than this computer has");
    }

    [Fact]
    public async Task Quiet_leaves_out_the_warning_too()
    {
        _console.DeviceFactor = 250;
        _console.Cancellation = Cancelled;

        var result = await _console.RunAsync("savings", "10000", "2%..8%", "30", "--runs", "100000", "-q");

        result.Error.ShouldNotContain("This takes a while");
    }

    [Fact]
    public async Task There_is_no_progress_line_without_a_terminal()
    {
        var result = await _console.RunAsync("savings", "10000", "2%..8%", "30", "--runs", "200");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldNotContain("Random futures");
        result.Error.ShouldNotContain('\r');
    }

    [Fact]
    public async Task Verbose_puts_every_step_on_its_own_line_with_the_time()
    {
        var result = await _console.RunAsync("savings", "10000", "2%..8%", "30", "--runs", "200", "--verbose");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldNotBeEmpty();
        result.ErrorLines.ShouldAllBe(line => line.StartsWith("14:32:07  "));
        result.Error.ShouldNotContain('\r');
        result.Error.ShouldContain("Scenarios:");
        result.Error.ShouldContain("200 random futures, seed 42");
        result.Error.ShouldContain("Random futures: 200 of 200");
        result.Error.ShouldContain($"Wrote {TestConsole.Prefix}compound-interest.csv (360 rows)");
        result.Error.ShouldContain($"Wrote {TestConsole.Prefix}compound-interest-percentiles.csv (30 rows)");
        result.Line("Final balance");
    }

    [Fact]
    public async Task A_calculation_that_outgrows_decimals_says_so_and_writes_nothing()
    {
        var result = await _console.RunAsync("savings", "10000", "8%", "800");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("The amounts grow too large to calculate: a decimal number stops at about 7.9 × 10^28. Shorten it or lower the rate.");
        result.Out.ShouldBeEmpty();
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_run_that_runs_out_of_memory_says_so_and_writes_nothing()
    {
        _console.CalculationStarting = () => throw new OutOfMemoryException();

        var result = await _console.RunAsync("savings", "10000", "2%..8%", "30", "--runs", "1000");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("Out of memory");
        result.Error.ShouldContain("Nothing was written.");
        result.Out.ShouldBeEmpty();
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_stopped_run_writes_nothing_and_exits_with_130()
    {
        _console.Cancellation = Cancelled;

        var result = await _console.RunAsync("savings", "10000", "2%..8%", "30", "--runs", "100");

        result.ExitCode.ShouldBe(ExitCodes.Stopped);
        result.Error.ShouldContain("Stopped");
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_run_stopped_once_its_calculation_starts_writes_nothing_either()
    {
        using var stop = new CancellationTokenSource();
        _console.Cancellation = stop.Token;
        _console.CalculationStarting = stop.Cancel;

        var result = await _console.RunAsync("loan", "15000", "7.9%", "5");

        result.ExitCode.ShouldBe(ExitCodes.Stopped);
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_folder_that_cannot_be_made_exits_with_3()
    {
        _console.Write("results", "a file where the folder should go");

        var result = await _console.RunAsync("loan", "15000", "7.9%", "5", "-o", "results");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("results");
        _console.Files().ShouldBe(["results"]);
    }

    [Fact]
    public async Task Settings_that_break_a_rule_of_the_engine_exit_with_1_and_name_the_value()
    {
        var years = await _console.RunAsync("savings", "10000", "5%", "0");
        years.ExitCode.ShouldBe(ExitCodes.Settings);
        years.Error.ShouldContain("The years (--years) must be at least 1.");

        var amount = await _console.RunAsync("loan", "0", "7.9%", "5");
        amount.ExitCode.ShouldBe(ExitCodes.Settings);
        amount.Error.ShouldContain("The amount (--amount) must be above 0.");

        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_calculation_past_the_websites_limits_runs()
    {
        var result = await _console.RunAsync("savings", "10000", "1%", "150", "--start-year", "2300", "--no-tables");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Line("Final balance");
    }
}
