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
    /// Every part, with items changed from their examples in every value a file carries: two inflation settings, two tax
    /// settings (one with rules of its own, one with a country's figures), and one engine of every kind but the mortgage,
    /// which has two. The engines name different settings; none has taken them yet.
    /// </summary>
    public static SettingsFile Changed() => new()
    {
        ExportedOn = Today,
        General = ChangedGeneral(),
        InflationSettings = [ChangedInflation(), StickyPrices()],
        TaxSettings = [MyRules(), Germany()],
        Engines = new EngineLists
        {
            CompoundInterest = [Named(ChangedCompoundInterest(), "Compound interest", "Dutch history", "My rules")],
            Mortgage =
            [
                Named(ChangedMortgage(), "Mortgage", "Dutch history", "My rules"),
                Named(new MortgageSettings { Amount = 250_000m }, "Mortgage 2", "Sticky high prices", "Germany 2025"),
            ],
            Pension = [Named(ChangedPension(), "Pension", "Sticky high prices", "Germany 2025")],
            Loan = [Named(ChangedLoan(), "Loan", "Sticky high prices", null)],
            Plan = [Named(ChangedPlan(), "Plan", "Dutch history", "My rules")],
        },
    };

    /// <summary>Shared settings changed in every value.</summary>
    public static GeneralSettings ChangedGeneral() => new()
    {
        StartYear = 2027,
        IncludeRandomRuns = true,
        Runs = 300,
        Seed = 9,
        PlanRuns = 150,
        History = new HistoryChoice { Country = Country.Belgium, FromYear = 2005, ToYear = 2020 },
    };

    /// <summary>The standard inflation setting, changed in every value but its name.</summary>
    public static InflationSetting ChangedInflation() => new()
    {
        Inflation = Samples.Between(0.015m, 0.045m),
        Movement = MovementKind.Custom,
        Correlation = 0.3m,
        Persistence = 0.5m,
    };

    /// <summary>A second inflation setting: high prices that stay high.</summary>
    public static InflationSetting StickyPrices() => new()
    {
        Name = "Sticky high prices",
        Inflation = Samples.Between(0.03m, 0.06m),
        Movement = MovementKind.Custom,
        Correlation = 0.5m,
        Persistence = 0.85m,
    };

    /// <summary>
    /// A tax setting of one's own: the Dutch rules of 2026 with the amounts rising by <paramref name="increase"/> a year on
    /// top of inflation, so its rules differ from the country's.
    /// </summary>
    public static TaxSetting MyRules(string name = "My rules", decimal increase = 0.01m)
    {
        var rules = TaxSystemPresets.Version(Country.Netherlands, 2026).Rules.Copy();
        rules.AmountsIndexation.AnnualIncrease = increase;
        return new TaxSetting { Name = name, BasedOn = TaxChoice.Of(Country.Netherlands, 2026), Changed = true, Rules = rules };
    }

    /// <summary>A tax setting with the German figures of 2025, unchanged.</summary>
    public static TaxSetting Germany() => new()
    {
        Name = "Germany 2025",
        BasedOn = TaxChoice.Of(Country.Germany, 2025),
        Rules = TaxSystemPresets.Version(Country.Germany, 2025).Rules,
    };

    /// <summary>An engine with a name, naming the settings given.</summary>
    public static TSettings Named<TSettings>(TSettings engine, string name, string? inflation, string? tax)
        where TSettings : class, IEngineSettings
    {
        engine.Name = name;
        engine.InflationSetting = inflation;
        if (engine is ITaxedSettings taxed)
        {
            taxed.TaxSetting = tax;
        }

        return engine;
    }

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

    /// <summary>An engine of the file as JSON, by the name its kind is written under and its place in that list.</summary>
    public static JsonObject Engine(this JsonObject file, string kind, int index = 0) => file["engines"]![kind]![index]!.AsObject();

    /// <summary>The shared settings of the file as JSON.</summary>
    public static JsonObject General(this JsonObject file) => file["general"]!.AsObject();

    /// <summary>An inflation setting of the file as JSON.</summary>
    public static JsonObject Inflation(this JsonObject file, int index = 0) => file["inflationSettings"]![index]!.AsObject();

    /// <summary>A tax setting of the file as JSON.</summary>
    public static JsonObject Tax(this JsonObject file, int index = 0) => file["taxSettings"]![index]!.AsObject();

    /// <summary>Reads a file from JSON that a test changed.</summary>
    public static SettingsImport Read(JsonNode file) => SettingsFile.Read(file.ToJsonString());

    /// <summary>A file written by version 1 of the format, as the tests keep it (in <c>Version1</c>).</summary>
    public static string Version1(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Version1", name));

    /// <summary>A file written by version 1 of the format, as JSON to change.</summary>
    public static JsonObject Version1Json(string name) => JsonNode.Parse(Version1(name))!.AsObject();

    /// <summary>Settings as their JSON, to compare.</summary>
    public static string Of<TSettings>(TSettings settings)
        where TSettings : class, ISettings => RunnerJson.Serialize(settings);

    /// <summary>An engine's settings as their JSON, whatever their kind; <c>none</c> for none.</summary>
    public static string Of(IEngineSettings? engine) => engine switch
    {
        null => "none",
        CompoundInterestSettings pot => Of(pot),
        MortgageSettings mortgage => Of(mortgage),
        PensionSettings pension => Of(pension),
        LoanSettings loan => Of(loan),
        PlanSettings plan => Of(plan),
        _ => throw new ArgumentException("Not an engine's settings.", nameof(engine)),
    };

    /// <summary>Tax rules as JSON, to compare.</summary>
    public static string Of(TaxSystemData rules) => Of(new TaxSetting { Name = "rules", Rules = rules });

    /// <summary>An engine as it calculates in a file: a copy that has taken its settings there.</summary>
    public static string AsCalculated(this SettingsFile file, IEngineSettings? engine) =>
        engine is null ? "none" : Of(file.Resolve(engine));

    /// <summary>
    /// Whether two files hold the same: the same items, the same shared settings, inflation settings and tax settings, and
    /// engines that calculate the same once they've taken their settings. The day of export isn't compared.
    /// </summary>
    public static void ShouldHoldTheSameAs(this SettingsFile actual, SettingsFile expected)
    {
        actual.Items.ShouldBe(expected.Items);
        (actual.General is null ? "none" : Of(actual.General)).ShouldBe(expected.General is null ? "none" : Of(expected.General));
        actual.InflationSettings.Select(Of).ShouldBe(expected.InflationSettings.Select(Of));
        actual.TaxSettings.Select(Of).ShouldBe(expected.TaxSettings.Select(Of));
        foreach (var kind in Enum.GetValues<EngineKind>())
        {
            actual.Engines.Of(kind).Select(actual.AsCalculated).ShouldBe(expected.Engines.Of(kind).Select(expected.AsCalculated), kind.ToString());
        }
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
