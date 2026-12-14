using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// What a command ran, as a website settings file (<c>--save-settings</c>): the shared settings, the engines that ran, and
/// the inflation and tax settings they ran with, the way the website's Export page writes them. Its Export page imports
/// the file, and <c>--settings</c> and <c>from-settings</c> read it to the same runs.
/// </summary>
internal static class SavedSettings
{
    /// <summary>The file's JSON.</summary>
    /// <param name="runs">The runs of the command.</param>
    /// <param name="started">When the command started: the file's export date.</param>
    public static string Json(IReadOnlyList<RunPlan> runs, DateTimeOffset started) => File(runs, started).ToJson();

    /// <summary>
    /// The file: the shared settings of what ran (the start year and the random futures) with the history of where the
    /// runs started, every engine that ran, and the inflation and tax settings they ran with, each holding the values
    /// that ran. A setting a flag changed is named after what it holds, like Inflation 1% to 3%, so it isn't mistaken for
    /// the one it came from. An engine that ran with several settings is in it once, naming its own when they ran.
    /// </summary>
    public static SettingsFile File(IReadOnlyList<RunPlan> runs, DateTimeOffset started)
    {
        var file = new SettingsFile { ExportedOn = DateOnly.FromDateTime(started.Date) };
        var first = runs[0];
        var general = Copy(first.General);
        var scenarios = first.Settings.Scenarios;
        general.StartYear = first.Settings.StartYear;
        general.IncludeRandomRuns = scenarios.IncludeRandomRuns;
        general.Seed = scenarios.Seed;
        if (runs.FirstOrDefault(run => run.Settings is not PlanSettings) is { } calculator)
        {
            general.Runs = calculator.Settings.Scenarios.Runs;
        }

        if (runs.FirstOrDefault(run => run.Settings is PlanSettings) is { } plan)
        {
            general.PlanRuns = plan.Settings.Scenarios.Runs;
        }

        file.General = general;

        // Each run's settings as saved, by engine, in the order the engines first ran.
        var engines = new List<(RunPlan First, List<(RunPlan Run, string Inflation, string? Tax)> Runs)>();
        foreach (var run in runs)
        {
            var inflation = Add(file, file.InflationSettings, SettingsPart.InflationSettings, InflationOf(run), RunnerJson.Serialize);
            var tax = run.Settings is ITaxedSettings ? Add(file, file.TaxSettings, SettingsPart.TaxSettings, TaxOf(run), RunnerJson.Serialize) : null;
            var name = run.EngineName ?? run.Settings.Name;
            var index = engines.FindIndex(engine => SettingsNames.Same(engine.First.EngineName ?? engine.First.Settings.Name, name));
            if (index < 0)
            {
                engines.Add((run, []));
                index = engines.Count - 1;
            }

            engines[index].Runs.Add((run, inflation, tax));
        }

        foreach (var (firstRun, ran) in engines)
        {
            var engine = CopyOf(firstRun.Settings);
            if (string.IsNullOrWhiteSpace(engine.Name))
            {
                engine.Name = SettingsNames.English.Engine(engine.Engine);
            }

            // The engine names its own settings when it ran with them, and otherwise those of its first run.
            var own = firstRun.From?.Engines.Find(firstRun.EngineName);
            engine.InflationSetting =
                ran.FirstOrDefault(item => SettingsNames.Same(item.Run.InflationSettingName, own?.InflationSetting)).Inflation ?? ran[0].Inflation;
            if (engine is ITaxedSettings taxed)
            {
                taxed.TaxSetting = ran.FirstOrDefault(item => SettingsNames.Same(item.Run.TaxSettingName, (own as ITaxedSettings)?.TaxSetting)).Tax
                    ?? ran[0].Tax;
            }

            Add(file.Engines, engine);
        }

        return file;
    }

    /// <summary>
    /// The inflation setting a run ran with: the one it took, as it was; or, when a flag changed it or it took none, one
    /// with the values that ran, named after its inflation when that came from a flag or from no setting.
    /// </summary>
    private static InflationSetting InflationOf(RunPlan run)
    {
        var scenarios = run.Settings.Scenarios;
        var source = run.From?.FindInflationSetting(run.InflationSettingName ?? run.Settings.InflationSetting);
        var moved = run.Given.Contains("--movement") || run.Given.Contains("--correlation") || run.Given.Contains("--persistence");
        if (source is not null && run.InflationGiven is null && !moved)
        {
            return Copy(source);
        }

        var setting = source is null ? new InflationSetting() : Copy(source);
        var inflation = run.InflationGiven ?? (source is null ? run.Settings.Inflation : null);
        if (inflation is not null)
        {
            setting.Inflation = new RateSetting { Minimum = inflation.Minimum, Maximum = inflation.Maximum };
            setting.Name = $"Inflation {Words.Rate(setting.Inflation)}";
        }

        setting.Movement = scenarios.Movement;
        setting.Correlation = scenarios.Correlation;
        setting.Persistence = scenarios.Persistence;
        return setting;
    }

