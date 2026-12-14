using System.Globalization;
using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Runner;
using InterestEngine.Tax;

namespace InterestEngine.ConsoleApp;

/// <summary>Where and how a run writes: the flags about files and the screen.</summary>
internal sealed record OutputOptions
{
    /// <summary>The folder as typed with <c>-o</c>; empty for the current folder.</summary>
    public string Folder { get; init; } = "";

    /// <summary>Whether <c>-o -</c> writes the expected table to standard output instead of files.</summary>
    public bool ToStandardOutput { get; init; }

    /// <summary>The run's name in its file names; the engine's unless <c>--name</c> says otherwise.</summary>
    public required string Name { get; init; }

    /// <summary>Whether the files go in a folder of their own (<c>--run-folder</c>).</summary>
    public bool RunFolder { get; init; }

    /// <summary>
    /// The name of that folder after the prefix: the command's name, which every run of a command with more than one
    /// shares; <see langword="null"/> for <see cref="Name"/>.
    /// </summary>
    public string? FolderName { get; init; }

    /// <summary>Whether the names leave out the stamp (<c>--no-prefix</c>).</summary>
    public bool NoPrefix { get; init; }

    /// <summary>Whether no tables are written (<c>--no-tables</c>).</summary>
    public bool NoTables { get; init; }

    /// <summary>What separates the fields.</summary>
    public char Separator { get; init; } = ';';

    /// <summary>The decimal mark.</summary>
    public char DecimalMark { get; init; } = '.';

    /// <summary>Whether monthly rows are added up per year (<c>--yearly</c>).</summary>
    public bool Yearly { get; init; }

    /// <summary>Whether every digit is written (<c>--exact</c>).</summary>
    public bool Exact { get; init; }

    /// <summary>
    /// The columns the tables keep (<c>--columns</c> or <c>--drop-columns</c>); <see langword="null"/> for every column.
    /// </summary>
    public ColumnChoice? Columns { get; init; }

    /// <summary>Whether every table is written whole as well, in a file with <c>_raw</c> before its extension (<c>--save-raw-output</c>).</summary>
    public bool SaveRawOutput { get; init; }

    /// <summary>Whether every step gets its own line with the time (<c>--verbose</c>).</summary>
    public bool Verbose { get; init; }

    /// <summary>Whether nothing but errors is shown (<c>--quiet</c>).</summary>
    public bool Quiet { get; init; }

    /// <summary>Whether a website settings file of what ran is written too (<c>--save-settings</c>).</summary>
    public bool SaveSettings { get; init; }

    /// <summary>Whether the summary is written to a file too (<c>--save-summary</c>).</summary>
    public bool SaveSummary { get; init; }

    /// <summary>Whether any file is written: tables, or a settings or summary file.</summary>
    public bool WritesFiles => !ToStandardOutput && (!NoTables || SaveSettings || SaveSummary);

    /// <summary>Whether the debt is written below zero (<c>--negative-debt</c>).</summary>
    public bool NegativeDebt { get; init; }

    /// <summary>
    /// The bands of the random futures the files and the summary have (<c>--bands</c>), from the narrowest to the widest:
    /// the standard ones, 50% and 80%, unless asked otherwise.
    /// </summary>
    public IReadOnlyList<Band> Bands { get; init; } = Band.Standard;
}

/// <summary>What a run calculates and how it writes it.</summary>
/// <param name="Engine">The engine.</param>
/// <param name="Settings">The settings to calculate.</param>
/// <param name="Output">Where and how it writes.</param>
/// <param name="Tax">The country and year of the tax rules <c>--tax</c> picked; <see langword="null"/> without it.</param>
/// <param name="Example">Whether it started from the website's example.</param>
internal sealed record RunPlan(EngineInfo Engine, IEngineSettings Settings, OutputOptions Output, TaxPick? Tax, bool Example)
{
    /// <summary>The settings file it started from; <see langword="null"/> for the plain base and the example.</summary>
    public SettingsSource? Source { get; init; }

    /// <summary>
    /// The settings it picked its engine and its inflation and tax setting from: the file as the website would hold it
    /// after importing it, or the website's examples; <see langword="null"/> for the plain base.
    /// </summary>
    public SettingsFile? From { get; init; }

    /// <summary>The inflation <c>--inflation</c> gave, as written; <see langword="null"/> without it.</summary>
    public RateSetting? InflationGiven { get; init; }

    /// <summary>
    /// The shared settings it started from: a file's, or the website's for the example, a file without them and the plain
    /// base. A settings file of what ran keeps the history from them.
    /// </summary>
    public GeneralSettings General { get; init; } = new();

    /// <summary>How the texts name the tax rules of a taxed run, like Netherlands 2026; <see langword="null"/> when they have no name.</summary>
    public string? TaxName { get; init; }

