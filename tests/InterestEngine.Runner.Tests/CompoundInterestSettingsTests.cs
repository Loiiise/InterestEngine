using InterestEngine.CompoundInterest;

namespace InterestEngine.Runner.Tests;

// The settings of the compound interest page: the defaults, the options they give, and the checks.
public class CompoundInterestSettingsTests
{
    public static TheoryData<CheckCase<CompoundInterestSettings>> Checks =>
    [
        new CheckCase<CompoundInterestSettings>("no years", s => s.Years = 0, new("Years", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<CompoundInterestSettings>("too many years", s => s.Years = SettingsLimits.MaximumYears + 1, new("Years", IssueKind.MustBeAtMost, SettingsLimits.MaximumYears)),
        new CheckCase<CompoundInterestSettings>("a period that isn't defined", s => s.Period = (Period)99, new("Period", IssueKind.NotDefined)),
        new CheckCase<CompoundInterestSettings>("a return at -100 %", s => s.Return = Samples.Between(-1m, 0.05m), new("Return", IssueKind.MustBeAbove, -1m)),
        new CheckCase<CompoundInterestSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m), new("Inflation", IssueKind.MaximumBelowMinimum)),
        new CheckCase<CompoundInterestSettings>("a custom increase at -100 %", s => s.ContributionGrowth = new() { Kind = GrowthKind.Custom, AnnualIncrease = -1m }, new("ContributionGrowth.AnnualIncrease", IssueKind.MustBeAbove, -1m)),
        new CheckCase<CompoundInterestSettings>("a custom linkage above one", s => s.ContributionGrowth = new() { Kind = GrowthKind.Custom, InflationLinkage = 1.5m }, new("ContributionGrowth.InflationLinkage", IssueKind.MustBeAtMost, 1m)),
        new CheckCase<CompoundInterestSettings>("a start year too early", s => s.StartYear = SettingsLimits.FirstYear - 1, new("StartYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear)),
        new CheckCase<CompoundInterestSettings>("a start year too late", s => s.StartYear = SettingsLimits.LastYear + 1, new("StartYear", IssueKind.MustBeAtMost, SettingsLimits.LastYear)),
        new CheckCase<CompoundInterestSettings>("no runs", s => s.Scenarios = Samples.Runs(0), new("Scenarios.Runs", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<CompoundInterestSettings>("a timing that isn't defined", s => s.ContributionTiming = (ContributionTiming)9, new("ContributionTiming", IssueKind.NotDefined)),
        new CheckCase<CompoundInterestSettings>("a convention that isn't defined", s => s.RateConvention = (AnnualRateConvention)9, new("RateConvention", IssueKind.NotDefined)),
        new CheckCase<CompoundInterestSettings>("a currency that isn't defined", s => s.Currency = (Currency)9, new("Currency", IssueKind.NotDefined)),
        new CheckCase<CompoundInterestSettings>("taxed with an asset class that isn't defined", s => { s.Taxed = true; s.AssetClass = (AssetClass)9; }, new("AssetClass", IssueKind.NotDefined)),
        new CheckCase<CompoundInterestSettings>("taxed with tax rules that break a rule", s => { s.Taxed = true; s.TaxRules.IncomeTax[0].Brackets[1].Rate = 1.5m; }, new("TaxRules.IncomeTax[0].Brackets[1].Rate", IssueKind.MustBeAtMost, 1m)),
    ];

    // Each is a rule of the engine or of its options, so the page must catch it before the engine sees it.
    public static TheoryData<RuleCase<CompoundInterestSettings>> EngineRules =>
    [
        new RuleCase<CompoundInterestSettings>("no years", s => s.Years = 0),
        new RuleCase<CompoundInterestSettings>("a period that isn't defined", s => s.Period = (Period)99),
        new RuleCase<CompoundInterestSettings>("a return at -100 %", s => s.Return = Samples.Between(-1m, 0.05m)),
        new RuleCase<CompoundInterestSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m)),
        new RuleCase<CompoundInterestSettings>("a custom increase at -100 %", s => s.ContributionGrowth = new() { Kind = GrowthKind.Custom, AnnualIncrease = -1m }),
        new RuleCase<CompoundInterestSettings>("a custom linkage above one", s => s.ContributionGrowth = new() { Kind = GrowthKind.Custom, InflationLinkage = 1.5m }),
        new RuleCase<CompoundInterestSettings>("no runs", s => s.Scenarios.Runs = 0),
        new RuleCase<CompoundInterestSettings>("a custom correlation above one", s => s.Scenarios = new() { IncludeRandomRuns = true, Movement = MovementKind.Custom, Correlation = 1.5m }),
        new RuleCase<CompoundInterestSettings>("a timing that isn't defined", s => s.ContributionTiming = (ContributionTiming)9),
        new RuleCase<CompoundInterestSettings>("a convention that isn't defined", s => s.RateConvention = (AnnualRateConvention)9),
        new RuleCase<CompoundInterestSettings>("taxed with an asset class that isn't defined", s => { s.Taxed = true; s.AssetClass = (AssetClass)9; }),
        new RuleCase<CompoundInterestSettings>("taxed from year 0", s => { s.Taxed = true; s.StartYear = 0; }),
        new RuleCase<CompoundInterestSettings>("taxed with tax rules that break a rule", s => { s.Taxed = true; s.TaxRules.IncomeTax[0].Brackets[1].Rate = 1.5m; }),
    ];

    [Fact]
    public void The_defaults_are_the_pages_example()
    {
        var settings = new CompoundInterestSettings();

        settings.Engine.ShouldBe(EngineKind.CompoundInterest);
        settings.Version.ShouldBe(RunnerJson.CurrentVersion);
        settings.StartingAmount.ShouldBe(10_000m);
        settings.Contribution.ShouldBe(200m);
        settings.Period.ShouldBe(Period.Month);
        settings.Years.ShouldBe(30);
        (settings.Return.Minimum, settings.Return.Maximum).ShouldBe((0.02m, 0.08m));
        (settings.Inflation.Minimum, settings.Inflation.Maximum).ShouldBe((0.01m, 0.03m));
        settings.ContributionGrowth.Kind.ShouldBe(GrowthKind.FollowsInflation);
        settings.Taxed.ShouldBeFalse();
        settings.AssetClass.ShouldBe(AssetClass.Investments);
        settings.StartYear.ShouldBe(2026);
        settings.Currency.ShouldBe(Currency.EUR);
        settings.Scenarios.IncludeRandomRuns.ShouldBeFalse();
        settings.Scenarios.Runs.ShouldBe(1_000);
    }

    [Fact]
    public void The_defaults_match_the_engines_defaults()
    {
        var settings = new CompoundInterestSettings();
        var engine = new CompoundInterestOptions { Period = Period.Month, AnnualInterestRate = Rate.Fixed(0m) };

        settings.RateConvention.ShouldBe(engine.InterestRateConvention);
        settings.ContributionTiming.ShouldBe(engine.ContributionTiming);
        settings.Currency.ShouldBe(engine.Currency);
    }

    [Fact]
    public void The_defaults_have_no_issues() => new CompoundInterestSettings().Check().ShouldBeEmpty();

    [Fact]
    public void Every_setting_lands_in_its_option()
    {
        var options = new CompoundInterestSettings
        {
            Contribution = -150m,
            Period = Period.Year,
            Return = Samples.Between(0.01m, 0.07m),
            Inflation = Samples.Fixed(0.025m),
            RateConvention = AnnualRateConvention.Nominal,
            ContributionTiming = ContributionTiming.End,
        }.ToOptions();

        options.Period.ShouldBe(Period.Year);
        options.Contribution.ShouldBe(-150m);
        options.AnnualInterestRate.ShouldBe(Rate.Range(0.01m, 0.07m));
        options.AnnualInflationRate.ShouldBe(Rate.Fixed(0.025m));
        options.InterestRateConvention.ShouldBe(AnnualRateConvention.Nominal);
        options.ContributionTiming.ShouldBe(ContributionTiming.End);
        options.Currency.ShouldBe(Currency.EUR);
    }

    [Fact]
    public void A_contribution_that_rises_with_prices_follows_all_of_inflation()
    {
        var options = new CompoundInterestSettings().ToOptions();

        options.AnnualContributionIncrease.ShouldBe(0m);
        options.ContributionInflationLinkage.ShouldBe(1m);
    }

    [Fact]
    public void A_contribution_that_stays_the_same_doesnt_grow()
    {
        var options = new CompoundInterestSettings { ContributionGrowth = new() { Kind = GrowthKind.Stays } }.ToOptions();

        options.AnnualContributionIncrease.ShouldBe(0m);
        options.ContributionInflationLinkage.ShouldBe(0m);
    }

    [Fact]
    public void A_custom_growth_gives_its_increase_and_linkage()
    {
        var options = new CompoundInterestSettings
        {
            ContributionGrowth = new() { Kind = GrowthKind.Custom, AnnualIncrease = 0.02m, InflationLinkage = 0.5m },
        }.ToOptions();

        options.AnnualContributionIncrease.ShouldBe(0.02m);
        options.ContributionInflationLinkage.ShouldBe(0.5m);
    }

    [Fact]
    public void An_untaxed_pot_has_no_taxation_and_no_asset_class()
    {
        var options = new CompoundInterestSettings { Taxed = false, AssetClass = AssetClass.Savings }.ToOptions();

        options.Taxation.ShouldBeNull();
        options.AssetClass.ShouldBeNull();
    }

    [Fact]
    public void A_taxed_pot_pays_the_presets_taxes_from_the_start_year_on_its_asset_class()
    {
        var options = new CompoundInterestSettings { Taxed = true, StartYear = 2030, AssetClass = AssetClass.Savings }.ToOptions();

        var taxation = options.Taxation.ShouldNotBeNull();
        taxation.System.ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));
        taxation.StartYear.ShouldBe(2030);
        taxation.Income.ShouldBeEmpty();
        options.AssetClass.ShouldBe(AssetClass.Savings);
    }

