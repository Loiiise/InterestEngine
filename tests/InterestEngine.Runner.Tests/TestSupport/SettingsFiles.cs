using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using InterestEngine.CompoundInterest;
using InterestEngine.Loan;
using InterestEngine.Mortgage;

namespace InterestEngine.Runner.Tests.TestSupport;

/// <summary>Settings files the tests write, read, compare and import, and ways to look inside them.</summary>
internal static class SettingsFiles
{
    /// <summary>The day the tests export on.</summary>
    public static readonly DateOnly Today = new(2026, 12, 4);

    /// <summary>
    /// Every part, each changed from its example in every value a file carries, with two presets of one's own of which the
    /// shared settings picked one, unchanged.
    /// </summary>
    public static SettingsFile Changed() => new()
    {
        ExportedOn = Today,
        General = ChangedGeneral(),
        TaxPresets = Presets(Preset("My rules"), Preset("Holiday home", 0.02m)),
        CompoundInterest = ChangedCompoundInterest(),
        Mortgage = ChangedMortgage(),
        Pension = ChangedPension(),
        Loan = ChangedLoan(),
        Plan = ChangedPlan(),
    };

    /// <summary>Shared settings changed in every value, with the unchanged rules of the preset "My rules".</summary>
    public static GeneralSettings ChangedGeneral() => new()
    {
        StartYear = 2027,
        Inflation = Samples.Between(0.015m, 0.045m),
        Scenarios = new()
        {
            IncludeRandomRuns = true, Runs = 300, Seed = 9, Movement = MovementKind.Custom, Correlation = 0.3m, Persistence = 0.5m,
        },
        PlanRuns = 150,
        TaxChoice = TaxChoice.Own("My rules"),
        TaxRules = Preset("My rules").Rules,
        History = new HistoryChoice { Country = Country.Belgium, FromYear = 2005, ToYear = 2020 },
    };

    /// <summary>
    /// A preset of one's own: the Dutch rules of 2026 with the amounts rising by <paramref name="increase"/> a year on top
    /// of inflation, so its rules differ from the country's and from a preset with another increase.
    /// </summary>
    public static OwnTaxPreset Preset(string name, decimal increase = 0.01m)
    {
        var rules = TaxSystemPresets.Version(Country.Netherlands, 2026).Rules.Copy();
        rules.AmountsIndexation.AnnualIncrease = increase;
        return new OwnTaxPreset { Name = name, BasedOn = TaxChoice.Of(Country.Netherlands, 2026), Saved = new DateOnly(2026, 11, 30), Rules = rules };
    }

    /// <summary>Presets of one's own, in this order.</summary>
    public static OwnTaxPresets Presets(params OwnTaxPreset[] presets) => new() { Presets = [.. presets] };

    /// <summary>A compound interest pot changed in every value of its own.</summary>
    public static CompoundInterestSettings ChangedCompoundInterest() => new()
    {
        StartingAmount = 2_500m,
        Contribution = -100m,
        Period = Period.Year,
        Years = 12,
        Return = Samples.Between(-0.02m, 0.10m),
        ContributionGrowth = new() { Kind = GrowthKind.Custom, AnnualIncrease = 0.01m, InflationLinkage = 0.25m },
        Taxed = true,
        AssetClass = AssetClass.Savings,
        RateConvention = AnnualRateConvention.Nominal,
        ContributionTiming = ContributionTiming.End,
    };

    /// <summary>A mortgage changed in every value of its own.</summary>
    public static MortgageSettings ChangedMortgage() => new()
    {
        Amount = 300_000m,
        RepaymentType = MortgageRepaymentType.Linear,
        InterestRate = 0.035m,
        FixedRateMonths = 60,
        TermYears = 25,
        InterestDeductionMonths = 240,
        AdditionalParts =
        [
            new() { Principal = 40_000m, RepaymentType = MortgageRepaymentType.Linear, InterestRate = 0.05m, TermYears = 20, FixedRateMonths = 60, InterestDeductionMonths = 120 },
        ],
        FollowUpRate = Samples.Between(0.02m, 0.07m),
        HomeValue = 380_000m,
        HomeValueGrowth = new() { Kind = GrowthKind.Custom, AnnualIncrease = 0.02m, InflationLinkage = 0.5m },
        RateConvention = AnnualRateConvention.Effective,
        Taxed = false,
        Income = new() { Amount = 70_000m, Growth = new() { Kind = GrowthKind.Stays }, FromYear = 2027, UntilYear = 2050 },
        OtherIncomes = [new() { Amount = 4_000m, FromYear = 2030, UntilYear = 2035 }],
        StatePensionYear = 2058,
    };