    /// <summary>The flags the command gave, a value given by its position under its flag.</summary>
    public IReadOnlySet<string> Given { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// Whether <c>--tax none</c> runs the plan on rules that tax nothing (<see cref="UntaxedPlans"/>), as it needs taxes for
    /// its net salary or a contribution without an amount. The run shows as untaxed: no taxes line, column or file.
    /// </summary>
    public bool OnRulesThatTaxNothing { get; init; }

    /// <summary>Whether the run shows taxes: it's taxed, and not on rules that tax nothing.</summary>
    public bool ShowsTaxes => Settings.IsTaxed() && !OnRulesThatTaxNothing;

    /// <summary>What the run warns about before it calculates.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>The run's place among the command's runs, from 1.</summary>
    public int Number { get; init; } = 1;

    /// <summary>The engine's name in the settings file, like <c>Mortgage 2</c>; <see langword="null"/> without a file or the example.</summary>
    public string? EngineName { get; init; }

    /// <summary>The name of the tax setting the run takes its rules from; <see langword="null"/> when it takes none.</summary>
    public string? TaxSettingName { get; init; }

    /// <summary>The name of the inflation setting the run takes its prices from; <see langword="null"/> when it takes none.</summary>
    public string? InflationSettingName { get; init; }

    /// <summary>How the texts name the run among others: run 2 (Mortgage 2).</summary>
    public string Named => $"run {Number.ToString(CultureInfo.InvariantCulture)} ({EngineName ?? Engine.Name})";

    /// <summary>
    /// Where a settings file has a setting that an issue is about, like <c>engines.loan[0].amount in loan.json</c>: only
    /// for a run from a file, and only when no flag of the command gave the setting.
    /// </summary>
    /// <param name="field">The setting, as the issue names it.</param>
    /// <param name="flag">The flag that gives the setting, as the issue's text names it.</param>
    public string? PlaceOf(string field, string flag)
    {
        if (Source is null || Given.Contains(flag.Split(' ')[0]))
        {
            return null;
        }

        return Source.PlaceOf(field, Settings, TaxSettingName, InflationSettingName) is { } place ? $"{place} in {Source.Shown}" : null;
    }
}

/// <summary>
/// The runs a command makes, in the order they run: one for most commands; for <c>from-settings</c> and the settings flags
/// every combination of the engines, tax settings and inflation settings they pick.
/// </summary>
/// <param name="Runs">The runs, numbered from 1.</param>
internal sealed record RunSet(IReadOnlyList<RunPlan> Runs)
{
    /// <summary>
    /// The name the command's own files take, the summary and the settings file: <c>--name</c>, the engine's, or
    /// <c>from-settings</c>.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>What the command warns about before its first run, such as the first of a kind or runs that come out the same.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>How the runs add up, for the list before them: <c>5 engines × 2 tax settings × each engine's own inflation</c>.</summary>
    public string Counted { get; init; } = "";
}

/// <summary>Where a run's settings came from: a settings file or the website's examples, and what it picked from them.</summary>
internal sealed record RunOrigin
{
    /// <summary>The settings file; <see langword="null"/> for the plain base and the example.</summary>
    public SettingsSource? Source { get; init; }

    /// <summary>The file as the website would hold it after importing it, or the website's examples.</summary>
    public SettingsFile? From { get; init; }

    /// <summary>Whether it's the website's examples.</summary>
    public bool Example { get; init; }

    /// <summary>The engine's name.</summary>
    public string? EngineName { get; init; }

    /// <summary>The tax setting the run takes its rules from; <see langword="null"/> when it takes none.</summary>
    public TaxSetting? TaxSetting { get; init; }

    /// <summary>The name of the tax setting of the run.</summary>
    public string? TaxSettingName { get; init; }

    /// <summary>The name of the inflation setting of the run.</summary>
    public string? InflationSettingName { get; init; }

    /// <summary>Whether the command makes more than one run, so a flag that doesn't count in this one is left out of it.</summary>
    public bool Several { get; init; }
}

/// <summary>
/// Builds a run from a command: the engine's base (the plain base, the website's example with <c>--example</c>, or a
/// website settings file with <c>--settings</c>), then the values, then the flags. A flag the calculation would ignore
/// is refused with the reason, checked on the final settings, so a value the base already has is fine.
/// </summary>
internal static class SettingsBuilder
{
    /// <summary>The runs a command makes: an engine command's, or every combination <c>from-settings</c> picks.</summary>
    /// <exception cref="UsageException">A value can't be read, a name isn't in the file, or a flag wouldn't count.</exception>
    /// <exception cref="FilesException">The settings file can't be read, or doesn't hold what the command runs.</exception>
    /// <exception cref="SettingsRefusedException">An engine that runs names no inflation or tax setting the file has.</exception>
    public static RunSet Runs(Command command, ConsoleEnvironment environment) => command switch
    {
        RunCommand run => SettingsRuns.OfEngine(run, environment),
        SettingsCommand settings => SettingsRuns.OfFile(settings, environment),
        _ => throw new UsageException("This command runs no engine."),
    };

