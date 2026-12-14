namespace InterestEngine.Runner.Tests;

// The settings every engine shares: their defaults, their checks, and how ApplyTo copies them, with an engine's inflation
// setting and tax setting, into the engine's settings.
public class GeneralSettingsTests
{
    public static TheoryData<CheckCase<GeneralSettings>> Checks =>
    [
        new CheckCase<GeneralSettings>("a start year too early", s => s.StartYear = SettingsLimits.FirstYear - 1, new("StartYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear)),
        new CheckCase<GeneralSettings>("a start year too late", s => s.StartYear = SettingsLimits.LastYear + 1, new("StartYear", IssueKind.MustBeAtMost, SettingsLimits.LastYear)),
        new CheckCase<GeneralSettings>("no runs", s => { s.IncludeRandomRuns = true; s.Runs = 0; }, new("Runs", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<GeneralSettings>("too few runs for the bands", s => { s.IncludeRandomRuns = true; s.Runs = 99; }, new("Runs", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<GeneralSettings>("too many runs", s => { s.IncludeRandomRuns = true; s.Runs = ScenarioSettings.MaximumRuns + 1; }, new("Runs", IssueKind.MustBeAtMost, ScenarioSettings.MaximumRuns)),
        new CheckCase<GeneralSettings>("no runs for a plan", s => { s.IncludeRandomRuns = true; s.PlanRuns = 0; }, new("PlanRuns", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<GeneralSettings>("too few runs for a plan's bands", s => { s.IncludeRandomRuns = true; s.PlanRuns = 99; }, new("PlanRuns", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<GeneralSettings>("too many runs for a plan", s => { s.IncludeRandomRuns = true; s.PlanRuns = ScenarioSettings.MaximumRuns + 1; }, new("PlanRuns", IssueKind.MustBeAtMost, ScenarioSettings.MaximumRuns)),
        new CheckCase<GeneralSettings>("no history", s => s.History = null!, new("History", IssueKind.Required)),
        new CheckCase<GeneralSettings>("a history of a country that isn't defined", s => s.History.Country = (Country)99, new("History.Country", IssueKind.NotDefined)),
        new CheckCase<GeneralSettings>("a history from before its figures", s => s.History.FromYear = 1998, new("History.FromYear", IssueKind.MustBeAtLeast, 1999m)),
        new CheckCase<GeneralSettings>("a history until after its figures", s => s.History.ToYear = 2026, new("History.ToYear", IssueKind.MustBeAtMost, 2025m)),
        new CheckCase<GeneralSettings>("a history of one year", s => { s.History.FromYear = 2010; s.History.ToYear = 2010; }, new("History.ToYear", IssueKind.MustBeAtLeast, 2011m)),
        new CheckCase<GeneralSettings>("a history that ends before it starts", s => { s.History.FromYear = 2010; s.History.ToYear = 2005; }, new("History.ToYear", IssueKind.MustBeAtLeast, 2011m)),
    ];

    public static TheoryData<IEngineSettings> Engines =>
    [
        new CompoundInterestSettings(), new MortgageSettings(), new PensionSettings(), new LoanSettings(), new PlanSettings(),
    ];

    public static TheoryData<IEngineSettings> TaxedEngines =>
        [new CompoundInterestSettings(), new MortgageSettings(), new PensionSettings(), new PlanSettings()];

    [Fact]
    public void The_defaults_are_what_every_engine_started_with()
    {
        var settings = new GeneralSettings();

        settings.Version.ShouldBe(RunnerJson.CurrentVersion);
        settings.StartYear.ShouldBe(2026);
        settings.IncludeRandomRuns.ShouldBeFalse();
        settings.Runs.ShouldBe(RandomScenarioOptions.DefaultRuns);
        settings.Seed.ShouldBe(ScenarioSettings.DefaultSeed);
        settings.PlanRuns.ShouldBe(PlanSettings.DefaultRuns);
        settings.History.Country.ShouldBe(Country.Netherlands);
        settings.History.FromYear.ShouldBeNull();
        settings.History.ToYear.ShouldBeNull();
    }

    [Fact]
    public void The_version_is_two() => RunnerJson.CurrentVersion.ShouldBe(2);

    [Theory]
    [MemberData(nameof(TaxedEngines))]
    public void Every_taxed_engine_starts_with_the_newest_dutch_rules(IEngineSettings engine) =>
        ((ITaxedSettings)engine).TaxRules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));

    [Theory]
    [MemberData(nameof(Engines))]
    public void Every_engine_is_named_after_its_page_and_names_no_settings(IEngineSettings engine)
    {
        engine.Name.ShouldBe(engine.Engine switch
        {
            EngineKind.CompoundInterest => "Compound interest",
            EngineKind.Mortgage => "Mortgage",
            EngineKind.Pension => "Pension",
            EngineKind.Loan => "Loan",
            _ => "Plan",
        });
        engine.InflationSetting.ShouldBeNull();
        (engine as ITaxedSettings)?.TaxSetting.ShouldBeNull();
    }

    [Fact]
    public void The_defaults_have_no_issues() => new GeneralSettings().Check().ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(Checks))]
    public void Check_reports_a_setting_that_breaks_a_rule(CheckCase<GeneralSettings> check)
    {
        var settings = new GeneralSettings();
        check.Change(settings);

        settings.Check().ShouldContain(check.Issue);
    }

    [Fact]
    public void Every_settings_have_a_history_of_their_own() =>
        new GeneralSettings().History.ShouldNotBeSameAs(new GeneralSettings().History);

    [Fact]
    public void A_history_of_a_country_without_figures_is_reported()
    {
        var country = Enum.GetValues<Country>().Except(RateHistory.Countries).Cast<Country?>().FirstOrDefault();
        Assert.SkipWhen(country is null, "Every country has a history.");

        new GeneralSettings { History = new HistoryChoice { Country = country!.Value } }.Check()
            .ShouldContain(new SettingsIssue("History.Country", IssueKind.UnknownReference));
    }

    [Fact]
    public void Any_span_of_two_years_or_more_within_the_figures_is_fine()
    {
        new GeneralSettings { History = new HistoryChoice { FromYear = 1999, ToYear = 2025 } }.Check().ShouldBeEmpty();
        new GeneralSettings { History = new HistoryChoice { FromYear = 2024, ToYear = 2025 } }.Check().ShouldBeEmpty();
        new GeneralSettings { History = new HistoryChoice { Country = Country.Belgium, FromYear = 2010 } }.Check().ShouldBeEmpty();
    }

    [Fact]
    public void Runs_are_not_checked_without_random_futures() =>
        new GeneralSettings { IncludeRandomRuns = false, Runs = 0, PlanRuns = 0 }.Check().ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(Engines))]
    public void ApplyTo_gives_every_engine_the_start_year_and_the_random_futures(IEngineSettings engine)
    {
        Changed().ApplyTo(engine, Inflation(), Tax());

        engine.StartYear.ShouldBe(2031);
        engine.Scenarios.IncludeRandomRuns.ShouldBeTrue();
        engine.Scenarios.Seed.ShouldBe(7);
    }

    [Theory]
    [MemberData(nameof(Engines))]
    public void A_calculator_takes_its_number_of_futures_and_a_plan_the_plans(IEngineSettings engine)
    {
        Changed().ApplyTo(engine, Inflation(), Tax());

        engine.Scenarios.Runs.ShouldBe(engine is PlanSettings ? 150 : 300);
    }

    [Theory]
    [MemberData(nameof(Engines))]
    public void Every_engine_takes_how_the_rates_move_from_its_inflation_setting(IEngineSettings engine)
    {
        Changed().ApplyTo(engine, Inflation(), Tax());

        engine.Scenarios.Movement.ShouldBe(MovementKind.Custom);
        engine.Scenarios.Correlation.ShouldBe(0.3m);
        engine.Scenarios.Persistence.ShouldBe(0.85m);
    }

    [Theory]
    [MemberData(nameof(Engines))]
    public void Every_engine_but_the_loan_takes_the_inflation_range(IEngineSettings engine)
    {
        Changed().ApplyTo(engine, Inflation(), Tax());

        (engine.Inflation.Minimum, engine.Inflation.Maximum).ShouldBe(engine is LoanSettings ? (0.025m, 0.025m) : (0.02m, 0.03m));
    }

    [Theory]
    [MemberData(nameof(TaxedEngines))]
    public void An_engine_that_can_pay_taxes_gets_the_tax_rules(IEngineSettings engine)
    {
        var tax = Tax();

        Changed().ApplyTo(engine, Inflation(), tax);

        var rules = ((ITaxedSettings)engine).TaxRules;
        rules.ShouldNotBeSameAs(tax.Rules);
        rules.ToTaxSystem().ShouldHaveTheRulesOf(tax.Rules.ToTaxSystem());
    }

    [Fact]
    public void An_untaxed_engine_gets_the_tax_rules_too_for_when_it_is_taxed()
    {
        var engine = new CompoundInterestSettings { Taxed = false };

        Changed().ApplyTo(engine, Inflation(), Tax());

        engine.TaxRules.IncomeTax[0].Brackets[0].Rate.ShouldBe(0.5m);
    }

    [Theory]
    [MemberData(nameof(Engines))]
    public void Without_an_inflation_setting_an_engine_keeps_its_inflation_and_movement(IEngineSettings engine)
    {
        engine.Inflation = Samples.Between(0.01m, 0.07m);
        engine.Scenarios = new ScenarioSettings { Movement = MovementKind.Independent, Seed = 1 };

        Changed().ApplyTo(engine, null, Tax());

        (engine.Inflation.Minimum, engine.Inflation.Maximum).ShouldBe((0.01m, 0.07m));
        engine.Scenarios.Movement.ShouldBe(MovementKind.Independent);
        engine.Scenarios.Seed.ShouldBe(7);
    }

    [Theory]
    [MemberData(nameof(TaxedEngines))]
    public void Without_a_tax_setting_an_engine_keeps_its_tax_rules(IEngineSettings engine)
    {
        var taxed = (ITaxedSettings)engine;
        taxed.TaxRules = TaxSystemPresets.Version(Country.Germany, 2025).Rules;

        Changed().ApplyTo(engine, Inflation(), null);

        taxed.TaxRules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.For(Country.Germany, 2025));
    }

    [Fact]
    public void ApplyTo_leaves_the_currency_and_the_names_alone()
    {
        var engine = new MortgageSettings { Name = "Ours", InflationSetting = "Old prices", TaxSetting = "Old rules" };

        Changed().ApplyTo(engine, Inflation(), Tax());

        (engine.Currency, engine.Name, engine.InflationSetting, engine.TaxSetting).ShouldBe((Currency.EUR, "Ours", "Old prices", "Old rules"));
    }

    [Fact]
    public void Applying_the_settings_leaves_the_history_out()
    {
        var settings = new GeneralSettings { History = new HistoryChoice { Country = Country.Belgium, FromYear = 2010 } };
        var engine = new CompoundInterestSettings();

        settings.ApplyTo(engine, Inflation(), Tax());

        RunnerJson.Serialize(engine).ShouldNotContain("history");
    }

    [Theory]
    [MemberData(nameof(Engines))]
    public void An_engine_gets_copies_that_later_changes_dont_reach(IEngineSettings engine)
    {
        var settings = Changed();
        var inflation = Inflation();
        var tax = Tax();
        settings.ApplyTo(engine, inflation, tax);

        inflation.Inflation.Maximum = 0.09m;
        inflation.Persistence = 0.1m;
        settings.Seed = 99;
        tax.Rules.IncomeTax[0].Brackets[0].Rate = 0.1m;

        engine.Inflation.Maximum.ShouldNotBe(0.09m);
        engine.Scenarios.Persistence.ShouldBe(0.85m);
        engine.Scenarios.Seed.ShouldBe(7);
        if (engine is ITaxedSettings taxed)
        {
            taxed.TaxRules.IncomeTax[0].Brackets[0].Rate.ShouldBe(0.5m);
        }
    }

    [Fact]
    public void ApplyTo_leaves_what_belongs_to_the_engine_alone()
    {
        var engine = new MortgageSettings { Amount = 123_456m, Taxed = false, TermYears = 20 };

        Changed().ApplyTo(engine, Inflation(), Tax());

        (engine.Amount, engine.Taxed, engine.TermYears).ShouldBe((123_456m, false, 20));
    }

    [Fact]
    public void ApplyTo_needs_settings_to_apply_to() =>
        Should.Throw<ArgumentNullException>(() => new GeneralSettings().ApplyTo(null!, Inflation(), Tax()));

    /// <summary>Shared settings that differ from every engine's defaults.</summary>
    private static GeneralSettings Changed() => new()
    {
        StartYear = 2031,
        IncludeRandomRuns = true,
        Runs = 300,
        Seed = 7,
        PlanRuns = 150,
    };

    /// <summary>An inflation setting that differs from every engine's defaults.</summary>
    private static InflationSetting Inflation() => new()
    {
        Name = "Sticky prices",
        Inflation = Samples.Between(0.02m, 0.03m),
        Movement = MovementKind.Custom,
        Correlation = 0.3m,
        Persistence = 0.85m,
    };

    /// <summary>A tax setting whose rules differ from every engine's defaults.</summary>
    private static TaxSetting Tax()
    {
        var tax = new TaxSetting { Name = "Mine", Changed = true };
        tax.Rules.IncomeTax[0].Brackets[0].Rate = 0.5m;
        return tax;
    }
}
