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

    private static TSettings RoundTrips<TSettings>(TSettings settings)
        where TSettings : class, IEngineSettings
    {
        var json = RunnerJson.Serialize(settings);

        var copy = RunnerJson.Deserialize<TSettings>(json);

        copy.ShouldNotBeSameAs(settings);
        RunnerJson.Serialize(copy).ShouldBe(json);
        return copy;
    }
}