    /// <summary>
    /// Builds a run from its start (the plain base, or an engine of a settings file or the website's examples with its
    /// settings), the values and the flags.
    /// </summary>
    /// <exception cref="UsageException">A value can't be read, or a flag wouldn't count.</exception>
    public static RunPlan Build(RunCommand command, IEngineSettings start, RunOrigin origin)
    {
        var builder = new Builder(command, origin.Several);
        IEngineSettings settings = start switch
        {
            CompoundInterestSettings savings => builder.Savings(savings),
            LoanSettings loan => builder.Loan(loan),
            MortgageSettings mortgage => builder.Mortgage(mortgage),
            PensionSettings pension => builder.Pension(pension),
            _ => builder.Plan((PlanSettings)start),
        };

        builder.Shared(settings);
        var output = builder.Output(settings);
        var given = new HashSet<string>(command.Flags.Keys.Select(flag => flag.Name), StringComparer.Ordinal);
        given.UnionWith(command.Values.Keys.Select(slot => slot.Flag));
        var rulesName = TaxNameOf(origin.TaxSetting);
        var nothingTaxed = builder.OnRulesThatTaxNothing;
        var warnings = new List<string>(builder.Notes);
        if (nothingTaxed && UntaxedPlans.Warning((PlanSettings)settings, rulesName) is { } untaxed)
        {
            warnings.Add(untaxed);
        }

        if (output.SaveRawOutput && output.Columns is null)
        {
            warnings.Add("--save-raw-output without --columns or --drop-columns: each _raw file is the same as its table. Both are written.");
        }

        return new RunPlan(command.Engine, settings, output, builder.Tax, origin.Example)
        {
            Source = origin.Source,
            From = origin.From,
            General = origin.From?.General ?? new GeneralSettings(),
            TaxName = !settings.IsTaxed() || nothingTaxed ? null
                : builder.Tax is { } pick ? pick.Name
                : rulesName,
            Given = given,
            OnRulesThatTaxNothing = nothingTaxed,
            Warnings = warnings,
            EngineName = origin.EngineName,
            TaxSettingName = origin.TaxSettingName,
            InflationSettingName = origin.InflationSettingName,
            InflationGiven = builder.InflationGiven,
        };
    }

    /// <summary>
    /// How the texts name the rules of a tax setting: a country's year while they're its figures, and otherwise the
    /// setting's name.
    /// </summary>
    private static string? TaxNameOf(TaxSetting? setting) => setting switch
    {
        null => null,
        { Changed: true } => setting.Name,
        { BasedOn.Kind: TaxChoiceKind.Blank } => "rules of your own, from blank",
        _ => TaxCountries.Of(setting.BasedOn)?.Name ?? setting.Name,
    };

    /// <summary>The plain base of an engine: nothing the command doesn't say. The plan has none: it needs a file.</summary>
    public static IEngineSettings PlainOf(EngineInfo engine, int thisYear) => engine.Kind switch
    {
        EngineKind.CompoundInterest => PlainSavings(thisYear),
        EngineKind.Loan => PlainLoan(thisYear),
        EngineKind.Mortgage => PlainMortgage(thisYear),
        EngineKind.Pension => PlainPension(thisYear),
        _ => throw new UsageException($"{engine.Name} needs a settings file or --example: {engine.Usage}."),
    };

    private static RateSetting Fixed(decimal rate) => new() { Minimum = rate, Maximum = rate };

    private static CompoundInterestSettings PlainSavings(int thisYear) => new()
    {
        Contribution = 0m,
        Inflation = Fixed(0m),
        ContributionGrowth = new GrowthSetting { Kind = GrowthKind.Stays },
        Taxed = false,
        StartYear = thisYear,
        Scenarios = new ScenarioSettings(),
    };

    private static LoanSettings PlainLoan(int thisYear) => new()
    {
        Inflation = Fixed(0m),
        StartYear = thisYear,
        Scenarios = new ScenarioSettings(),
    };

    private static MortgageSettings PlainMortgage(int thisYear) => new()
    {
        FixedRateMonths = null,
        FollowUpRate = null,
        HomeValue = 0m,
        Inflation = Fixed(0m),
        Taxed = false,
        Income = new IncomeSetting(),
        StartYear = thisYear,
        Scenarios = new ScenarioSettings(),
    };

    private static PensionSettings PlainPension(int thisYear) => new()
    {
        Salary = 0m,
        Inflation = Fixed(0m),
        ContributionGrowth = new GrowthSetting { Kind = GrowthKind.Stays },
        StatePension = 0m,
        Taxed = false,
        StartYear = thisYear,
        Scenarios = new ScenarioSettings(),
    };

    /// <summary>
    /// Applies the values and flags of one command. A flag that wouldn't count is refused with a
    /// <see cref="NotCountedException"/>, which a command with more than one run leaves out of the run instead.
    /// </summary>
    /// <param name="command">The command, with the flags of this run.</param>
    /// <param name="several">Whether the command makes more than one run.</param>
    private sealed class Builder(RunCommand command, bool several)
    {
        /// <summary>What the run says about the flags before it calculates.</summary>
        public List<string> Notes { get; } = [];

        /// <summary>The inflation <c>--inflation</c> gave, as written; <see langword="null"/> without it.</summary>
        public RateSetting? InflationGiven { get; private set; }

