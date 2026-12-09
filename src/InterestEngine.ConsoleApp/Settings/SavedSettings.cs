using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// The settings a run ran, as a website settings file (<c>--save-settings</c>): the shared settings and the engine's page,
/// the way the website's Export page writes them. Its Export page imports the file, and <c>--settings</c> reads it to the
/// same settings.
/// </summary>
internal static class SavedSettings
{
    /// <summary>The file's JSON.</summary>
    /// <param name="plan">The run.</param>
    /// <param name="started">When the run started: the file's export date.</param>
    public static string Json(RunPlan plan, DateTimeOffset started) => File(plan, started).ToJson();

    /// <summary>
    /// The file: the shared settings of what ran (the start year, inflation, the random futures and the tax rules), with
    /// the tax choice and the inflation history of where the run started, and the engine's page.
    /// </summary>
    public static SettingsFile File(RunPlan plan, DateTimeOffset started)
    {
        var settings = plan.Settings;
        var start = plan.General;
        var isPlan = settings is PlanSettings;

        // The plan counts its random futures on a setting of its own, so the calculators' number stays as it was.
        var scenarios = Copy(settings.Scenarios);
        if (isPlan)
        {
            scenarios.Runs = start.Scenarios.Runs;
        }

        var general = new GeneralSettings
        {
            StartYear = settings.StartYear,
            Currency = settings.Currency,
            Inflation = new RateSetting { Minimum = settings.Inflation.Minimum, Maximum = settings.Inflation.Maximum },
            Scenarios = scenarios,
            PlanRuns = isPlan ? settings.Scenarios.Runs : start.PlanRuns,

            // --tax names the rules, and without a year it follows the newest; otherwise they're where the run started. Rules
            // that tax nothing are kept as rules from blank, changed by hand, so they read back as they ran.
            TaxChoice = plan.OnRulesThatTaxNothing ? TaxChoice.Blank() : plan.Tax?.Choice ?? start.TaxChoice,
            TaxRules = settings is ITaxedSettings taxed ? taxed.TaxRules.Copy() : start.TaxRules.Copy(),
            TaxRulesChanged = plan.OnRulesThatTaxNothing || (plan.Tax is null && start.TaxRulesChanged),
            History = start.History,
        };
        var file = new SettingsFile
        {
            ExportedOn = DateOnly.FromDateTime(started.DateTime),
            General = general,
            TaxPresets = plan.Source?.Here.TaxPresets,
        };
        switch (settings)
        {
            case CompoundInterestSettings savings:
                file.CompoundInterest = savings;
                break;
            case LoanSettings loan:
                file.Loan = loan;
                break;
            case MortgageSettings mortgage:
                file.Mortgage = mortgage;
                break;
            case PensionSettings pension:
                file.Pension = pension;
                break;
            case PlanSettings planSettings:
                file.Plan = planSettings;
                break;
        }

        return file;
    }

    private static ScenarioSettings Copy(ScenarioSettings scenarios) => new()
    {
        IncludeRandomRuns = scenarios.IncludeRandomRuns,
        Runs = scenarios.Runs,
        Seed = scenarios.Seed,
        Movement = scenarios.Movement,
        Correlation = scenarios.Correlation,
        Persistence = scenarios.Persistence,
    };
}
