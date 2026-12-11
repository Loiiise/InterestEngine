using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Pension;
using InterestEngine.Plan;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>The files a run can write, in the order the summary lists them.</summary>
internal enum FileKind
{
    /// <summary>The expected path: every range at its midpoint.</summary>
    Expected,

    /// <summary>The minimum scenario.</summary>
    Minimum,

    /// <summary>The maximum scenario.</summary>
    Maximum,

    /// <summary>The mortgage's loan parts of the expected path.</summary>
    Parts,

    /// <summary>The mortgage's loan parts of the minimum scenario.</summary>
    PartsMinimum,

    /// <summary>The mortgage's loan parts of the maximum scenario.</summary>
    PartsMaximum,

    /// <summary>The plan's accounts of the expected path.</summary>
    Accounts,

    /// <summary>The plan's accounts of the minimum scenario.</summary>
    AccountsMinimum,

    /// <summary>The plan's accounts of the maximum scenario.</summary>
    AccountsMaximum,

    /// <summary>The plan's taxes of the expected path, a row per year.</summary>
    Taxes,

    /// <summary>The plan's taxes of the minimum scenario.</summary>
    TaxesMinimum,

    /// <summary>The plan's taxes of the maximum scenario.</summary>
    TaxesMaximum,

    /// <summary>The plan's milestones, a row each.</summary>
    Milestones,

    /// <summary>The percentiles of the random futures.</summary>
    Percentiles,

    /// <summary>The settings that ran, as a website settings file (<c>--save-settings</c>).</summary>
    Settings,

    /// <summary>The summary, with the command and when it started (<c>--save-summary</c>).</summary>
    Summary,
}

/// <summary>How far the random futures are.</summary>
internal sealed record FuturesProgress(int Done, int Total, TimeSpan Elapsed, TimeSpan? Remaining);

/// <summary>A table a run writes: which file, and how to write it, returning its rows.</summary>
internal sealed record TableFile(FileKind Kind, Func<TextWriter, CsvStyle, int> Write);

/// <summary>A finished calculation: its tables and what the summary says.</summary>
internal sealed record Calculated(IReadOnlyList<TableFile> Tables, SummaryContent Summary, bool Scenarios, string? Futures);

/// <summary>A run's calculation, whatever the engine: what it will write, and the calculation itself through the Runner.</summary>
internal abstract class Calculation
{
    /// <summary>The figures each random future keeps, for the memory it needs.</summary>
    public abstract int Figures { get; }

    /// <summary>The files the run will write, known before it calculates.</summary>
    public abstract IReadOnlyList<FileKind> Files { get; }

    /// <summary>
    /// The labels on the first line of a table the run writes, known before it calculates: what the column flags are
    /// checked against, and what a table's width is counted from.
    /// </summary>
    /// <param name="kind">One of <see cref="Files"/>.</param>
    public abstract IReadOnlyList<string> LabelsOf(FileKind kind);

    /// <summary>The settings in words, as the summary starts.</summary>
    public abstract IReadOnlyList<string> Describe();

    /// <summary>Calculates through the Runner, with the limits against typing errors off.</summary>
    public abstract Task<Calculated> RunAsync(IProgress<FuturesProgress> progress, CancellationToken cancellationToken);

    /// <summary>A file's suffix after the run's name.</summary>
    public static string Suffix(FileKind kind) => kind switch
    {
        FileKind.Expected => "",
        FileKind.Minimum => "-minimum",
        FileKind.Maximum => "-maximum",
        FileKind.Parts => "-parts",
        FileKind.PartsMinimum => "-parts-minimum",
        FileKind.PartsMaximum => "-parts-maximum",
        FileKind.Accounts => "-accounts",
        FileKind.AccountsMinimum => "-accounts-minimum",
        FileKind.AccountsMaximum => "-accounts-maximum",
        FileKind.Taxes => "-taxes",
        FileKind.TaxesMinimum => "-taxes-minimum",
        FileKind.TaxesMaximum => "-taxes-maximum",
        FileKind.Milestones => "-milestones",
        FileKind.Settings => "-settings",
        FileKind.Summary => "-summary",
        _ => "-percentiles",
    };

    /// <summary>Whether a file is a table, written as CSV: every file but the settings and the summary.</summary>
    public static bool IsTable(FileKind kind) => kind is not (FileKind.Settings or FileKind.Summary);

    /// <summary>The extension of a file: .json for the settings, .txt for the summary, .csv for every table.</summary>
    public static string Extension(FileKind kind) => kind switch
    {
        FileKind.Settings => ".json",
        FileKind.Summary => ".txt",
        _ => ".csv",
    };