        /// <summary>The tax rules <c>--tax</c> picked; <see langword="null"/> when it wasn't given or said none.</summary>
        public TaxPick? Tax { get; private set; }

        /// <summary>Whether <c>--tax none</c> put a plan that needs taxes on rules that tax nothing.</summary>
        public bool OnRulesThatTaxNothing { get; private set; }

        /// <summary>The bands <c>--bands</c> asked for, from the narrowest to the widest; <see langword="null"/> without it.</summary>
        public IReadOnlyList<Band>? Bands { get; private set; }

        public CompoundInterestSettings Savings(CompoundInterestSettings settings)
        {
            Value("--starting-amount", text => settings.StartingAmount = ValueReader.Amount(Where("--starting-amount"), text));
            Value("--return", text => settings.Return = ValueReader.RateOrRange(Where("--return"), text));
            Value("--years", text => settings.Years = ValueReader.Years(Where("--years"), text));
            Flag("--contribution", text => settings.Contribution = ValueReader.Amount("--contribution", text));
            Flag("--period", text => settings.Period = ValueReader.Choice<Period>("--period", text));
            Flag("--contribution-growth", text => settings.ContributionGrowth = ValueReader.Growth("--contribution-growth", text));
            Flag("--contribution-timing", text => settings.ContributionTiming = ValueReader.Choice<ContributionTiming>("--contribution-timing", text));
            Flag("--rate-convention", text => settings.RateConvention = ValueReader.Choice<AnnualRateConvention>("--rate-convention", text));
            Flag("--tax", text => settings.Taxed = Taxes(settings, text));
            Flag("--asset-class", text => settings.AssetClass = ValueReader.Choice<AssetClass>("--asset-class", text));

            OnlyWhenTaxed("--asset-class", settings.Taxed, "the pot");
            Counts("--contribution-growth", settings.Contribution != 0m,
                "--contribution-growth only counts when there is a contribution: add --contribution, like --contribution 200, " +
                "or leave --contribution-growth out.");
            Counts("--contribution-timing", settings.Contribution != 0m,
                "--contribution-timing only counts when there is a contribution: add --contribution, like --contribution 200, " +
                "or leave --contribution-timing out.");
            return settings;
        }

        public PlanSettings Plan(PlanSettings settings)
        {
            Flag("--years", text => settings.Years = ValueReader.Years("--years", text));
            Flag("--starting-cash", text => settings.StartingCash = ValueReader.Amount("--starting-cash", text));
            Flag("--tax", text =>
            {
                settings.Taxed = Taxes(settings, text);
                if (!settings.Taxed && UntaxedPlans.NeedTaxes(settings))
                {
                    // Its net salary or a contribution without an amount only works with taxes: rules that tax nothing.
                    settings.TaxRules = UntaxedPlans.RulesThatTaxNothing(settings.TaxRules);
                    settings.Taxed = true;
                    OnRulesThatTaxNothing = true;
                }
            });
            return settings;
        }

        public LoanSettings Loan(LoanSettings settings)
        {
            Value("--amount", text => settings.Amount = ValueReader.Amount(Where("--amount"), text));
            Value("--rate", text => settings.InterestRate = ValueReader.RateOrRange(Where("--rate"), text));
            Value("--term", text => settings.TermInMonths = ValueReader.Months(Where("--term"), text));
            Flag("--repayment", text => settings.RepaymentType = ValueReader.Choice<LoanRepaymentType>("--repayment", text));
            Flag("--payment", text =>
            {
                settings.Payment = ValueReader.Amount("--payment", text);
                if (!command.Has("--repayment"))
                {
                    settings.RepaymentType = LoanRepaymentType.FixedPayment;
                }
            });
            Flag("--period", text => settings.Period = ValueReader.Choice<Period>("--period", text));
            Flag("--rate-convention", text => settings.RateConvention = ValueReader.Choice<AnnualRateConvention>("--rate-convention", text));
            Flag("--inflation", text =>
            {
                var inflation = ValueReader.RateOrRange("--inflation", text);
                InflationGiven = inflation;
                if (!inflation.IsFixed && several)
                {
                    // With other engines the range counts for them; the loan takes its middle, as from an inflation setting.
                    settings.Inflation = Fixed(inflation.Expected);
                    Notes.Add(
                        $"--inflation {text} is a range, and a loan takes one rate, so the loans run with its middle, " +
                        $"{Words.Percent(inflation.Expected)}.");
                    return;
                }

                if (!inflation.IsFixed)
                {
                    throw new UsageException(
                        $"The loan takes one inflation rate, not a range like {text}: it only uses inflation for the amounts " +
                        "in today's money. Write one rate, like --inflation 2%.");
                }

                settings.Inflation = inflation;
            });

            Counts("--payment", settings.RepaymentType == LoanRepaymentType.FixedPayment,
                $"--payment only counts for a loan with a fixed payment, and --repayment {Names.Kebab(settings.RepaymentType.ToString())} " +
                "has its own payments. Leave --repayment out, or --payment.");
            if (settings.RepaymentType == LoanRepaymentType.FixedPayment && settings.Payment is null)
            {
                throw new UsageException(
                    "A loan with a fixed payment needs the payment: add --payment, like --payment 300. --payment alone makes it a " +
                    "fixed-payment loan.");
            }

            return settings;
        }

