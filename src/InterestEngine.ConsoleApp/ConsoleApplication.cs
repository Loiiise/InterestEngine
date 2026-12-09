using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// The program: <c>interestengine &lt;engine&gt; &lt;values&gt; [flags]</c>. It reads the command, builds the engine's
/// settings from a base, the values and the flags, calculates them through the Runner, writes the tables as CSV files and
/// prints a summary; or it shows help or the version.
/// </summary>
internal static class ConsoleApplication
{
    /// <summary>Runs a command and returns the exit code (<see cref="ExitCodes"/>).</summary>
    /// <param name="args">The words after the program's name.</param>
    /// <param name="environment">The console, the folder, the clock and Ctrl+C.</param>
    public static async Task<int> RunAsync(IReadOnlyList<string> args, ConsoleEnvironment environment)
    {
        try
        {
            switch (Parser.Parse(args))
            {
                case HelpCommand help:
                    Write(environment.Out, Help.For(help.Words));
                    return ExitCodes.Done;
                case VersionCommand:
                    Write(environment.Out, $"interestengine {Help.Version}\n");
                    return ExitCodes.Done;
                case RunCommand run:
                    return await RunAsync(SettingsBuilder.Build(run, environment), environment).ConfigureAwait(false);
                default:
                    return ExitCodes.Usage;
            }
        }
        catch (UsageException exception)
        {
            Write(environment.Error, exception.Message + "\n");
            return ExitCodes.Usage;
        }
    }

    /// <summary>The settings a command would calculate: its base, then its values, then its flags, after its refusals.</summary>
    /// <param name="args">The words after the program's name, starting with the engine.</param>
    /// <param name="environment">The environment, for this year and files to read.</param>
    /// <exception cref="UsageException">The command can't be used as typed.</exception>
    public static IEngineSettings SettingsOf(IReadOnlyList<string> args, ConsoleEnvironment environment) =>
        Parser.Parse(args) is RunCommand run
            ? SettingsBuilder.Build(run, environment).Settings
            : throw new UsageException("This command runs no engine.");