    /// <summary>What a file holds, for the summary.</summary>
    public static string Description(FileKind kind) => kind switch
    {
        FileKind.Expected => "the expected path",
        FileKind.Minimum => "the minimum scenario",
        FileKind.Maximum => "the maximum scenario",
        FileKind.Parts => "the loan parts of the expected path",
        FileKind.PartsMinimum => "the loan parts of the minimum scenario",
        FileKind.PartsMaximum => "the loan parts of the maximum scenario",
        FileKind.Accounts => "the accounts of the expected path",
        FileKind.AccountsMinimum => "the accounts of the minimum scenario",
        FileKind.AccountsMaximum => "the accounts of the maximum scenario",
        FileKind.Taxes => "the taxes of the expected path",
        FileKind.TaxesMinimum => "the taxes of the minimum scenario",
        FileKind.TaxesMaximum => "the taxes of the maximum scenario",
        FileKind.Milestones => "the milestones",
        FileKind.Settings => "the settings that ran",
        FileKind.Summary => "this summary",
        _ => "the futures' percentiles",
    };

    /// <summary>The calculation of a run.</summary>
    public static Calculation For(RunPlan plan) => plan.Settings switch
    {
        CompoundInterestSettings settings => Savings(plan, settings),
        LoanSettings settings => Loan(plan, settings),
        MortgageSettings settings => Mortgage(plan, settings),
        PensionSettings settings => Pension(plan, settings),
        PlanSettings settings => new PlanCalculation(plan, settings),
        _ => throw new ArgumentException("These settings have no calculation of the console app.", nameof(plan)),
    };

    private static EngineCalculation<CompoundInterestSettings, CompoundInterestPeriodResult, CompoundInterestReport> Savings(
        RunPlan plan, CompoundInterestSettings settings) =>
        new(plan, settings, CompoundInterestReport.Figures.Count, CompoundInterestRunner.RunAsync, report => report.Scenarios)
        {
            Period = settings.Period,
            Columns = Tables.Savings(settings),
            Percentiles = Tables.SavingsPercentiles(),
            Words = () => Texts.Savings(settings, plan.TaxName),
            Headlines = report => Texts.Savings(report, settings),
        };

    private static EngineCalculation<LoanSettings, LoanPeriodResult, LoanReport> Loan(RunPlan plan, LoanSettings settings) =>
        new(plan, settings, LoanReport.Figures.Count, LoanRunner.RunAsync, report => report.Scenarios)
        {
            Period = settings.Period,
            Columns = Tables.Loan(),
            Percentiles = Tables.LoanPercentiles(),
            Words = () => Texts.Loan(settings),
            Headlines = report => Texts.Loan(report, settings),
        };

    private static EngineCalculation<MortgageSettings, MortgagePeriodResult, MortgageReport> Mortgage(RunPlan plan, MortgageSettings settings) =>
        new(plan, settings, MortgageReport.Figures.Count, MortgageRunner.RunAsync, report => report.Scenarios)
        {
            Period = Period.Month,
            Columns = Tables.Mortgage(settings),
            Percentiles = Tables.MortgagePercentiles(settings),
            HasParts = settings.AdditionalParts.Count > 0,
            Words = () => Texts.Mortgage(settings, plan.TaxName),
            Headlines = report => Texts.Mortgage(report, settings),
        };

    private static EngineCalculation<PensionSettings, PensionPeriodResult, PensionReport> Pension(RunPlan plan, PensionSettings settings) =>
        new(plan, settings, PensionReport.Figures.Count, PensionRunner.RunAsync, report => report.Scenarios)
        {
            Period = Period.Year,
            Columns = Tables.Pension(settings),
            Percentiles = Tables.PensionPercentiles(settings),
            Words = () => Texts.Pension(settings, plan.TaxName),
            Headlines = report => Texts.Pension(report, settings),
        };
}