        public MortgageSettings Mortgage(MortgageSettings settings)
        {
            Value("--amount", text => settings.Amount = ValueReader.Amount(Where("--amount"), text));
            Value("--rate", text =>
            {
                var where = Where("--rate");
                if (text.Contains("..", StringComparison.Ordinal))
                {
                    var quoted = where.Length == 0 ? $"'{text}'" : $"'{text}' for {where}";
                    throw new UsageException(
                        $"{quoted} is a range, and the mortgage's <rate> is the one rate of the fixed period: a range belongs to " +
                        $"--follow-up-rate, the rate after it, like --fixed-period 10y --follow-up-rate {text}.");
                }

                settings.InterestRate = ValueReader.Rate(where, text);
            });
            Flag("--term", text => settings.TermYears = ValueReader.Years("--term", text));
            Flag("--repayment", text => settings.RepaymentType = ValueReader.Choice<MortgageRepaymentType>("--repayment", text));
            Flag("--fixed-period", text => settings.FixedRateMonths = ValueReader.Months("--fixed-period", text));
            Flag("--follow-up-rate", text => settings.FollowUpRate = ValueReader.RateOrRange("--follow-up-rate", text));
            Flag("--deduction-period", text => settings.InterestDeductionMonths = ValueReader.Months("--deduction-period", text));
            Repeated("--part", texts => settings.AdditionalParts = [.. texts.Select(text => ValueReader.Part("--part", text))]);
            Flag("--home-value", text => settings.HomeValue = ValueReader.Amount("--home-value", text));
            Flag("--home-value-growth", text => settings.HomeValueGrowth = ValueReader.Growth("--home-value-growth", text));
            Flag("--rate-convention", text => settings.RateConvention = ValueReader.Choice<AnnualRateConvention>("--rate-convention", text));
            Flag("--tax", text => settings.Taxed = Taxes(settings, text));
            Flag("--income", text => settings.Income = ValueReader.Income("--income", text));
            Repeated("--other-income", texts => settings.OtherIncomes = [.. texts.Select(text => ValueReader.Income("--other-income", text))]);
            Flag("--state-pension-year", text => settings.StatePensionYear = ValueReader.Year("--state-pension-year", text));

            OnlyWhenTaxed("--income", settings.Taxed, "the mortgage");
            OnlyWhenTaxed("--other-income", settings.Taxed, "the mortgage");
            OnlyWhenTaxed("--state-pension-year", settings.Taxed, "the mortgage");

            var termMonths = (long)settings.TermYears * 12;
            var mainFixed = settings.FixedRateMonths is { } months && months < termMonths;
            var partFixed = settings.AdditionalParts.Any(part => part.FixedRateMonths is { } partMonths && partMonths < (long)part.TermYears * 12);
            Counts("--follow-up-rate", mainFixed || partFixed,
                "--follow-up-rate only counts after a fixed-rate period, and the rate stays fixed for the whole term: add " +
                "--fixed-period, like --fixed-period 10y, or leave --follow-up-rate out.");
            if ((mainFixed || partFixed) && settings.FollowUpRate is null)
            {
                var which = mainFixed ? "--fixed-period" : "fixed-period= in --part";
                throw new UsageException(
                    $"{which} needs the rate after the fixed period: add --follow-up-rate, like --follow-up-rate 3%..6% (a range " +
                    "when it's uncertain).");
            }

            Counts("--home-value-growth", settings.HomeValue > 0m,
                "--home-value-growth only counts with a home value: add --home-value, like --home-value 400000, or leave " +
                "--home-value-growth out.");

            if (settings.Taxed)
            {
                var missing = new List<string>();
                if (settings.Income.Amount == 0m && !command.Has("--income"))
                {
                    missing.Add("--income");
                }

                if (settings.HomeValue == 0m && !command.Has("--home-value"))
                {
                    missing.Add("--home-value");
                }

                if (missing.Count == 2)
                {
                    throw new UsageException(
                        "A taxed mortgage needs your income, for the tax the interest deduction (hypotheekrenteaftrek) lowers, and " +
                        "the home's value, for the imputed rent (eigenwoningforfait): add --income and --home-value, like " +
                        "--income 65000 --home-value 400000.");
                }

                if (missing is ["--income"])
                {
                    throw new UsageException(
                        "A taxed mortgage needs your income, for the tax the interest deduction (hypotheekrenteaftrek) lowers: add " +
                        "--income, like --income 65000.");
                }

                if (missing is ["--home-value"])
                {
                    throw new UsageException(
                        "A taxed mortgage needs the home's value, for the imputed rent (eigenwoningforfait): add --home-value, like " +
                        "--home-value 400000.");
                }
            }

            return settings;
        }