    /// <summary>Runs an engine: warns before a long run, calculates, writes the tables and prints the summary.</summary>
    private static async Task<int> RunAsync(RunPlan plan, ConsoleEnvironment environment)
    {
        var output = plan.Output;
        var status = new Status(environment, output);
        var calculation = Calculation.For(plan);
        var settings = plan.Settings;

        RunFiles? files = null;
        if (!output.ToStandardOutput && !output.NoTables)
        {
            files = new RunFiles(output, environment, calculation.Files);
            if (files.FolderIsAFile)
            {
                status.Error($"The folder '{files.FolderShown}' can't be made: a file has that name. Choose another folder with -o.");
                return ExitCodes.Files;
            }

            foreach (var (path, length) in files.LongPaths)
            {
                status.Warn(
                    $"{path} has a path of {Words.Count(length)} characters: some Windows programs can't open a path of more than " +
                    $"{RunFiles.LongestPath} characters. It's written anyway; a shorter --name or -o folder avoids it.");
            }
        }

        var futures = Estimate.Futures(settings);
        var memory = Estimate.Memory(settings, calculation.Figures);
        var time = Estimate.Time(settings, environment.DeviceFactor);
        var what = futures > 0
            ? $"{Words.Count(futures)} random {(futures == 1 ? "future" : "futures")} over {Estimate.Span(settings)}"
            : $"a calculation over {Estimate.Span(settings)}";
        if (time > RunEstimate.QuickLimit || memory > Estimate.Announced)
        {
            status.Warn($"This takes a while: {what}, {Words.About(time)}, and {Words.Size(memory)} of memory.");
            if (memory > environment.AvailableMemory)
            {
                status.Warn(
                    $"That's more than this computer has ({Words.Size(environment.AvailableMemory)}), so it will most likely run out: " +
                    $"{(futures > 0 ? "fewer --runs" : "fewer years")} needs less.");
            }

            status.Warn("Ctrl+C stops it.");
        }

        foreach (var line in calculation.Describe())
        {
            status.Step(line);
        }

        status.Step(settings.HasRanges()
            ? $"Scenarios: expected, minimum and maximum ({Ranges(settings)})"
            : "Scenarios: one path, as every rate is fixed");
        if (futures > 0)
        {
            status.Step($"{Texts.Futures(settings.Scenarios, (int)futures).TrimEnd('.')}: {Words.About(time)}");
        }

        Calculated calculated;
        try
        {
            environment.CalculationStarting?.Invoke();
            calculated = await calculation.RunAsync(status, environment.Cancellation).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            status.Error("Stopped: nothing was written.");
            return ExitCodes.Stopped;
        }
        catch (InvalidSettingsException exception)
        {
            foreach (var issue in exception.Issues)
            {
                status.Error(IssueTexts.Of(issue));
            }

            return ExitCodes.Settings;
        }
        catch (OverflowException)
        {
            // The Runner calculates the minimum, maximum and expected scenario first, then the random futures.
            var where = !settings.HasRanges() ? ""
                : status.FuturesStarted ? $" It happened in random future {Words.Count(status.FuturesDone + 1)} of {Words.Count(futures)}."
                : " It happened in the scenarios (minimum, maximum and expected), before any random future.";
            status.Error(
                "The amounts grow too large to calculate: a decimal number stops at about 7.9 × 10^28. Shorten it or lower the rate." +
                where + " Nothing was written.");
            return ExitCodes.Settings;
        }
        catch (OutOfMemoryException)
        {
            var available = Words.Size(environment.AvailableMemory);
            status.Error(
                (futures == 0
                    ? $"Out of memory while calculating: it needs about {Words.Size(memory)}, and this computer has {available}. Fewer years needs less."
                    : status.FuturesStarted
                        ? $"Out of memory after {Words.Count(status.FuturesDone)} of {Words.Count(futures)} random futures: they need about " +
                          $"{Words.Size(memory)}, and this computer has {available}. Fewer --runs, or fewer years, needs less."
                        : $"Out of memory while preparing the random futures: they need about {Words.Size(memory)}, and this computer has " +
                          $"{available}. Fewer --runs, or fewer years, needs less.") +
                " Nothing was written.");
            return ExitCodes.Settings;
        }

        status.Clear();
        var style = CsvStyle.Of(output);
        IReadOnlyList<string> written;
        if (output.ToStandardOutput)
        {
            var rows = calculated.Tables[0].Write(environment.Out, style);
            environment.Out.Flush();
            written = [$"Wrote the expected path to standard output ({Summary.Rows(rows)})."];
        }
        else if (files is null)
        {
            written = ["No files written (--no-tables)."];
        }
        else
        {
            files.Renumber();
            IReadOnlyList<WrittenFile> done;
            try
            {
                done = files.Write(calculated.Tables, style);
            }
            catch (FilesException exception)
            {
                status.Error(exception.Message);
                return ExitCodes.Files;
            }

            foreach (var file in done)
            {
                status.Step($"Wrote {file.Path} ({Summary.Rows(file.Rows)})");
            }

            written = Summary.Files(done);
        }

        if (!output.Quiet)
        {
            Summary.Write(
                output.ToStandardOutput ? environment.Error : environment.Out,
                calculated.Summary,
                calculated.Futures,
                calculated.Scenarios,
                written);
        }

        return ExitCodes.Done;
    }

    /// <summary>The rates given as a range, for the line about the scenarios.</summary>
    private static string Ranges(IEngineSettings settings)
    {
        var ranges = new List<string>();
        void Add(string name, RateSetting? rate)
        {
            if (rate is { IsFixed: false })
            {
                ranges.Add($"{name} {Words.Rate(rate)}");
            }
        }

        switch (settings)
        {
            case CompoundInterestSettings savings:
                Add("return", savings.Return);
                break;
            case LoanSettings loan:
                Add("rate", loan.InterestRate);
                break;
            case MortgageSettings mortgage:
                Add("follow-up rate", mortgage.FollowUpRate);
                break;
            case PensionSettings pension:
                Add("return", pension.Return);
                break;
        }

        Add("inflation", settings.Inflation);
        return string.Join(", ", ranges);
    }

    private static void Write(TextWriter writer, string text)
    {
        writer.Write(text);
        writer.Flush();
    }
}