    /// <summary>
    /// The tax setting a run of an engine that can pay taxes ran with: rules that tax nothing for an untaxed plan that
    /// needs taxes, the country's figures --tax picked, the setting it took, or for the plain base the figures its rules
    /// follow (rules of their own when they follow none).
    /// </summary>
    private static TaxSetting TaxOf(RunPlan run)
    {
        var taxed = (ITaxedSettings)run.Settings;
        var rules = taxed.TaxRules;
        if (run.OnRulesThatTaxNothing)
        {
            return new TaxSetting
            {
                Name = SettingsNames.English.Tax(TaxChoice.Blank()),
                BasedOn = TaxChoice.Blank(),
                Changed = true,
                Rules = rules.Copy(),
            };
        }

        if (run.Tax is { } pick)
        {
            return new TaxSetting { Name = SettingsNames.English.Tax(pick.Choice), BasedOn = pick.Choice, Rules = pick.Rules() };
        }

        if (run.From?.FindTaxSetting(run.TaxSettingName ?? taxed.TaxSetting) is { } source)
        {
            return Copy(source);
        }

        foreach (var choice in TaxFigures.Choices)
        {
            var figures = new TaxSetting { Name = SettingsNames.English.Tax(choice), BasedOn = choice, Rules = rules.Copy() };
            if (TaxFigures.FollowsFigures(figures))
            {
                return figures;
            }
        }

        return new TaxSetting { Name = "Rules of your own", BasedOn = TaxChoice.Blank(), Changed = true, Rules = rules.Copy() };
    }

    /// <summary>
    /// Adds a setting to its list, once: a setting of the same name with the same values is the one already there, and
    /// one with other values gets the next free name.
    /// </summary>
    /// <returns>The name it has in the file.</returns>
    private static string Add<TSetting>(SettingsFile file, List<TSetting> list, SettingsPart part, TSetting setting, Func<TSetting, string> json)
        where TSetting : class, ISettings
    {
        var name = NameOf(setting);
        var there = list.Find(item => SettingsNames.Same(NameOf(item), name));
        if (there is not null && json(there) == json(setting))
        {
            return NameOf(there);
        }

        if (there is not null)
        {
            name = file.NextName(part, name);
            Rename(setting, name);
        }

        list.Add(setting);
        return name;
    }

    private static string NameOf(ISettings setting) => setting switch
    {
        InflationSetting inflation => inflation.Name,
        TaxSetting tax => tax.Name,
        _ => throw new ArgumentException("Not a setting of a list.", nameof(setting)),
    };

    private static void Rename(ISettings setting, string name)
    {
        switch (setting)
        {
            case InflationSetting inflation:
                inflation.Name = name;
                break;
            case TaxSetting tax:
                tax.Name = name;
                break;
        }
    }

    /// <summary>Adds an engine to the list of its kind.</summary>
    private static void Add(EngineLists engines, IEngineSettings engine)
    {
        switch (engine)
        {
            case CompoundInterestSettings savings:
                engines.CompoundInterest.Add(savings);
                break;
            case MortgageSettings mortgage:
                engines.Mortgage.Add(mortgage);
                break;
            case PensionSettings pension:
                engines.Pension.Add(pension);
                break;
            case LoanSettings loan:
                engines.Loan.Add(loan);
                break;
            case PlanSettings plan:
                engines.Plan.Add(plan);
                break;
        }
    }

    /// <summary>A copy of settings of their own, so the file shares nothing with the runs.</summary>
    private static TSettings Copy<TSettings>(TSettings settings)
        where TSettings : class, ISettings =>
        RunnerJson.Deserialize<TSettings>(RunnerJson.Serialize(settings));

    /// <summary>A copy of an engine's settings.</summary>
    private static IEngineSettings CopyOf(IEngineSettings engine) => engine switch
    {
        CompoundInterestSettings savings => Copy(savings),
        MortgageSettings mortgage => Copy(mortgage),
        PensionSettings pension => Copy(pension),
        LoanSettings loan => Copy(loan),
        PlanSettings plan => Copy(plan),
        _ => throw new ArgumentException("These aren't the settings of an engine.", nameof(engine)),
    };
}
