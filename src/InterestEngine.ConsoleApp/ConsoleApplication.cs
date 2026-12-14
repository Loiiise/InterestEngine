using System.Globalization;
using System.Text;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// The program: <c>interestengine &lt;engine&gt; &lt;values&gt; [flags]</c> or <c>interestengine from-settings &lt;file&gt;</c>.
/// It reads the command, builds each run's settings from a base, the values and the flags, calculates them through the
/// Runner, writes the tables as CSV files and prints a summary; or it shows help or the version. A command with more
/// than one run lists them first, checks every one before the first calculates, and runs them one after another.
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
                case RunCommand or SettingsCommand:
                    var set = SettingsBuilder.Runs(Parser.Parse(args), environment);
                    return set.Runs.Count == 1
                        ? await RunAsync(set.Runs[0] with { Warnings = [.. set.Warnings, .. set.Runs[0].Warnings] }, args, environment).ConfigureAwait(false)
                        : await RunAllAsync(set, args, environment).ConfigureAwait(false);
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
        catch (SettingsRefusedException exception)
        {
            // Settings of a file that can't run, found before anything runs.
            Write(environment.Error, string.Concat(exception.Lines.Select(line => line + "\n")));
            return ExitCodes.Settings;
        }
    }

    /// <summary>The settings a command would calculate: its base, then its values, then its flags, after its refusals.</summary>
    /// <param name="args">The words after the program's name, starting with the engine.</param>
    /// <param name="environment">The environment, for this year and files to read.</param>
    /// <exception cref="UsageException">The command can't be used as typed.</exception>
    public static IEngineSettings SettingsOf(IReadOnlyList<string> args, ConsoleEnvironment environment) =>
        RunsOf(args, environment).Runs[0].Settings;

    /// <summary>The runs a command would make, after its refusals, without calculating them.</summary>
    /// <param name="args">The words after the program's name.</param>
    /// <param name="environment">The environment, for this year and files to read.</param>
    /// <exception cref="UsageException">The command can't be used as typed.</exception>
    public static RunSet RunsOf(IReadOnlyList<string> args, ConsoleEnvironment environment) =>
        Parser.Parse(args) is var command and (RunCommand or SettingsCommand)
            ? SettingsBuilder.Runs(command, environment)
            : throw new UsageException("This command runs no engine.");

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
        var texts = TextFiles(output);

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

        foreach (var note in FileNotes(calculation, output, files))
        {
            status.Warn(note);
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

        Steps(plan, calculation, status, environment);
        var outcome = await CalculateAsync(plan, calculation, status, environment).ConfigureAwait(false);
        if (outcome.Calculated is not { } calculated)
        {
            var failure = outcome.Failure!;
            if (failure.Stopped)
            {
                status.Error("Stopped: nothing was written.");
            }

            for (var index = 0; index < failure.Lines.Count; index++)
            {
                var last = index == failure.Lines.Count - 1 && failure.NothingWritten;
                status.Error(last ? failure.Lines[index] + " Nothing was written." : failure.Lines[index]);
            }

            return failure.ExitCode;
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

    /// <summary>
    /// Runs every run of a command with more than one: checks them all before the first calculates, lists them, then
    /// calculates and writes each in turn, its summary under its own line; the files and the disclaimer come once at the
    /// end, with the command's summary and settings files. Ctrl+C or an error stops at its run and keeps the runs before it.
    /// </summary>
    private static async Task<int> RunAllAsync(RunSet set, IReadOnlyList<string> args, ConsoleEnvironment environment)
    {
        var started = environment.Time.GetLocalNow();
        var runs = set.Runs;
        var count = runs.Count;
        var output = runs[0].Output;
        var status = new Status(environment, output);
        var calculations = runs.Select(Calculation.For).ToList();

        // Every run is checked before the first one calculates.
        var issues = new List<string>();
        foreach (var plan in runs)
        {
            foreach (var issue in plan.Settings.Check(limits: false, plan.Output.Bands))
            {
                issues.Add($"{Capitalized(plan.Named)}: {IssueTexts.Of(issue, plan.PlaceOf)}");
            }
        }

        if (issues.Count > 0)
        {
            foreach (var issue in issues)
            {
                status.Error(issue);
            }

            status.Error("Nothing was calculated.");
            return ExitCodes.Settings;
        }

        // Every run of the command takes the same number in its minute, so their files stay together.
        var texts = TextFiles(output);
        var commandOutput = output with { Name = set.Name, FolderName = set.Name };
        List<RunFiles?> files = [.. runs.Select((plan, index) => !output.WritesFiles || output.NoTables ? null : new RunFiles(plan.Output, environment, calculations[index].Files, 1))];
        var commandFiles = output.WritesFiles && texts.Count > 0 ? new RunFiles(commandOutput, environment, texts, 1) : null;
        var number = 1;
        while (files.Any(file => file?.Taken(number) == true) || commandFiles?.Taken(number) == true)
        {
            number++;
        }

        files = [.. runs.Select((plan, index) => files[index] is null ? null : new RunFiles(plan.Output, environment, calculations[index].Files, number))];
        commandFiles = commandFiles is null ? null : new RunFiles(commandOutput, environment, texts, number);
        if ((files.FirstOrDefault(file => file is not null) ?? commandFiles) is { FolderIsAFile: true } blocked)
        {
            status.Error($"The folder '{blocked.FolderShown}' can't be made: a file has that name. Choose another folder with -o.");
            return ExitCodes.Files;
        }

        // What every run will write and take, said before the first one starts.
        var notes = new List<string>(set.Warnings);
        if (output.Columns is { } choice)
        {
            var labels = runs.SelectMany((_, index) => calculations[index].Files.SelectMany(calculations[index].LabelsOf)).Distinct().ToList();
            notes.AddRange(choice.Warnings(labels));
            var empty = runs
                .SelectMany((_, index) => calculations[index].Files
                    .Where(kind => choice.Kept(calculations[index].LabelsOf(kind)).Count == 0)
                    .Select(kind => files[index]?.Shown(kind)))
                .OfType<string>()
                .ToList();
            if (empty.Count > 0)
            {
                notes.Add(choice.Empty(empty));
            }
        }

        for (var index = 0; index < count; index++)
        {
            notes.AddRange(FileNotes(calculations[index], runs[index].Output, files[index]).Where(note => !notes.Contains(note)));
        }

        var times = runs.Select(plan => Estimate.Time(plan.Settings, environment.DeviceFactor)).ToList();
        var memories = runs.Select((plan, index) => Estimate.Memory(plan.Settings, calculations[index].Figures)).ToList();
        var total = times.Aggregate(TimeSpan.Zero, (sum, time) => sum + time);
        status.Warn($"{Words.Count(count)} runs, {Words.About(total)} in all: {set.Counted}.");
        foreach (var line in RunList(runs, times))
        {
            status.Warn(line);
        }

        foreach (var note in notes)
        {
            status.Warn(note);
        }

        var largest = memories.Max();
        if (total > RunEstimate.QuickLimit || largest > Estimate.Announced)
        {
            status.Warn($"This takes a while: {Words.Count(count)} runs, {Words.About(total)}, and {Words.Size(largest)} of memory for the largest.");
            if (largest > environment.AvailableMemory)
            {
                status.Warn(
                    $"That's more than this computer has ({Words.Size(environment.AvailableMemory)}), so it will most likely run out: " +
                    "fewer --runs, or fewer years, needs less.");
            }
        }

        status.Warn("Ctrl+C stops it; runs that are done stay written.");

        var shown = new StringBuilder();
        var written = new List<WrittenFile>();
        var style = CsvStyle.Of(output);
        for (var index = 0; index < count; index++)
        {
            var plan = runs[index];
            var calculation = calculations[index];
            var heading = $"Run {Words.Count(index + 1)} of {Words.Count(count)} · " +
                string.Join(" · ", new[] { plan.EngineName, plan.TaxSettingName, plan.InflationSettingName }.OfType<string>());
            var runStatus = new Status(environment, plan.Output);
            runStatus.Step(heading);
            Steps(plan, calculation, runStatus, environment);
            var outcome = environment.Cancellation.IsCancellationRequested
                ? new Outcome(null, new Failure(ExitCodes.Stopped, [], Stopped: true))
                : await CalculateAsync(plan, calculation, runStatus, environment).ConfigureAwait(false);
            if (outcome.Calculated is not { } calculated)
            {
                var failure = outcome.Failure!;
                foreach (var line in failure.Lines)
                {
                    runStatus.Error($"{Capitalized(plan.Named)}: {line}");
                }

                runStatus.Error(StoppedAt(index + 1, count, output.WritesFiles && !output.NoTables, failure.Stopped));
                return failure.ExitCode;
            }

            runStatus.Clear();
            var percentilesFile = files[index] is not null && calculation.Files.Contains(FileKind.Percentiles);
            if (files[index] is { } runFiles)
            {
                try
                {
                    var done = runFiles.Write(calculated.Tables, style, [], (_, _) => "");
                    foreach (var file in done)
                    {
                        runStatus.Step(file.Rows is { } rows ? $"Wrote {file.Path} ({Summary.Rows(rows)})" : $"Wrote {file.Path}");
                    }

                    written.AddRange(done);
                }
                catch (FilesException exception)
                {
                    runStatus.Error(exception.Message);
                    runStatus.Error(StoppedAt(index + 1, count, written: true, during: false));
                    return ExitCodes.Files;
                }
            }

            var block = heading + "\n" +
                Summary.Text(calculated.Summary, calculated.Futures, calculated.Scenarios, [], plan.Output.Bands, percentilesFile, ending: false);
            shown.Append(block);
            if (!output.Quiet)
            {
                Write(environment.Out, block);
            }
        }

        var all = new List<WrittenFile>(written);
        if (commandFiles is not null)
        {
            all.AddRange(texts.Select(kind => new WrittenFile(commandFiles.Shown(kind), Calculation.Description(kind), null)));
        }

        var ending = Summary.Ending(all.Count == 0 ? ["No files written (--no-tables)."] : Summary.Files(all));
        shown.Append(ending);
        if (commandFiles is not null)
        {
            try
            {
                var done = commandFiles.Write([], style, texts, (_, kind) =>
                    kind == FileKind.Settings ? SavedSettings.Json(runs, started) : SummaryFile(args, started) + shown);
                foreach (var file in done)
                {
                    status.Step($"Wrote {file.Path}");
                }
            }
            catch (FilesException exception)
            {
                status.Error(exception.Message);
                return ExitCodes.Files;
            }
        }

        if (!output.Quiet)
        {
            Write(environment.Out, ending);
        }

        return ExitCodes.Done;
    }

    /// <summary>The runs as the list before them has them: number, engine, tax setting, inflation setting and time.</summary>
    private static IEnumerable<string> RunList(IReadOnlyList<RunPlan> runs, IReadOnlyList<TimeSpan> times)
    {
        var numbers = Words.Count(runs.Count).Length + 2;
        var engines = runs.Max(plan => (plan.EngineName ?? "").Length);
        var taxes = runs.Max(plan => (plan.TaxSettingName ?? "").Length);
        var inflations = runs.Max(plan => (plan.InflationSettingName ?? "").Length);
        for (var index = 0; index < runs.Count; index++)
        {
            var plan = runs[index];
            var line = new StringBuilder();
            line.Append(Words.Count(index + 1).PadLeft(numbers)).Append("  ").Append((plan.EngineName ?? "").PadRight(engines));
            if (taxes > 0)
            {
                line.Append("   ").Append((plan.TaxSettingName ?? "").PadRight(taxes));
            }

            line.Append("   ").Append((plan.InflationSettingName ?? "").PadRight(inflations));
            line.Append("   ").Append(Words.About(times[index]));
            yield return line.ToString();
        }
    }

    /// <summary>
    /// Where a command with more than one run stopped, and which runs were written: Stopped during run 2 of 3: run 1 was
    /// written, runs 2 and 3 weren't.
    /// </summary>
    private static string StoppedAt(int number, int count, bool written, bool during)
    {
        var where = $"Stopped {(during ? "during" : "at")} run {Words.Count(number)} of {Words.Count(count)}";
        if (!written)
        {
            return number == 1 ? $"{where}." : $"{where}: {Range(1, number - 1)} {(number == 2 ? "was" : "were")} done.";
        }

        if (number == 1)
        {
            return $"{where}: nothing was written.";
        }

        return $"{where}: {Range(1, number - 1)} {(number == 2 ? "was" : "were")} written, {Range(number, count)} " +
            $"{(number == count ? "wasn't" : "weren't")}.";

        static string Range(int first, int last) =>
            first == last ? $"run {Words.Count(first)}"
            : last == first + 1 ? $"runs {Words.Count(first)} and {Words.Count(last)}"
            : $"runs {Words.Count(first)} to {Words.Count(last)}";
    }

    /// <summary>A text with its first letter a capital: run 2 (Loan) as Run 2 (Loan).</summary>
    private static string Capitalized(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>The text files a run or a command writes besides the tables: the settings that ran and the summary.</summary>
    private static List<FileKind> TextFiles(OutputOptions output)
    {
        var texts = new List<FileKind>();
        if (output.SaveSettings)
        {
            texts.Add(FileKind.Settings);
        }

        if (output.SaveSummary)
        {
            texts.Add(FileKind.Summary);
        }

        return texts;
    }

    /// <summary>What a run's files are warned about before it starts: a path too long for some programs, a table too wide.</summary>
    private static List<string> FileNotes(Calculation calculation, OutputOptions output, RunFiles? files)
    {
        var notes = new List<string>();
        if (files is null)
        {
            return notes;
        }

        foreach (var (path, length) in files.LongPaths)
        {
            notes.Add(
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

        return notes;

        void Wide(string file, int columns)
        {
            if (columns > Tables.SpreadsheetColumns)
            {
                var most = Words.Count(Tables.SpreadsheetColumns);
                notes.Add(
                    $"{file} has {Words.Count(columns)} columns, more than a spreadsheet opens ({most}). It's written in full; Excel " +
                    $"and LibreOffice show the first {most}.");
            }
        }
    }

    /// <summary>The steps of <c>--verbose</c> before a run calculates: what was read, the settings in words and the scenarios.</summary>
    private static void Steps(RunPlan plan, Calculation calculation, Status status, ConsoleEnvironment environment)
    {
        var settings = plan.Settings;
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
        var futures = Estimate.Futures(settings);
        if (futures > 0)
        {
            var time = Estimate.Time(settings, environment.DeviceFactor);
            status.Step($"{Texts.Futures(settings.Scenarios, (int)futures).TrimEnd('.')}: {Words.About(time)}");
        }
    }

    /// <summary>How a calculation ended: its result, or why it has none.</summary>
    private sealed record Outcome(Calculated? Calculated, Failure? Failure);

    /// <summary>
    /// Why a calculation has no result: stopped with Ctrl+C, or the lines of the error, the last of which a run alone ends
    /// with "Nothing was written." when <see cref="NothingWritten"/> says so.
    /// </summary>
    private sealed record Failure(int ExitCode, IReadOnlyList<string> Lines, bool Stopped = false, bool NothingWritten = false);

    /// <summary>Calculates a run through the Runner, turning what stops it into the words of its error.</summary>
    private static async Task<Outcome> CalculateAsync(RunPlan plan, Calculation calculation, Status status, ConsoleEnvironment environment)
    {
        var settings = plan.Settings;
        var futures = Estimate.Futures(settings);
        try
        {
            environment.CalculationStarting?.Invoke();
            return new Outcome(await calculation.RunAsync(status, environment.Cancellation).ConfigureAwait(false), null);
        }
        catch (OperationCanceledException)
        {
            return new Outcome(null, new Failure(ExitCodes.Stopped, [], Stopped: true));
        }
        catch (InvalidSettingsException exception)
        {
            return new Outcome(null, new Failure(ExitCodes.Settings, [.. exception.Issues.Select(issue => IssueTexts.Of(issue, plan.PlaceOf))]));
        }
        catch (OverflowException)
        {
            // The Runner calculates the minimum, maximum and expected scenario first, then the random futures.
            var where = !settings.HasRanges() ? ""
                : status.FuturesStarted ? $" It happened in random future {Words.Count(status.FuturesDone + 1)} of {Words.Count(futures)}."
                : " It happened in the scenarios (minimum, maximum and expected), before any random future.";
            return new Outcome(null, new Failure(
                ExitCodes.Settings,
                ["The amounts grow too large to calculate: a decimal number stops at about 7.9 × 10^28. Shorten it or lower the rate." + where],
                NothingWritten: true));
        }
        catch (OutOfMemoryException)
        {
            var available = Words.Size(environment.AvailableMemory);
            var memory = Estimate.Memory(settings, calculation.Figures);
            return new Outcome(null, new Failure(
                ExitCodes.Settings,
                [futures == 0
                    ? $"Out of memory while calculating: it needs about {Words.Size(memory)}, and this computer has {available}. Fewer years needs less."
                    : status.FuturesStarted
                        ? $"Out of memory after {Words.Count(status.FuturesDone)} of {Words.Count(futures)} random futures: they need about " +
                          $"{Words.Size(memory)}, and this computer has {available}. Fewer --runs, or fewer years, needs less."
                        : $"Out of memory while preparing the random futures: they need about {Words.Size(memory)}, and this computer has " +
                          $"{available}. Fewer --runs, or fewer years, needs less."],
                NothingWritten: true));
        }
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
