using System.Text.Json;
using InterestEngine.CompoundInterest;
using InterestEngine.Loan;
using InterestEngine.Mortgage;

namespace InterestEngine.Runner.Tests;

// Settings as JSON: what the browser remembers, and later what export and import use.
public class RunnerJsonTests
{
    [Fact]
    public void The_example_settings_of_every_page_survive_a_round_trip()
    {
        RoundTrips(new CompoundInterestSettings());
        RoundTrips(new LoanSettings());
        RoundTrips(new MortgageSettings());
        RoundTrips(new PensionSettings());
    }

    [Fact]
    public void Changed_compound_interest_settings_survive_a_round_trip()
    {
        var settings = new CompoundInterestSettings
        {
            StartingAmount = 2_500m,
            Contribution = -100m,
            Period = Period.Year,
            Years = 12,
            Return = Samples.Between(-0.02m, 0.10m),
            ContributionGrowth = new() { Kind = GrowthKind.Custom, AnnualIncrease = 0.01m, InflationLinkage = 0.25m },
            Taxed = true,
            AssetClass = AssetClass.Savings,
            ContributionTiming = ContributionTiming.End,
            Scenarios = new() { IncludeRandomRuns = true, Runs = 300, Seed = -9, Movement = MovementKind.Custom, Correlation = -0.2m, Persistence = 0.5m },
        };

        var copy = RoundTrips(settings);

        copy.Return.Minimum.ShouldBe(-0.02m);
        copy.ContributionGrowth.InflationLinkage.ShouldBe(0.25m);
        copy.Scenarios.IncludeRandomRuns.ShouldBeTrue();
        copy.Scenarios.Seed.ShouldBe(-9);
    }

    [Fact]
    public void Changed_mortgage_settings_survive_a_round_trip()
    {
        var settings = new MortgageSettings
        {
            FixedRateMonths = null,
            FollowUpRate = null,
            AdditionalParts = [new() { Principal = 40_000m, RepaymentType = MortgageRepaymentType.Linear, InterestRate = 0.05m, FixedRateMonths = 60 }],
            OtherIncomes = [new() { Amount = 4_000m, FromYear = 2030, UntilYear = 2035 }],
            StatePensionYear = 2058,
        };

        var copy = RoundTrips(settings);

        copy.FollowUpRate.ShouldBeNull();
        copy.AdditionalParts.Single().Principal.ShouldBe(40_000m);
        copy.OtherIncomes.Single().UntilYear.ShouldBe(2035);
    }

    [Fact]
    public void Changed_pension_and_loan_settings_survive_a_round_trip()
    {
        RoundTrips(new PensionSettings { StatePensionYear = 2049, PensionAccrual = 800m, OtherIncomes = [new() { Amount = 1m }], Taxed = false });
        RoundTrips(new LoanSettings { RepaymentType = LoanRepaymentType.FixedPayment, Payment = 250m, Period = Period.Year, TermInMonths = 36 });
    }

    [Fact]
    public void The_json_carries_the_version_of_its_format() =>
        RunnerJson.Serialize(new LoanSettings()).ShouldContain($"\"version\":{RunnerJson.CurrentVersion}");

    [Fact]
    public void Choices_are_written_by_name() =>
        RunnerJson.Serialize(new LoanSettings()).ShouldContain("\"repaymentType\":\"Annuity\"");

    [Fact]
    public void What_is_worked_out_is_left_out()
    {
        var json = RunnerJson.Serialize(new CompoundInterestSettings());

        json.ShouldNotContain("expected", Case.Insensitive);
        json.ShouldNotContain("variation", Case.Insensitive);
        json.ShouldNotContain("isFixed", Case.Insensitive);
    }

    [Fact]
    public void Settings_missing_from_the_json_keep_their_defaults()
    {
        var settings = RunnerJson.Deserialize<LoanSettings>($"{{\"version\":{RunnerJson.CurrentVersion},\"amount\":9000}}");

        settings.Amount.ShouldBe(9_000m);
        settings.TermInMonths.ShouldBe(60);
    }

    [Fact]
    public void A_later_version_is_not_read() =>
        Test.Throws<NotSupportedException>(() =>
            RunnerJson.Deserialize<LoanSettings>($"{{\"version\":{RunnerJson.CurrentVersion + 1}}}"));

    [Fact]
    public void Json_that_isnt_settings_is_not_read() =>
        Test.Throws<JsonException>(() => RunnerJson.Deserialize<LoanSettings>("[1, 2]"));

    [Fact]
    public void Nothing_is_neither_written_nor_read()
    {
        Test.Throws<ArgumentNullException>(() => RunnerJson.Serialize<LoanSettings>(null!));
        Test.Throws<ArgumentNullException>(() => RunnerJson.Deserialize<LoanSettings>(null!));
    }

    [Fact]
    public void The_general_settings_survive_a_round_trip()
    {
        var settings = new GeneralSettings
        {
            StartYear = 2030,
            IncludeRandomRuns = true,
            Runs = 500,
            Seed = 3,
            PlanRuns = 80,
            History = new HistoryChoice { Country = Country.Belgium, FromYear = 2005, ToYear = 2020 },
        };

        var copy = RoundTrips(settings);

        (copy.StartYear, copy.IncludeRandomRuns, copy.Runs, copy.Seed, copy.PlanRuns).ShouldBe((2030, true, 500, 3, 80));
        (copy.History.Country, copy.History.FromYear, copy.History.ToYear).ShouldBe((Country.Belgium, 2005, 2020));
    }