        public PensionSettings Pension(PensionSettings settings)
        {
            Value("--contribution", text => settings.Contribution = ValueReader.Amount(Where("--contribution"), text));
            Value("--return", text => settings.Return = ValueReader.RateOrRange(Where("--return"), text));
            Value("--saving-years", text => settings.AccumulationYears = ValueReader.Years(Where("--saving-years"), text));
            Value("--payout-years", text => settings.PayoutYears = ValueReader.Years(Where("--payout-years"), text));
            Flag("--starting-capital", text => settings.StartingCapital = ValueReader.Amount("--starting-capital", text));
            Flag("--contribution-growth", text => settings.ContributionGrowth = ValueReader.Growth("--contribution-growth", text));
            Flag("--tax", text => settings.Taxed = Taxes(settings, text));
            Flag("--salary", text => settings.Salary = ValueReader.Amount("--salary", text));
            Flag("--state-pension", text => settings.StatePension = ValueReader.Amount("--state-pension", text));
            Flag("--state-pension-year", text => settings.StatePensionYear = ValueReader.Year("--state-pension-year", text));
            Flag("--pension-accrual", text => settings.PensionAccrual = ValueReader.Amount("--pension-accrual", text));
            Repeated("--other-income", texts => settings.OtherIncomes = [.. texts.Select(text => ValueReader.Income("--other-income", text))]);
            Flag("--alternative-asset-class", text => settings.AlternativeAssetClass = ValueReader.Choice<AssetClass>("--alternative-asset-class", text));

            foreach (var flag in new[] { "--salary", "--state-pension", "--state-pension-year", "--pension-accrual", "--other-income", "--alternative-asset-class" })
            {
                OnlyWhenTaxed(flag, settings.Taxed, "the pension");
            }

            Counts("--contribution-growth", settings.Contribution != 0m,
                "--contribution-growth only counts when there is a contribution: make <contribution> more than 0, or leave " +
                "--contribution-growth out.");
            if (settings.Taxed && settings.Salary == 0m && !command.Has("--salary"))
            {
                throw new UsageException("A taxed pension needs your salary, for the room to deduct (jaarruimte): add --salary, like --salary 60000.");
            }

            return settings;
        }

        /// <summary>The flags every engine takes: inflation, the start year and the random futures.</summary>
        public void Shared(IEngineSettings settings)
        {
            if (settings.Engine != EngineKind.Loan)
            {
                Flag("--inflation", text => settings.Inflation = InflationGiven = ValueReader.RateOrRange("--inflation", text));
            }

            Flag("--start-year", text => settings.StartYear = ValueReader.Year("--start-year", text));
            var scenarios = settings.Scenarios;
            Flag("--runs", text =>
            {
                var runs = ValueReader.WholeNumber("--runs", text);
                if (runs < 0)
                {
                    throw new UsageException($"--runs can't be below 0: write how many random futures to run, like --runs 1000, or 0 for none.");
                }

                scenarios.IncludeRandomRuns = runs > 0;
                if (runs > 0)
                {
                    scenarios.Runs = runs;
                }
            });
            List("--bands", words => Bands = ValueReader.Bands("--bands", words));
            Flag("--seed", text => scenarios.Seed = ValueReader.WholeNumber("--seed", text));
            Flag("--movement", text => scenarios.Movement = ValueReader.Choice("--movement", text, [MovementKind.Default, MovementKind.Independent]));
            Flag("--correlation", text =>
            {
                scenarios.Movement = MovementKind.Custom;
                scenarios.Correlation = ValueReader.Number("--correlation", text);
            });
            Flag("--persistence", text =>
            {
                scenarios.Movement = MovementKind.Custom;
                scenarios.Persistence = ValueReader.Number("--persistence", text);
            });

            if (command.ValueOf("--runs") is { } runsText && scenarios.IncludeRandomRuns && !settings.HasRanges())
            {
                throw new NotCountedException(
                    "--runs",
                    $"--runs only counts when a rate is a range, as the random futures pick each rate somewhere in its range: " +
                    $"write one as a range, like {RangeExample(settings)}, or leave --runs {runsText} out.");
            }

            var futures = scenarios.IncludeRandomRuns && settings.HasRanges();
            foreach (var flag in new[] { "--seed", "--movement", "--correlation", "--persistence" })
            {
                Counts(flag, futures, $"{flag} only counts with random futures: add --runs, like --runs 1000, or leave {flag} out.");
            }

            Counts("--bands", futures,
                $"--bands only counts with random futures: add --runs, like --runs {Math.Max(1000, Band.FewestRuns(Bands))}, or " +
                "leave --bands out.");
            if (futures)
            {
                EnoughFutures(scenarios.Runs);
            }

            if (command.Has("--movement") && (command.Has("--correlation") || command.Has("--persistence")))
            {
                var own = command.Has("--correlation") ? "--correlation" : "--persistence";
                throw new UsageException(
                    $"--movement and {own} don't go together: {own} makes a movement of your own, instead of the one --movement " +
                    "picks. Leave one out.");
            }
        }

