using System.Globalization;
using InterestEngine.Data;
using InterestEngine.Data.TaxSystems;

namespace InterestEngine.ConsoleApp.Tests.TestSupport;

/// <summary>
/// What the tests expect, worked out without the console app: the plain base of each engine, the website's example, a
/// country's tax rules, and the way the CSV writes a number.
/// </summary>
internal static class Expected
{
    /// <summary>This year on the test clock, the plain base's start year.</summary>
    public const int ThisYear = 2026;

    /// <summary>A fixed rate.</summary>
    public static RateSetting Fixed(decimal rate) => new() { Minimum = rate, Maximum = rate };

    /// <summary>A range of rates.</summary>
    public static RateSetting Range(decimal minimum, decimal maximum) => new() { Minimum = minimum, Maximum = maximum };

    /// <summary>A growth that stays the same.</summary>
    public static GrowthSetting Stays() => new() { Kind = GrowthKind.Stays };

    /// <summary>A growth of a yearly increase and a share of inflation.</summary>
    public static GrowthSetting Custom(decimal increase, decimal linkage = 0m) =>
        new() { Kind = GrowthKind.Custom, AnnualIncrease = increase, InflationLinkage = linkage };

    /// <summary>A country's tax rules from its figures: those of a year, or the newest.</summary>
    public static TaxSystemData Rules(Country country, int? year = null) =>
        TaxFigures.RulesOf(year is { } calendarYear ? TaxChoice.Of(country, calendarYear) : TaxChoice.Newest(country));

    /// <summary>Asserts that two sets of tax rules hold the same values, compared as their JSON.</summary>
    public static void ShouldBeRules(this TaxSystemData actual, TaxSystemData expected) =>
        RunnerJson.Serialize(new TaxSetting { Rules = actual }).ShouldBe(RunnerJson.Serialize(new TaxSetting { Rules = expected }));

    /// <summary>
    /// The rules <c>--tax none</c> runs a plan on when the plan needs taxes: none of the rules that tax, only the limit on
    /// pension deductions (jaarruimte) and how the amounts follow prices, so a contribution without an amount pays the
    /// same room.
    /// </summary>
    public static TaxSystemData RulesThatTaxNothing(TaxSystemData rules)
    {
        var copy = rules.Copy();
        return new() { PensionDeductionLimit = copy.PensionDeductionLimit, AmountsIndexation = copy.AmountsIndexation };
    }

    /// <summary>The plain base of compound interest with its three values: nothing the command doesn't say.</summary>
    public static CompoundInterestSettings Savings(decimal startingAmount, decimal rate, int years) => new()
    {
        StartingAmount = startingAmount,
        Return = Fixed(rate),
        Years = years,
        Contribution = 0m,
        Inflation = Fixed(0m),
        ContributionGrowth = Stays(),
        Taxed = false,
        StartYear = ThisYear,
        Scenarios = new ScenarioSettings(),
    };

    /// <summary>The plain base of the loan with its three values.</summary>
    public static LoanSettings Loan(decimal amount, decimal rate, int termInMonths) => new()
    {
        Amount = amount,
        InterestRate = Fixed(rate),
        TermInMonths = termInMonths,
        Inflation = Fixed(0m),
        StartYear = ThisYear,
        Scenarios = new ScenarioSettings(),
    };

    /// <summary>The plain base of the mortgage with its two values: the rate fixed for the whole term, no home value, untaxed.</summary>
    public static MortgageSettings Mortgage(decimal amount, decimal rate) => new()
    {
        Amount = amount,
        InterestRate = rate,
        FixedRateMonths = null,
        FollowUpRate = null,
        HomeValue = 0m,
        Inflation = Fixed(0m),
        Taxed = false,
        Income = new IncomeSetting(),
        StartYear = ThisYear,
        Scenarios = new ScenarioSettings(),
    };

    /// <summary>The plain base of the pension with its four values: untaxed, without a salary or a state pension.</summary>
    public static PensionSettings Pension(decimal contribution, decimal rate, int savingYears, int payoutYears) => new()
    {
        Contribution = contribution,
        Return = Fixed(rate),
        AccumulationYears = savingYears,
        PayoutYears = payoutYears,
        Salary = 0m,
        Inflation = Fixed(0m),
        ContributionGrowth = Stays(),
        StatePension = 0m,
        Taxed = false,
        StartYear = ThisYear,
        Scenarios = new ScenarioSettings(),
    };

    /// <summary>
    /// The website's example of an engine as a first visitor sees it: its page's example, using the first inflation setting
    /// and tax setting, with the shared settings and theirs.
    /// </summary>
    public static TSettings Example<TSettings>(TSettings settings)
        where TSettings : IEngineSettings
    {
        var examples = SettingsFile.Examples();
        settings.InflationSetting = examples.InflationSettings[0].Name;
        if (settings is ITaxedSettings taxed)
        {
            taxed.TaxSetting = examples.TaxSettings[0].Name;
        }

        examples.Apply(settings);
        return settings;
    }

    /// <summary>Settings as JSON, the way the website stores them.</summary>
    public static string Json(IEngineSettings settings) => settings switch
    {
        CompoundInterestSettings savings => RunnerJson.Serialize(savings),
        LoanSettings loan => RunnerJson.Serialize(loan),
        MortgageSettings mortgage => RunnerJson.Serialize(mortgage),
        PensionSettings pension => RunnerJson.Serialize(pension),
        PlanSettings plan => RunnerJson.Serialize(plan),
        _ => throw new ArgumentException("These aren't the settings of an engine.", nameof(settings)),
    };

    /// <summary>Asserts that settings are of the same engine and hold the same values, compared as their JSON.</summary>
    public static void ShouldBeSettings(this IEngineSettings actual, IEngineSettings expected)
    {
        actual.GetType().ShouldBe(expected.GetType());
        Json(actual).ShouldBe(Json(expected));
    }

    /// <summary>
    /// Asserts that settings run the same: the same engine with the same values, whatever its name and the names of the
    /// settings it took them from.
    /// </summary>
    public static void ShouldRunTheSameAs(this IEngineSettings actual, IEngineSettings expected)
    {
        actual.GetType().ShouldBe(expected.GetType());
        Unnamed(Json(actual)).ShouldBe(Unnamed(Json(expected)));
    }

    private static string Unnamed(string json)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        foreach (var key in new[] { "name", "inflationSetting", "taxSetting" })
        {
            node.Remove(key);
        }

        return node.ToJsonString();
    }

    /// <summary>An amount as the CSV writes it: rounded once to cents, half away from zero, never "-0.00".</summary>
    public static string Cents(decimal amount) => Fixed(amount, 2);

    /// <summary>A rate or the price index as the CSV writes it: rounded once to eight decimals.</summary>
    public static string Rate(decimal rate) => Fixed(rate, 8);

    /// <summary>An amount as the summary writes it: with a comma between thousands, to cents.</summary>
    public static string Money(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero).ToString("N2", CultureInfo.InvariantCulture);

    private static string Fixed(decimal value, int decimals)
    {
        var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        if (rounded == 0m)
        {
            rounded = 0m;
        }

        return rounded.ToString("0." + new string('0', decimals), CultureInfo.InvariantCulture);
    }
}

/// <summary>A flag, or flags, and the change it should make to the settings of the base.</summary>
public sealed record FlagCase<TSettings>(string Name, string[] Args, Action<TSettings> Change)
{
    public override string ToString() => Name;
}

/// <summary>A command refused because a flag wouldn't count, and the same command changed so it does.</summary>
public sealed record RefusalCase(string Name, string Flag, string[] Refused, string[] Accepted)
{
    public override string ToString() => Name;
}