    /// <summary>A pension changed in every value of its own.</summary>
    public static PensionSettings ChangedPension() => new()
    {
        Contribution = 4_000m,
        AccumulationYears = 20,
        PayoutYears = 15,
        Salary = 55_000m,
        Return = Samples.Between(0.01m, 0.07m),
        ContributionGrowth = new() { Kind = GrowthKind.Stays },
        StatePension = 20_000m,
        StatePensionYear = 2049,
        Taxed = false,
        PensionAccrual = 800m,
        OtherIncomes = [new() { Amount = 1_000m }],
        AlternativeAssetClass = AssetClass.Savings,
        StartingCapital = 5_000m,
    };

    /// <summary>A loan changed in every value of its own.</summary>
    public static LoanSettings ChangedLoan() => new()
    {
        Amount = 9_000m,
        InterestRate = Samples.Between(0.06m, 0.09m),
        TermInMonths = 36,
        RepaymentType = LoanRepaymentType.FixedPayment,
        Payment = 250m,
        Period = Period.Year,
        RateConvention = AnnualRateConvention.Nominal,
    };

    /// <summary>A plan of one's own, unlike the example.</summary>
    public static PlanSettings ChangedPlan() => PlanSamples.Saver(years: 15, runs: 150);

    /// <summary>The file as JSON to look into.</summary>
    public static JsonObject Json(this SettingsFile file) => JsonNode.Parse(file.ToJson())!.AsObject();

    /// <summary>A page of the file as JSON.</summary>
    public static JsonObject Page(this JsonObject file, string name) => file["pages"]![name]!.AsObject();

    /// <summary>The shared settings of the file as JSON.</summary>
    public static JsonObject General(this JsonObject file) => file["general"]!.AsObject();

    /// <summary>Reads a file from JSON that a test changed.</summary>
    public static SettingsImport Read(JsonNode file) => SettingsFile.Read(file.ToJsonString());

    /// <summary>Settings as their JSON, to compare.</summary>
    public static string Of<TSettings>(TSettings settings)
        where TSettings : class, ISettings => RunnerJson.Serialize(settings);

    /// <summary>Tax rules as JSON, to compare.</summary>
    public static string Of(TaxSystemData rules) => Of(Presets(new OwnTaxPreset { Name = "rules", Rules = rules }));

    /// <summary>
    /// A page as it calculates: a copy given the shared settings, so pages compare on what is their own and what they
    /// take from the Settings page alike.
    /// </summary>
    public static string AsCalculated<TSettings>(TSettings? page, GeneralSettings general)
        where TSettings : class, IEngineSettings
    {
        if (page is null)
        {
            return "none";
        }

        var copy = RunnerJson.Deserialize<TSettings>(RunnerJson.Serialize(page));
        general.ApplyTo(copy);
        return RunnerJson.Serialize(copy);
    }

    /// <summary>
    /// Whether two files hold the same: the same parts, the same shared settings and presets, and pages that calculate the
    /// same once given the same shared settings. The day of export isn't compared.
    /// </summary>
    public static void ShouldHoldTheSameAs(this SettingsFile actual, SettingsFile expected)
    {
        actual.Parts.ShouldBe(expected.Parts);
        var general = expected.General ?? new GeneralSettings();
        (actual.General is null ? "none" : Of(actual.General)).ShouldBe(expected.General is null ? "none" : Of(expected.General));
        if (expected.General is not null)
        {
            Of(actual.TaxPresets ?? new OwnTaxPresets()).ShouldBe(Of(expected.TaxPresets ?? new OwnTaxPresets()));
        }

        AsCalculated(actual.CompoundInterest, general).ShouldBe(AsCalculated(expected.CompoundInterest, general));
        AsCalculated(actual.Mortgage, general).ShouldBe(AsCalculated(expected.Mortgage, general));
        AsCalculated(actual.Pension, general).ShouldBe(AsCalculated(expected.Pension, general));
        AsCalculated(actual.Loan, general).ShouldBe(AsCalculated(expected.Loan, general));
        AsCalculated(actual.Plan, general).ShouldBe(AsCalculated(expected.Plan, general));
    }

    /// <summary>JSON compressed as a link carries it, for links the site wouldn't make.</summary>
    public static string LinkOf(string text)
    {
        using var output = new MemoryStream();
        using (var deflate = new DeflateStream(output, CompressionLevel.Fastest))
        {
            deflate.Write(Encoding.UTF8.GetBytes(text));
        }

        return Base64Url(output.ToArray());
    }

    /// <summary>Bytes in base64url, without padding.</summary>
    public static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
