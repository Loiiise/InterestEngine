using System.Globalization;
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
                    return await RunAsync(SettingsBuilder.Build(run, environment), args, environment).ConfigureAwait(false);
                default:
                    return ExitCodes.Usage;
            }
        }
        catch (UsageException exception)
        {
            Write(environment.Error, exception.Message + "\n");
            return ExitCodes.Usage;
        }
        catch (FilesException exception)
        {
            // A settings file that can't be read or used.
            Write(environment.Error, exception.Message + "\n");
            return ExitCodes.Files;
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

    /// <summary>The runs a command would make, after its refusals, without calculating them.</summary>
    /// <param name="args">The words after the program's name.</param>
    /// <param name="environment">The environment, for this year and files to read.</param>
    /// <exception cref="UsageException">The command can't be used as typed.</exception>
    public static RunSet RunsOf(IReadOnlyList<string> args, ConsoleEnvironment environment) => throw new NotImplementedException();

    /// <summary>Runs an engine: warns before a long run, calculates, writes the tables and prints the summary.</summary>
    private static async Task<int> RunAsync(RunPlan plan, IReadOnlyList<string> args, ConsoleEnvironment environment)
    {
        var started = environment.Time.GetLocalNow();
        var output = plan.Output;
        var status = new Status(environment, output);
        foreach (var warning in plan.Warnings)
        {
            status.Warn(warning);
        }

        var calculation = Calculation.For(plan);
        var settings = plan.Settings;
        var texts = new List<FileKind>();
        if (output.SaveSettings)
        {
            texts.Add(FileKind.Settings);
        }

        if (output.SaveSummary)
        {
            texts.Add(FileKind.Summary);
        }

        RunFiles? files = null;
        if (output.WritesFiles)
        {
            files = new RunFiles(output, environment, [.. output.NoTables ? [] : calculation.Files, .. texts]);
            if (files.FolderIsAFile)
            {
                status.Error($"The folder '{files.FolderShown}' can't be made: a file has that name. Choose another folder with -o.");
                return ExitCodes.Files;
            }
        }

        if (output.Columns is { } choice)
        {
            // -o - writes the expected path's table and no other.
            IReadOnlyList<FileKind> tables = output.ToStandardOutput ? [FileKind.Expected] : calculation.Files;
            foreach (var warning in choice.Warnings([.. tables.SelectMany(calculation.LabelsOf).Distinct()]))
            {
                status.Warn(warning);
            }

            var empty = tables.Where(kind => choice.Kept(calculation.LabelsOf(kind)).Count == 0).ToList();
            if (empty.Count > 0)
            {
                status.Warn(files is null ? choice.NothingToStandardOutput : choice.Empty([.. empty.Select(files.Shown)]));
            }
        }

        if (files is not null)
        {
            foreach (var (path, length) in files.LongPaths)
            {
                status.Warn(
                    $"{path} has a path of {Words.Count(length)} characters: some Windows programs can't open a path of more than " +
                    $"{RunFiles.LongestPath} characters. It's written anyway; a shorter --name or -o folder avoids it.");
            }

            if (!output.NoTables && calculation.Files.Contains(FileKind.Percentiles))
            {
                // The file has the columns the column flags keep; its raw twin has every one.
                var labels = calculation.LabelsOf(FileKind.Percentiles);
                Wide("The percentiles file", output.Columns?.Kept(labels).Count ?? labels.Count);
                if (output.SaveRawOutput)
                {
                    Wide("The raw percentiles file", labels.Count);
                }
            }
        }

        void Wide(string file, int columns)
        {
            if (columns > Tables.SpreadsheetColumns)
            {
                var most = Words.Count(Tables.SpreadsheetColumns);
                status.Warn(
                    $"{file} has {Words.Count(columns)} columns, more than a spreadsheet opens ({most}). It's written in full; Excel " +
                    $"and LibreOffice show the first {most}.");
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

        if (Texts.Read(plan) is { } read)
        {
            status.Step(read);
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
                status.Error(IssueTexts.Of(issue, plan.PlaceOf));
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
        var percentilesFile = files is not null && !output.NoTables && calculation.Files.Contains(FileKind.Percentiles);
        string SummaryOf(IReadOnlyList<string> written) =>
            Summary.Text(calculated.Summary, calculated.Futures, calculated.Scenarios, written, output.Bands, percentilesFile);
        string summary;
        if (output.ToStandardOutput)
        {
            var rows = calculated.Tables[0].Write(environment.Out, style);
            environment.Out.Flush();
            summary = SummaryOf([$"Wrote the expected path to standard output ({Summary.Rows(rows)})."]);
        }
        else if (files is null)
        {
            summary = SummaryOf(["No files written (--no-tables)."]);
        }
        else
        {
            files.Renumber();
            string? listed = null;
            IReadOnlyList<WrittenFile> done;
            try
            {
                done = files.Write(output.NoTables ? [] : calculated.Tables, style, texts, (all, kind) =>
                {
                    if (kind == FileKind.Settings)
                    {
                        return SavedSettings.Json([plan], started);
                    }

                    // The summary in its file is the one on the screen, which lists the summary file too.
                    listed ??= SummaryOf(Summary.Files(all));
                    return SummaryFile(args, started) + listed;
                });
            }
            catch (FilesException exception)
            {
                status.Error(exception.Message);
                return ExitCodes.Files;
            }

            foreach (var file in done)
            {
                status.Step(file.Rows is { } rows ? $"Wrote {file.Path} ({Summary.Rows(rows)})" : $"Wrote {file.Path}");
            }

            summary = listed ?? SummaryOf(Summary.Files(done));
        }

        if (!output.Quiet)
        {
            Write(output.ToStandardOutput ? environment.Error : environment.Out, summary);
        }

        return ExitCodes.Done;
    }

    /// <summary>What the summary file says before the summary: the command, quoted where a shell needs it, and when it started.</summary>
    private static string SummaryFile(IReadOnlyList<string> args, DateTimeOffset started) =>
        $"interestengine {string.Join(' ', args.Select(Words.Quoted))}\n" +
        $"Started {started.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture)}\n" +
        "\n";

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
            case PlanSettings planSettings:
                Add("cash", planSettings.Cash.InterestRate);
                foreach (var account in planSettings.Accounts)
                {
                    Add(account.Name, account switch
                    {
                        PotSetting pot => pot.Return,
                        LoanAccountSetting loan => loan.InterestRate,
                        DebtSetting debt => debt.InterestRate,
                        PensionAccountSetting pensionAccount => pensionAccount.Return,
                        _ => null,
                    });
                }

                var homes = planSettings.Homes.Concat(planSettings.Milestones.OfType<PurchaseSetting>().Select(purchase => purchase.Home));
                foreach (var mortgage in homes.SelectMany(home => home.Mortgages))
                {
                    Add($"{mortgage.Name} after its fixed period", mortgage.FollowUpRate);
                }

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