    [Fact]
    public void The_general_settings_hold_nothing_an_engine_takes_from_its_own_settings()
    {
        var json = RunnerJson.Serialize(new GeneralSettings());

        foreach (var name in new[] { "currency", "inflation", "scenarios", "movement", "taxChoice", "taxRules", "taxRulesChanged" })
        {
            json.ShouldNotContain($"\"{name}\"");
        }
    }

    [Fact]
    public void An_inflation_setting_survives_a_round_trip()
    {
        var setting = new InflationSetting
        {
            Name = "Sticky high prices",
            Inflation = Samples.Between(0.03m, 0.06m),
            Movement = MovementKind.Custom,
            Correlation = 0.5m,
            Persistence = 0.85m,
        };

        var copy = RoundTrips(setting);

        (copy.Name, copy.Inflation.Minimum, copy.Inflation.Maximum).ShouldBe(("Sticky high prices", 0.03m, 0.06m));
        (copy.Movement, copy.Correlation, copy.Persistence).ShouldBe((MovementKind.Custom, 0.5m, 0.85m));
    }

    [Fact]
    public void A_tax_setting_survives_a_round_trip()
    {
        var setting = new TaxSetting
        {
            Name = "Mine",
            BasedOn = TaxChoice.Of(Country.Netherlands, 2025),
            Changed = true,
            Rules = TaxSystemPresets.Version(Country.Netherlands, 2025).Rules,
        };
        setting.Rules.Savings[0].Allowance = 1m;
        setting.Rules.IncomeTax[0].Contributions.Add(new SocialContributionData
        {
            Name = "Premie",
            Brackets = [new BracketData { Rate = 0.1m }],
            DeductibleShare = 0.5m,
        });

        var copy = RoundTrips(setting);

        (copy.Name, copy.BasedOn, copy.Changed).ShouldBe(("Mine", TaxChoice.Of(Country.Netherlands, 2025), true));
        copy.Rules.Savings[0].Allowance.ShouldBe(1m);
        copy.Rules.IncomeTax[0].Contributions[0].Name.ShouldBe("Premie");
    }

    [Fact]
    public void An_engines_name_and_settings_survive_a_round_trip()
    {
        var copy = RoundTrips(new MortgageSettings { Name = "Mortgage 2", InflationSetting = "Sticky high prices", TaxSetting = "Germany 2025" });

        (copy.Name, copy.InflationSetting, copy.TaxSetting).ShouldBe(("Mortgage 2", "Sticky high prices", "Germany 2025"));
        RoundTrips(new LoanSettings { Name = "Car", InflationSetting = "Dutch history" }).Name.ShouldBe("Car");
    }

    [Fact]
    public void Settings_an_engine_doesnt_name_arent_written()
    {
        var json = RunnerJson.Serialize(new MortgageSettings());

        json.ShouldContain("\"name\":\"Mortgage\"");
        json.ShouldNotContain("inflationSetting");
        json.ShouldNotContain("taxSetting");
        RunnerJson.Serialize(new LoanSettings { InflationSetting = "Dutch history" }).ShouldNotContain("taxSetting");
    }

    [Fact]
    public void General_settings_remembered_before_the_history_read_with_the_dutch_history()
    {
        var settings = RunnerJson.Deserialize<GeneralSettings>($"{{\"version\":{RunnerJson.CurrentVersion},\"startYear\":2030}}");

        settings.StartYear.ShouldBe(2030);
        (settings.History.Country, settings.History.FromYear, settings.History.ToYear).ShouldBe((Country.Netherlands, (int?)null, (int?)null));
    }

    [Fact]
    public void The_history_is_written_by_name()
    {
        var json = RunnerJson.Serialize(new GeneralSettings { History = new HistoryChoice { Country = Country.Belgium } });

        json.ShouldContain("\"history\":{\"country\":\"Belgium\"");
    }

    [Fact]
    public void A_page_remembered_before_the_tax_rules_reads_with_the_newest_dutch_rules()
    {
        var page = RunnerJson.Deserialize<MortgageSettings>(
            "{\"version\":1,\"taxed\":true,\"taxPreset\":\"Netherlands\",\"amount\":250000}");

        page.Amount.ShouldBe(250_000m);
        page.TaxRules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));
    }

    [Fact]
    public void A_later_version_of_the_general_settings_is_not_read() =>
        Test.Throws<NotSupportedException>(() =>
            RunnerJson.Deserialize<GeneralSettings>($"{{\"version\":{RunnerJson.CurrentVersion + 1}}}"));

    private static TSettings RoundTrips<TSettings>(TSettings settings)
        where TSettings : class, ISettings
    {
        var json = RunnerJson.Serialize(settings);

        var copy = RunnerJson.Deserialize<TSettings>(json);

        copy.ShouldNotBeSameAs(settings);
        RunnerJson.Serialize(copy).ShouldBe(json);
        return copy;
    }
}
