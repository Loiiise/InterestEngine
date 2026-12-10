namespace InterestEngine.Runner.Tests;

// The settings every calculation shares: their defaults, their checks, and how ApplyTo copies them into a page's settings.
public class GeneralSettingsTests
{
    private const string BrokenRate = "TaxRules.IncomeTax[0].Brackets[1].Rate";

    public static TheoryData<CheckCase<GeneralSettings>> Checks =>
    [
        new CheckCase<GeneralSettings>("a start year too early", s => s.StartYear = SettingsLimits.FirstYear - 1, new("StartYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear)),
        new CheckCase<GeneralSettings>("a start year too late", s => s.StartYear = SettingsLimits.LastYear + 1, new("StartYear", IssueKind.MustBeAtMost, SettingsLimits.LastYear)),
        new CheckCase<GeneralSettings>("a currency that isn't defined", s => s.Currency = (Currency)9, new("Currency", IssueKind.NotDefined)),
        new CheckCase<GeneralSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m), new("Inflation", IssueKind.MaximumBelowMinimum)),
        new CheckCase<GeneralSettings>("no runs", s => s.Scenarios = Samples.Runs(0), new("Scenarios.Runs", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<GeneralSettings>("no runs for a plan", s => { s.Scenarios.IncludeRandomRuns = true; s.PlanRuns = 0; }, new("PlanRuns", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<GeneralSettings>("too few runs for the bands", s => s.Scenarios = Samples.Runs(99), new("Scenarios.Runs", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<GeneralSettings>("too few runs for a plan's bands", s => { s.Scenarios.IncludeRandomRuns = true; s.PlanRuns = 99; }, new("PlanRuns", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<GeneralSettings>("too many runs for a plan", s => { s.Scenarios.IncludeRandomRuns = true; s.PlanRuns = ScenarioSettings.MaximumRuns + 1; }, new("PlanRuns", IssueKind.MustBeAtMost, ScenarioSettings.MaximumRuns)),
        new CheckCase<GeneralSettings>("a kind of choice that isn't defined", s => s.TaxChoice = new TaxChoice { Kind = (TaxChoiceKind)9 }, new("TaxChoice.Kind", IssueKind.NotDefined)),
        new CheckCase<GeneralSettings>("a country that isn't defined", s => s.TaxChoice = TaxChoice.Newest((Country)99), new("TaxChoice.Country", IssueKind.NotDefined)),
        new CheckCase<GeneralSettings>("a year before the first figures", s => s.TaxChoice = TaxChoice.Of(Country.Netherlands, 2000), new("TaxChoice.Year", IssueKind.MustBeAtLeast, 2001m)),
        new CheckCase<GeneralSettings>("a preset of one's own without a name", s => s.TaxChoice = TaxChoice.Own(" "), new("TaxChoice.Name", IssueKind.Required)),
        new CheckCase<GeneralSettings>("tax rules that break a rule", s => s.TaxRules.IncomeTax[0].Brackets[1].Rate = 1.5m, new(BrokenRate, IssueKind.MustBeAtMost, 1m)),
        new CheckCase<GeneralSettings>("no history", s => s.History = null!, new("History", IssueKind.Required)),
        new CheckCase<GeneralSettings>("a history of a country that isn't defined", s => s.History.Country = (Country)99, new("History.Country", IssueKind.NotDefined)),
        new CheckCase<GeneralSettings>("a history from before its figures", s => s.History.FromYear = 1998, new("History.FromYear", IssueKind.MustBeAtLeast, 1999m)),
        new CheckCase<GeneralSettings>("a history until after its figures", s => s.History.ToYear = 2026, new("History.ToYear", IssueKind.MustBeAtMost, 2025m)),
        new CheckCase<GeneralSettings>("a history of one year", s => { s.History.FromYear = 2010; s.History.ToYear = 2010; }, new("History.ToYear", IssueKind.MustBeAtLeast, 2011m)),
        new CheckCase<GeneralSettings>("a history that ends before it starts", s => { s.History.FromYear = 2010; s.History.ToYear = 2005; }, new("History.ToYear", IssueKind.MustBeAtLeast, 2011m)),
    ];

    public static TheoryData<IEngineSettings> Pages =>
    [
        new CompoundInterestSettings(), new MortgageSettings(), new PensionSettings(), new LoanSettings(), new PlanSettings(),
    ];

    public static TheoryData<IEngineSettings> TaxedPages =>
        [new CompoundInterestSettings(), new MortgageSettings(), new PensionSettings(), new PlanSettings()];

    [Fact]
    public void The_defaults_are_what_every_page_started_with()
    {
        var settings = new GeneralSettings();

        settings.Version.ShouldBe(RunnerJson.CurrentVersion);
        settings.StartYear.ShouldBe(2026);
        settings.Currency.ShouldBe(Currency.EUR);
        (settings.Inflation.Minimum, settings.Inflation.Maximum).ShouldBe((0.002m, 0.044m));
        settings.History.Country.ShouldBe(Country.Netherlands);
        settings.History.FromYear.ShouldBeNull();
        settings.History.ToYear.ShouldBeNull();
        settings.Scenarios.IncludeRandomRuns.ShouldBeFalse();
        settings.Scenarios.Runs.ShouldBe(RandomScenarioOptions.DefaultRuns);
        settings.Scenarios.Seed.ShouldBe(ScenarioSettings.DefaultSeed);
        settings.PlanRuns.ShouldBe(PlanSettings.DefaultRuns);
        settings.TaxChoice.ShouldBe(TaxChoice.Newest(Country.Netherlands));
        settings.TaxRulesChanged.ShouldBeFalse();
        settings.TaxRules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));
    }

    [Theory]
    [MemberData(nameof(TaxedPages))]
    public void Every_taxed_page_starts_with_the_newest_dutch_rules(IEngineSettings page) =>
        ((ITaxedSettings)page).TaxRules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));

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
    public void Prices_rise_as_the_dutch_history_suggests_unless_set()
    {
        var suggestion = RateSuggestions.Inflation(new HistoryChoice())!;

        var inflation = new GeneralSettings().Inflation;

        (inflation.Minimum, inflation.Maximum).ShouldBe((suggestion.Minimum, suggestion.Maximum));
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
    public void Applying_the_settings_leaves_the_history_out()
    {
        var settings = new GeneralSettings { History = new HistoryChoice { Country = Country.Belgium, FromYear = 2010 } };
        var page = new CompoundInterestSettings();
        var before = RunnerJson.Serialize(page);

        settings.ApplyTo(page);

        RunnerJson.Serialize(page).ShouldNotContain("history");
        before.ShouldNotContain("history");
    }

    [Fact]
    public void A_country_without_figures_is_not_a_preset()
    {
        var country = Enum.GetValues<Country>().Except(TaxSystemPresets.Countries).Cast<Country?>().FirstOrDefault();
        Assert.SkipWhen(country is null, "Every country has figures.");

        new GeneralSettings { TaxChoice = TaxChoice.Newest(country!.Value) }.Check()
            .ShouldContain(new SettingsIssue("TaxChoice.Country", IssueKind.UnknownReference));
    }

    [Fact]
    public void Values_that_the_choices_ignore_are_not_checked()
    {
        var settings = new GeneralSettings
        {
            Scenarios = new ScenarioSettings { IncludeRandomRuns = false, Runs = 0, Movement = (MovementKind)9 },
            PlanRuns = 0,
            TaxChoice = new TaxChoice { Kind = TaxChoiceKind.Blank, Country = (Country)99, Year = 1, Name = "" },
            TaxRules = new TaxSystemData(),
        };

        settings.Check().ShouldBeEmpty();
    }

    [Fact]
    public void The_name_of_a_country_choice_is_not_checked() =>
        new GeneralSettings { TaxChoice = TaxChoice.Newest(Country.Netherlands) with { Name = "" } }.Check().ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(Pages))]
    public void ApplyTo_gives_every_page_the_start_year_the_currency_and_the_random_futures(IEngineSettings page)
    {
        var settings = Changed();

        settings.ApplyTo(page);

        page.StartYear.ShouldBe(2031);
        page.Currency.ShouldBe(Currency.EUR);
        page.Scenarios.IncludeRandomRuns.ShouldBeTrue();
        page.Scenarios.Seed.ShouldBe(7);
        page.Scenarios.Movement.ShouldBe(MovementKind.Custom);
        page.Scenarios.Correlation.ShouldBe(0.3m);
        page.Scenarios.Persistence.ShouldBe(0.6m);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void A_calculator_takes_its_number_of_futures_and_a_plan_the_plans(IEngineSettings page)
    {
        Changed().ApplyTo(page);

        page.Scenarios.Runs.ShouldBe(page is PlanSettings ? 150 : 300);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void Every_page_but_the_loan_takes_the_inflation_range(IEngineSettings page)
    {
        Changed().ApplyTo(page);

        (page.Inflation.Minimum, page.Inflation.Maximum).ShouldBe(page is LoanSettings ? (0.025m, 0.025m) : (0.02m, 0.03m));
    }

    [Theory]
    [MemberData(nameof(TaxedPages))]
    public void A_page_that_can_pay_taxes_gets_the_tax_rules(IEngineSettings page)
    {
        var settings = Changed();

        settings.ApplyTo(page);

        var rules = ((ITaxedSettings)page).TaxRules;
        rules.ShouldNotBeSameAs(settings.TaxRules);
        rules.ToTaxSystem().ShouldHaveTheRulesOf(settings.TaxRules.ToTaxSystem());
    }

    [Fact]
    public void An_untaxed_page_gets_the_tax_rules_too_for_when_it_is_taxed()
    {
        var page = new CompoundInterestSettings { Taxed = false };

        Changed().ApplyTo(page);

        page.TaxRules.IncomeTax[0].Brackets[0].Rate.ShouldBe(0.5m);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void A_page_gets_copies_that_later_changes_dont_reach(IEngineSettings page)
    {
        var settings = Changed();
        settings.ApplyTo(page);

        settings.Inflation.Maximum = 0.09m;
        settings.Scenarios.Seed = 99;
        settings.TaxRules.IncomeTax[0].Brackets[0].Rate = 0.1m;

        page.Inflation.Maximum.ShouldNotBe(0.09m);
        page.Scenarios.Seed.ShouldBe(7);
        if (page is ITaxedSettings taxed)
        {
            taxed.TaxRules.IncomeTax[0].Brackets[0].Rate.ShouldBe(0.5m);
        }
    }

    [Fact]
    public void ApplyTo_leaves_what_belongs_to_the_page_alone()
    {
        var page = new MortgageSettings { Amount = 123_456m, Taxed = false, TermYears = 20 };

        Changed().ApplyTo(page);

        (page.Amount, page.Taxed, page.TermYears).ShouldBe((123_456m, false, 20));
    }

    [Fact]
    public void ApplyTo_needs_settings_to_apply_to() =>
        Should.Throw<ArgumentNullException>(() => new GeneralSettings().ApplyTo(null!));

    /// <summary>General settings that differ from every page's defaults.</summary>
    private static GeneralSettings Changed()
    {
        var settings = new GeneralSettings
        {
            StartYear = 2031,
            Inflation = Samples.Between(0.02m, 0.03m),
            Scenarios = new ScenarioSettings
            {
                IncludeRandomRuns = true,
                Runs = 300,
                Seed = 7,
                Movement = MovementKind.Custom,
                Correlation = 0.3m,
                Persistence = 0.6m,
            },
            PlanRuns = 150,
        };
        settings.TaxRules.IncomeTax[0].Brackets[0].Rate = 0.5m;
        return settings;
    }
}