/// <summary>The calculation of one engine through its runner, and the tables of its report.</summary>
internal sealed class EngineCalculation<TSettings, TResult, TReport>(
    RunPlan plan,
    TSettings settings,
    int figures,
    Func<TSettings, IProgress<RunProgress<TReport>>?, RunnerOptions?, CancellationToken, Task<TReport>> run,
    Func<TReport, ScenarioReport<TResult>> scenariosOf) : Calculation
    where TSettings : class, IEngineSettings
    where TResult : PeriodResult
    where TReport : class
{
    /// <summary>The period of the engine's results.</summary>
    public required Period Period { get; init; }

    /// <summary>The money columns of its tables.</summary>
    public required IReadOnlyList<MoneyColumn<TResult>> Columns { get; init; }

    /// <summary>The figures of its percentiles file.</summary>
    public required IReadOnlyList<PercentileColumn<TResult>> Percentiles { get; init; }

    /// <summary>Whether it writes a mortgage's loan parts.</summary>
    public bool HasParts { get; init; }

    /// <summary>The settings in words.</summary>
    public required Func<IReadOnlyList<string>> Words { get; init; }

    /// <summary>The report's headline values.</summary>
    public required Func<TReport, IReadOnlyList<SummaryRow>> Headlines { get; init; }

    public override int Figures => figures;

    public override IReadOnlyList<FileKind> Files
    {
        get
        {
            var ranges = settings.HasRanges();
            var files = new List<FileKind> { FileKind.Expected };
            if (ranges)
            {
                files.AddRange([FileKind.Minimum, FileKind.Maximum]);
            }

            if (HasParts)
            {
                files.Add(FileKind.Parts);
                if (ranges)
                {
                    files.AddRange([FileKind.PartsMinimum, FileKind.PartsMaximum]);
                }
            }

            if (ranges && settings.Scenarios.IncludeRandomRuns)
            {
                files.Add(FileKind.Percentiles);
            }

            return files;
        }
    }

    public override IReadOnlyList<string> LabelsOf(FileKind kind) => kind switch
    {
        FileKind.Expected or FileKind.Minimum or FileKind.Maximum =>
            Tables.Labels(Columns, monthly: Period == Period.Month && !plan.Output.Yearly, parts: false, Inflation),
        FileKind.Parts or FileKind.PartsMinimum or FileKind.PartsMaximum =>
            Tables.Labels(Tables.Loan(), monthly: !plan.Output.Yearly, parts: true, Inflation),
        _ => Tables.PercentileLabels(Percentiles.Select(figure => figure.Label), Period == Period.Month, Inflation, plan.Output.Bands),
    };

    public override IReadOnlyList<string> Describe() => Words();

    public override async Task<Calculated> RunAsync(IProgress<FuturesProgress> progress, CancellationToken cancellationToken)
    {
        var options = new RunnerOptions { CheckLimits = false, ProvisionalInterval = Timeout.InfiniteTimeSpan, Bands = plan.Output.Bands };
        var report = await run(settings, new ProgressRelay<TReport>(progress), options, cancellationToken).ConfigureAwait(false);
        var scenarios = scenariosOf(report);
        var tables = new List<TableFile>();
        foreach (var kind in Files)
        {
            tables.Add(new TableFile(kind, kind switch
            {
                FileKind.Expected => (writer, style) => Write(writer, scenarios.Average, style),
                FileKind.Minimum => (writer, style) => Write(writer, scenarios.Minimum!, style),
                FileKind.Maximum => (writer, style) => Write(writer, scenarios.Maximum!, style),
                FileKind.Parts => (writer, style) => WriteParts(writer, scenarios.Average, style),
                FileKind.PartsMinimum => (writer, style) => WriteParts(writer, scenarios.Minimum!, style),
                FileKind.PartsMaximum => (writer, style) => WriteParts(writer, scenarios.Maximum!, style),
                _ => (writer, style) => Tables.WritePercentiles(
                    writer, scenarios, Percentiles, Period == Period.Month, Inflation, settings.StartYear, settings.Currency.ToString(),
                    plan.Output.Bands, style),
            }));
        }

        string? futures = null;
        if (scenarios.HasRandomRuns)
        {
            futures = Texts.Futures(settings.Scenarios, scenarios.Runs);
        }

        return new Calculated(tables, new SummaryContent(Words(), Headlines(report)), scenarios.HasRanges, futures);
    }

    /// <summary>Whether the tables have the columns in today's money: with any inflation.</summary>
    private bool Inflation => !ConsoleApp.Words.IsNone(settings.Inflation);

    private int Write(TextWriter writer, IReadOnlyList<TResult> path, CsvStyle style)
    {
        var yearly = plan.Output.Yearly && Period == Period.Month;
        var rows = yearly ? ScenarioReport<TResult>.Yearly(path, Period.Month) : path;
        return Tables.Write(writer, Tables.Rows(rows), Columns, monthly: Period == Period.Month && !yearly, parts: false, Inflation, settings.StartYear, style);
    }

    private int WriteParts(TextWriter writer, IReadOnlyList<TResult> path, CsvStyle style)
    {
        var months = path.Cast<MortgagePeriodResult>().ToList();
        var yearly = plan.Output.Yearly;
        IEnumerable<TableRow<LoanPeriodResult>> rows = yearly ? YearlyParts(months) : Tables.PartRows(months);
        return Tables.Write(writer, rows, Tables.Loan(), monthly: !yearly, parts: true, Inflation, settings.StartYear, style);
    }

    /// <summary>The loan parts added up per year, each part on its own.</summary>
    private static IEnumerable<TableRow<LoanPeriodResult>> YearlyParts(List<MortgagePeriodResult> months)
    {
        var year = 0;
        foreach (var chunk in months.Chunk(12))
        {
            year++;
            var parts = chunk[0].Parts.Count;
            for (var part = 0; part < parts; part++)
            {
                var index = part;
                yield return new TableRow<LoanPeriodResult>(year, part + 1, chunk.Select(month => month.Parts[index]).Summarize());
            }
        }
    }
}

/// <summary>Passes the Runner's progress of the random futures on to the screen.</summary>
internal sealed class ProgressRelay<TReport>(IProgress<FuturesProgress> progress) : IProgress<RunProgress<TReport>>
    where TReport : class
{
    public void Report(RunProgress<TReport> value) =>
        progress.Report(new FuturesProgress(value.RunsDone, value.TotalRuns, value.Elapsed, value.Remaining));
}
