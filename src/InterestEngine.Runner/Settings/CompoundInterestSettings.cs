using System.Text.Json.Serialization;
using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Data.TaxSystems;
using InterestEngine.Tax;

namespace InterestEngine.Runner;

/// <summary>
/// The settings of the compound interest page. The defaults are the page's example: €10,000 now and €200 a month that
/// rises with prices, for 30 years, at 5 % ± 3 percentage points a year with 1–3 % inflation, untaxed.
/// </summary>
public sealed class CompoundInterestSettings : ITaxedSettings
{
    /// <inheritdoc />
    public EngineKind Engine => EngineKind.CompoundInterest;

    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <inheritdoc />
    public string Name { get; set; } = "Compound interest";

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? InflationSetting { get; set; }

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TaxSetting { get; set; }

    /// <summary>What the pot holds at the start ("what you have now"): the engine's starting amount.</summary>
    public decimal StartingAmount { get; set; } = 10_000m;

    /// <summary>What is added every period of the first year ("what you add"); below zero, what is taken out.</summary>
    public decimal Contribution { get; set; } = 200m;

    /// <summary>
    /// How often the contribution comes, and so how the engine runs: <see cref="Period.Month"/> ("a month", the default)
    /// or <see cref="Period.Year"/> ("a year").
    /// </summary>
    public Period Period { get; set; } = Period.Month;

    /// <summary>For how many years, from 1 to <see cref="SettingsLimits.MaximumYears"/>.</summary>
    public int Years { get; set; } = 30;

    /// <summary>The return per year: the expected rate in the essentials, its variation in the advanced settings.</summary>
    public RateSetting Return { get; set; } = new() { Minimum = 0.02m, Maximum = 0.08m };

    /// <summary>Inflation per year, as a range.</summary>
    public RateSetting Inflation { get; set; } = new() { Minimum = 0.01m, Maximum = 0.03m };

    /// <summary>How the contribution changes each year; it rises with prices unless set.</summary>
    public GrowthSetting ContributionGrowth { get; set; } = new();

    /// <summary>Whether the pot pays the taxes on capital (box 3) of <see cref="TaxRules"/>; off unless set.</summary>
    public bool Taxed { get; set; }

    /// <inheritdoc />
    /// <remarks>
    /// <see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/> puts a copy of the rules of the Settings page here. They count only when
    /// <see cref="Taxed"/>.
    /// </remarks>
    public TaxSystemData TaxRules { get; set; } = TaxDefaults.Rules();

    /// <summary>What the pot holds for the taxes on capital when <see cref="Taxed"/>; investments unless set.</summary>
    public AssetClass AssetClass { get; set; } = AssetClass.Investments;

    /// <inheritdoc />
    public int StartYear { get; set; } = 2026;

    /// <inheritdoc />
    public Currency Currency { get; set; } = Currency.EUR;

    /// <summary>How the yearly return converts to a monthly one; effective, the engine's default, unless set.</summary>
    public AnnualRateConvention RateConvention { get; set; } = AnnualRateConvention.Effective;

    /// <summary>When in the period the contribution comes; at the start, the engine's default, unless set.</summary>
    public ContributionTiming ContributionTiming { get; set; } = ContributionTiming.Start;

    /// <inheritdoc />
    public ScenarioSettings Scenarios { get; set; } = new();

    /// <summary>
    /// The engine's options. The contribution's growth becomes <see cref="CompoundInterestOptions.AnnualContributionIncrease"/>
    /// and <see cref="CompoundInterestOptions.ContributionInflationLinkage"/>; when taxed, the taxation has the system of the
    /// system and <see cref="StartYear"/>, and the asset class is set.
    /// </summary>
    /// <exception cref="ArgumentException">A setting breaks a rule; <see cref="Check"/> reports it first.</exception>
    public CompoundInterestOptions ToOptions()
    {
        var growth = ContributionGrowth.ToIndexation();
        return new CompoundInterestOptions
        {
            Period = Period,
            AnnualInterestRate = Return.ToRate(),
            InterestRateConvention = RateConvention,
            AnnualInflationRate = Inflation.ToRate(),
            Contribution = Contribution,
            ContributionTiming = ContributionTiming,
            AnnualContributionIncrease = growth.AnnualIncrease,
            ContributionInflationLinkage = growth.InflationLinkage,
            Taxation = Taxed ? new Taxation { System = TaxRules.ToTaxSystem(), StartYear = StartYear } : null,
            AssetClass = Taxed ? AssetClass : null,
            Currency = Currency,
        };
    }

    /// <inheritdoc />
    public bool HasRanges() => !Return.IsFixed || !Inflation.IsFixed;

    /// <inheritdoc />
    public bool IsTaxed() => Taxed;

    /// <inheritdoc />
    /// <remarks>The years times 12 for a monthly pot, the years for a yearly one.</remarks>
    public int PeriodsToCalculate() => Years * Period.PeriodsPerYear();

    /// <inheritdoc />
    /// <remarks>
    /// Checks the years, the period, both rates, the contribution's growth, the start year, the scenarios, and that every
    /// choice is a defined value. When taxed, it checks the tax rules too (<see cref="TaxRulesChecks"/>).
    /// </remarks>
    public IReadOnlyList<SettingsIssue> Check(bool limits = true, IReadOnlyList<Band>? bands = null)
    {
        var issues = new List<SettingsIssue>();
        Checks.Limited(issues, nameof(Years), Years, 1, SettingsLimits.MaximumYears, limits);
        Checks.Defined(issues, nameof(Period), Period);
        issues.AddRange(Return.Check(nameof(Return), limits));
        issues.AddRange(Inflation.Check(nameof(Inflation), limits));
        issues.AddRange(ContributionGrowth.Check(nameof(ContributionGrowth)));
        if (Taxed)
        {
            Checks.Defined(issues, nameof(AssetClass), AssetClass);
            issues.AddRange(TaxRulesChecks.Check(TaxRules, nameof(TaxRules)));
        }

        Checks.Year(issues, nameof(StartYear), StartYear, limits);
        Checks.Defined(issues, nameof(Currency), Currency);
        Checks.Defined(issues, nameof(RateConvention), RateConvention);
        Checks.Defined(issues, nameof(ContributionTiming), ContributionTiming);
        issues.AddRange(Scenarios.Check(nameof(Scenarios), limits, bands));
        return issues;
    }
}