        /// <summary>The flags about files and the screen, and the ones that don't go together.</summary>
        public OutputOptions Output(IEngineSettings settings)
        {
            var folder = command.ValueOf("--output");
            var toStandardOutput = folder == "-";
            if (folder is { Length: 0 })
            {
                throw new UsageException("--output needs a folder, like -o results, or - for standard output.");
            }

            var name = command.ValueOf("--name");
            if (name is not null && RunNames.Problem(name) is { } problem)
            {
                throw new UsageException(problem);
            }

            var decimalMark = '.';
            if (command.ValueOf("--decimal") is { } mark)
            {
                decimalMark = mark switch
                {
                    "." => '.',
                    "," => ',',
                    _ => throw new UsageException($"'{mark}' for --decimal isn't a decimal mark: write . or ,."),
                };
            }

            var separator = ';';
            if (command.ValueOf("--separator") is { } text)
            {
                separator = text == "tab" ? '\t'
                    : text.Length != 1 ? throw new UsageException($"'{text}' for --separator isn't one character: write one, like , or |, or tab for a tab.")
                    : text[0] == '"' ? throw new UsageException("--separator can't be '\"': CSV puts quotes around a field that holds the separator. Pick another, like , or |.")
                    : text[0] is '\n' or '\r' ? throw new UsageException("--separator can't be a line end, as every line ends with one. Pick another, like , or |.")
                    : text[0];
                if (separator == decimalMark)
                {
                    var other = decimalMark == ',' ? "." : ",";
                    throw new UsageException(
                        $"--separator '{separator}' is the decimal mark too (--decimal {decimalMark}), so the numbers would split. " +
                        $"Pick another separator, like ;, or --decimal {other}.");
                }
            }

            var options = new OutputOptions
            {
                Folder = toStandardOutput ? "" : folder ?? "",
                ToStandardOutput = toStandardOutput,
                Name = name ?? command.Engine.Name,
                RunFolder = command.Has("--run-folder"),
                NoPrefix = command.Has("--no-prefix"),
                NoTables = command.Has("--no-tables"),
                Separator = separator,
                DecimalMark = decimalMark,
                Yearly = command.Has("--yearly"),
                Exact = command.Has("--exact"),
                Verbose = command.Has("--verbose"),
                Quiet = command.Has("--quiet"),
                NegativeDebt = command.Has("--negative-debt"),
                SaveSettings = command.Has("--save-settings"),
                SaveSummary = command.Has("--save-summary"),
                Bands = Bands ?? Band.Standard,
                Columns = Columns(),
                SaveRawOutput = command.Has("--save-raw-output"),
            };

            if (options.Verbose && options.Quiet)
            {
                throw new UsageException("--verbose and --quiet don't go together: --quiet shows nothing but errors. Leave one out.");
            }

            if (toStandardOutput)
            {
                foreach (var flag in new[] { "--name", "--run-folder", "--no-prefix", "--no-tables", "--save-settings", "--save-summary", "--save-raw-output" })
                {
                    Counts(flag, false,
                        $"{flag} only counts when files are written, and -o - writes the table to standard output instead. Leave " +
                        $"{flag} out, or -o -.");
                }
            }

            if (options.NoTables)
            {
                foreach (var flag in new[] { "--yearly", "--separator", "--decimal", "--exact", "--columns", "--drop-columns", "--save-raw-output" })
                {
                    Counts(flag, false, $"{flag} only counts when tables are written. Leave {flag} out, or --no-tables.");
                }
            }

            if (options.RunFolder && options.NoPrefix)
            {
                throw new UsageException(
                    "--run-folder and --no-prefix don't go together: a run folder is named with the prefix, so runs never mix. " +
                    "Leave one out.");
            }

            if (options.Yearly)
            {
                var yearly = settings switch
                {
                    PensionSettings => "the pension counts in years, so every row is a year already",
                    CompoundInterestSettings { Period: Period.Year } or LoanSettings { Period: Period.Year } =>
                        "with --period year every row is a year already",
                    _ => null,
                };
                if (yearly is not null)
                {
                    throw new NotCountedException("--yearly", $"--yearly has nothing to add up: {yearly}. Leave --yearly out.");
                }
            }

            return options;
        }

        /// <summary>
        /// The columns <c>--columns</c> keeps or <c>--drop-columns</c> drops; <see langword="null"/> when neither is given. An
        /// empty word names no column and is passed over; a list of nothing else is refused.
        /// </summary>
        private ColumnChoice? Columns()
        {
            var keep = command.Has("--columns");
            var drop = command.Has("--drop-columns");
            if (keep && drop)
            {
                throw new UsageException(
                    "--columns and --drop-columns don't go together: --columns writes only the columns it names, --drop-columns " +
                    "every column but those. Leave one out.");
            }

            if (!keep && !drop)
            {
                return null;
            }

            var flag = keep ? "--columns" : "--drop-columns";
            var names = command.ValuesOf(flag).Where(word => word.Length > 0).ToList();
            if (names.Count == 0)
            {
                throw new UsageException($"{flag} needs the names of columns: write them split by spaces, like period closing_balance.");
            }

            return keep ? ColumnChoice.Only(names) : ColumnChoice.AllBut(names);
        }