    [Fact]
    public void A_monthly_pot_calculates_twelve_periods_a_year() =>
        new CompoundInterestSettings { Years = 30 }.PeriodsToCalculate().ShouldBe(360);

    [Fact]
    public void A_yearly_pot_calculates_one_period_a_year() =>
        new CompoundInterestSettings { Years = 30, Period = Period.Year }.PeriodsToCalculate().ShouldBe(30);

    [Fact]
    public void It_has_ranges_when_the_return_or_inflation_is_a_range()
    {
        new CompoundInterestSettings().HasRanges().ShouldBeTrue();
        new CompoundInterestSettings { Inflation = Samples.Fixed(0.02m) }.HasRanges().ShouldBeTrue();
        new CompoundInterestSettings { Return = Samples.Fixed(0.05m) }.HasRanges().ShouldBeTrue();
        Samples.FixedCompound().HasRanges().ShouldBeFalse();
    }

    [Fact]
    public void It_is_taxed_only_when_the_taxes_are_on()
    {
        new CompoundInterestSettings().IsTaxed().ShouldBeFalse();
        new CompoundInterestSettings { Taxed = true }.IsTaxed().ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(Checks))]
    public void Check_reports_a_setting_that_breaks_a_rule(CheckCase<CompoundInterestSettings> check)
    {
        var settings = new CompoundInterestSettings();
        check.Change(settings);

        settings.Check().ShouldContain(check.Issue);
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_without_the_limits_too(RuleCase<CompoundInterestSettings> rule)
    {
        var settings = new CompoundInterestSettings { Years = 1, Scenarios = Samples.Runs(100) };
        rule.Change(settings);

        settings.Check(limits: false).ShouldNotBeEmpty();
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_by_a_check_first(RuleCase<CompoundInterestSettings> rule)
    {
        var settings = new CompoundInterestSettings { Years = 1, Scenarios = Samples.Runs(100) };
        rule.Change(settings);

        settings.Check().ShouldNotBeEmpty();
        Expect.Rejects(() =>
            new ScenarioCompoundInterestCalculator(
                    settings.ToOptions(),
                    settings.Scenarios.ToRandomSource(),
                    settings.Scenarios.ToRandomOptions())
                .CalculatePeriods(settings.StartingAmount, settings.PeriodsToCalculate()));
    }

    [Fact]
    public void Values_that_the_choices_ignore_are_not_checked() =>
        new CompoundInterestSettings { Taxed = false, AssetClass = (AssetClass)9, TaxRules = new TaxSystemData { IncomeTax = null! } }.Check()
            .ShouldBeEmpty();
}
