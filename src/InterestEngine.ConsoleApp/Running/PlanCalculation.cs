using InterestEngine.Core;
using InterestEngine.Plan;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// The plan's calculation: <see cref="PlanRunner"/>, then its four kinds of file. The plan itself, its accounts and its
/// taxes have a file per path, so a minimum and a maximum twin with ranges; the milestones have one file, with the month
/// of every scenario and with random futures how many of them reach each milestone and when.
/// </summary>
/// <param name="plan">The run.</param>
/// <param name="settings">The plan's settings.</param>
internal sealed class PlanCalculation(RunPlan plan, PlanSettings settings) : Calculation
{
    public override int Figures => PlanReport.Figures.Count;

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

            files.Add(FileKind.Accounts);
            if (ranges)
            {
                files.AddRange([FileKind.AccountsMinimum, FileKind.AccountsMaximum]);
            }

            if (plan.ShowsTaxes)
            {
                files.Add(FileKind.Taxes);
                if (ranges)
                {
                    files.AddRange([FileKind.TaxesMinimum, FileKind.TaxesMaximum]);
                }
            }

            if (settings.Milestones.Count > 0)
            {
                files.Add(FileKind.Milestones);
            }

            if (ranges && settings.Scenarios.IncludeRandomRuns)
            {
                files.Add(FileKind.Percentiles);
            }

            return files;
        }
    }

    public override int PercentileColumns => Files.Contains(FileKind.Percentiles)
        ? Tables.PercentileColumns(Tables.PlanPercentiles().Count, plan.Output.Bands, monthly: true, Inflation)
        : 0;

    /// <summary>Nothing: what verbose says was read already holds the plan's years and taxes.</summary>
    public override IReadOnlyList<string> Describe() => [];

    public override async Task<Calculated> RunAsync(IProgress<FuturesProgress> progress, CancellationToken cancellationToken)
    {
        var options = new RunnerOptions { CheckLimits = false, ProvisionalInterval = Timeout.InfiniteTimeSpan, Bands = plan.Output.Bands };
        var report = await PlanRunner.RunAsync(settings, new ProgressRelay<PlanReport>(progress), options, cancellationToken)
            .ConfigureAwait(false);
        var scenarios = report.Scenarios;
        var kindOf = Kinds(report);
        var tables = new List<TableFile>();
        foreach (var kind in Files)
        {
            tables.Add(new TableFile(kind, kind switch
            {
                FileKind.Expected => (writer, style) => WritePlan(writer, scenarios.Average, style),
                FileKind.Minimum => (writer, style) => WritePlan(writer, scenarios.Minimum!, style),
                FileKind.Maximum => (writer, style) => WritePlan(writer, scenarios.Maximum!, style),
                FileKind.Accounts => (writer, style) => WriteAccounts(writer, scenarios.Average, kindOf, style),
                FileKind.AccountsMinimum => (writer, style) => WriteAccounts(writer, scenarios.Minimum!, kindOf, style),
                FileKind.AccountsMaximum => (writer, style) => WriteAccounts(writer, scenarios.Maximum!, kindOf, style),
                FileKind.Taxes => (writer, style) => WriteTaxes(writer, scenarios.Average, style),
                FileKind.TaxesMinimum => (writer, style) => WriteTaxes(writer, scenarios.Minimum!, style),
                FileKind.TaxesMaximum => (writer, style) => WriteTaxes(writer, scenarios.Maximum!, style),
                FileKind.Milestones => (writer, style) => Tables.WriteMilestones(writer, report, settings.StartYear, plan.Output.Bands, style),
                _ => (writer, style) => Tables.WritePercentiles(
                    writer, scenarios, Tables.PlanPercentiles(), monthly: true, Inflation, settings.StartYear, settings.Currency.ToString(),
                    plan.Output.Bands, style),
            }));
        }

        var futures = scenarios.HasRandomRuns ? Texts.Futures(settings.Scenarios, scenarios.Runs) : null;
        var summary = new SummaryContent(Texts.Plan(settings, plan.ShowsTaxes, plan.TaxName), Texts.Plan(report, settings, plan.ShowsTaxes));
        return new Calculated(tables, summary, scenarios.HasRanges, futures);
    }

    private bool Inflation => !Words.IsNone(settings.Inflation);

    /// <summary>
    /// The kind of each account, as the settings file names it: pot, loan, debt or pension for the plan's accounts, and
    /// mortgage for the mortgages of its homes. A debt is a pot below zero to the plan, so the settings tell it apart.
    /// </summary>
    private static Func<PlanAccount, string> Kinds(PlanReport report)
    {
        var kinds = new Dictionary<PlanAccount, string>(ReferenceEqualityComparer.Instance);
        foreach (var account in report.Settings.Accounts)
        {
            if (report.Mapping.Accounts.TryGetValue(account.Id, out var mapped))
            {
                kinds[mapped] = account switch
                {
                    DebtSetting => "debt",
                    LoanAccountSetting => "loan",
                    PensionAccountSetting => "pension",
                    _ => "pot",
                };
            }
        }

        return account => kinds.TryGetValue(account, out var kind) ? kind : account switch
        {
            MortgageAccount => "mortgage",
            LoanAccount => "loan",
            PensionAccount => "pension",
            _ => "pot",
        };
    }

    /// <summary>The plan's table of a path: a row per month, or per year with <c>--yearly</c>.</summary>
    private int WritePlan(TextWriter writer, IReadOnlyList<PlanPeriodResult> path, CsvStyle style)
    {
        var yearly = plan.Output.Yearly;
        var rows = yearly ? ScenarioReport<PlanPeriodResult>.Yearly(path, Period.Month) : path;
        return Tables.Write(
            writer,
            Tables.Rows(rows),
            Tables.Plan(settings, plan.ShowsTaxes),
            monthly: !yearly,
            parts: false,
            Inflation,
            settings.StartYear,
            style,
            settings.Milestones.Count > 0 ? Tables.Milestones() : null);
    }

    /// <summary>The accounts of a path: a row per account per month, or per year with <c>--yearly</c>.</summary>
    private int WriteAccounts(TextWriter writer, IReadOnlyList<PlanPeriodResult> path, Func<PlanAccount, string> kindOf, CsvStyle style)
    {
        var yearly = plan.Output.Yearly;
        var rows = yearly ? ScenarioReport<PlanPeriodResult>.Yearly(path, Period.Month) : path;
        return Tables.WriteAccounts(writer, rows, kindOf, monthly: !yearly, Inflation, settings.StartYear, style);
    }

    /// <summary>The taxes of a path, a row per year: they're settled once a year.</summary>
    private int WriteTaxes(TextWriter writer, IReadOnlyList<PlanPeriodResult> path, CsvStyle style) =>
        Tables.WriteTaxes(
            writer,
            ScenarioReport<PlanPeriodResult>.Yearly(path, Period.Month),
            partner: settings.Partner is not null,
            Inflation,
            settings.StartYear,
            style);
}