        /// <summary>
        /// Refuses too few random futures for the bands: ten must lie beyond each edge of every band. Too few for the
        /// standard bands is refused when <c>--runs</c> gave them; a settings file's are left to the Runner, which names
        /// their place in the file.
        /// </summary>
        private void EnoughFutures(int runs)
        {
            var standard = Band.FewestRuns();
            if (runs < standard)
            {
                if (command.ValueOf("--runs") is { } text)
                {
                    throw new UsageException(
                        $"--runs {text} is too few: the bands need at least {Words.Count(standard)} random futures, so that ten lie " +
                        $"beyond each edge of the wide range ({Percentile(Band.Wide.Lower)} to {Percentile(Band.Wide.Upper)}). " +
                        $"Write --runs {standard} or more, or 0 for none.");
                }

                return;
            }

            if (Bands is null || Band.FewestRuns(Bands) is var needed && runs >= needed)
            {
                return;
            }

            var widest = Bands[^1];
            if (command.ValueOf("--bands") is { } given && given.Equals("fan", StringComparison.OrdinalIgnoreCase))
            {
                throw new UsageException(
                    $"--bands fan needs at least {Words.Count(needed)} random futures, for its widest band, {widest} " +
                    $"({Percentile(widest.Lower)} to {Percentile(widest.Upper)}): write --runs {needed} or more.");
            }

            // The widest band these futures allow leaves the fewest tenths of a percent outside that still put ten beyond
            // each edge: 2,000 futures per percent outside.
            var outside = ((Band.RunsBeyondEachEdge * 2000) + runs - 1) / runs;
            var allowed = Band.Of((1000 - outside) / 10m);
            throw new UsageException(
                $"--bands {widest} needs at least {Words.Count(needed)} random futures, so that ten lie beyond each edge " +
                $"({Percentile(widest.Lower)} and {Percentile(widest.Upper)}): write --runs {needed} or more, or a narrower band, " +
                $"like {allowed}, which {Words.Count(runs)} allow.");
        }

        /// <summary>A percentile as the texts name it: P10, P2.5, P0.05.</summary>
        private static string Percentile(decimal percentile) => $"P{percentile.ToString("0.##", CultureInfo.InvariantCulture)}";

        /// <summary>Sets taxes from <c>--tax</c>: a country's rules, or none; whether it's taxed.</summary>
        private bool Taxes(ITaxedSettings settings, string text)
        {
            Tax = TaxCountries.Read(text);
            if (Tax is null)
            {
                return false;
            }

            settings.TaxRules = Tax.Rules();
            return true;
        }

        /// <summary>Where an engine's value was given: by its flag, or empty for its position.</summary>
        private string Where(string flag) =>
            command.Values.FirstOrDefault(pair => pair.Key.Flag == flag).Value?.Where ?? flag;

        /// <summary>Applies an engine's value when it was given, by its position or by its flag.</summary>
        private void Value(string flag, Action<string> apply)
        {
            if (command.Values.FirstOrDefault(pair => pair.Key.Flag == flag).Value is { } given)
            {
                apply(given.Text);
            }
        }

        /// <summary>Applies a flag's value when it was given.</summary>
        private void Flag(string flag, Action<string> apply)
        {
            if (command.Engine.ValueOf(flag) is null && command.ValueOf(flag) is { } text)
            {
                apply(text);
            }
        }

        /// <summary>Applies the values of a flag that repeats, when it was given.</summary>
        private void Repeated(string flag, Action<IReadOnlyList<string>> apply)
        {
            if (command.ValuesOf(flag) is { Count: > 0 } texts)
            {
                apply(texts);
            }
        }

        /// <summary>Applies the words of a list, when it was given.</summary>
        private void List(string flag, Action<IReadOnlyList<string>> apply)
        {
            if (command.ValuesOf(flag) is { Count: > 0 } words)
            {
                apply(words);
            }
        }

        /// <summary>Refuses a flag that was given but wouldn't count.</summary>
        private void Counts(string flag, bool counts, string message)
        {
            if (!counts && command.Has(flag))
            {
                throw new NotCountedException(flag, message);
            }
        }

        /// <summary>Refuses a flag that only counts with taxes when there are none.</summary>
        private void OnlyWhenTaxed(string flag, bool taxed, string what) =>
            Counts(flag, taxed, $"{flag} only counts when {what} is taxed. Add --tax nl, or leave {flag} out.");

        private static string RangeExample(IEngineSettings settings) => settings switch
        {
            LoanSettings => "a rate like 5%..9%",
            PlanSettings => "--inflation 1%..3%, or a return as a range in the settings file",
            MortgageSettings => "--follow-up-rate 3%..6% after a --fixed-period, or --inflation 1%..3%",
            _ => "a return like 2%..8%, or --inflation 1%..3%",
        };
    }
}
