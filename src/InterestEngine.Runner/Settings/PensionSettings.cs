using System.Text.Json.Serialization;
using InterestEngine.Core;
using InterestEngine.Data.TaxSystems;
using InterestEngine.Pension;
using InterestEngine.Tax;

namespace InterestEngine.Runner;

/// <summary>
/// The settings of the pension page. The defaults are the page's example: €5,000 a year that rises with prices, for 25
/// years and then 20 years of payouts, at 5 % ± 3 percentage points with 1–3 % inflation, with the Dutch taxes on a
/// salary of €60,000 until retirement and a state pension of €19,500 from then on.
/// </summary>
public sealed class PensionSettings : ITaxedSettings
{
    /// <inheritdoc />
    public EngineKind Engine => EngineKind.Pension;

    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <inheritdoc />
    public string Name { get; set; } = "Pension";

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? InflationSetting { get; set; }

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TaxSetting { get; set; }

    /// <summary>What is put in in the first year ("what you put in each year"); never negative.</summary>
    public decimal Contribution { get; set; } = 5_000m;

    /// <summary>The years of saving ("years until you retire"), from 0 to <see cref="SettingsLimits.MaximumYears"/>.</summary>
    public int AccumulationYears { get; set; } = 25;

    /// <summary>The years of payouts, from 1 to <see cref="SettingsLimits.MaximumYears"/>.</summary>
    public int PayoutYears { get; set; } = 20;

    /// <summary>
    /// The gross salary per year ("your gross income now"), earned until retirement: from the start until the year
    /// before <see cref="RetirementYear"/>. It rises with prices.
    /// </summary>
    public decimal Salary { get; set; } = 60_000m;

    /// <summary>The return per year on both routes.</summary>
    public RateSetting Return { get; set; } = new() { Minimum = 0.02m, Maximum = 0.08m };

    /// <summary>Inflation per year, as a range.</summary>
    public RateSetting Inflation { get; set; } = new() { Minimum = 0.01m, Maximum = 0.03m };

    /// <summary>How what is put in changes each year; it rises with prices unless set.</summary>
    public GrowthSetting ContributionGrowth { get; set; } = new();

    /// <summary>The state pension (AOW) per year, in money of the first year, from <see cref="StatePensionYear"/> on. It rises with prices.</summary>
    public decimal StatePension { get; set; } = 19_500m;

    /// <summary>
    /// The first calendar year at the state pension age: the state pension starts and the tax rates change.
    /// <see langword="null"/> takes <see cref="RetirementYear"/>.
    /// </summary>
    public int? StatePensionYear { get; set; }

    /// <summary>Whether the Dutch tax treatment applies; on unless set. Without it both routes come out the same.</summary>
    public bool Taxed { get; set; } = true;

    /// <inheritdoc />
    /// <remarks>
    /// <see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/> puts a copy of the rules of the Settings page here. They count only when
    /// <see cref="Taxed"/>.
    /// </remarks>
    public TaxSystemData TaxRules { get; set; } = TaxDefaults.Rules();

    /// <summary>Pension built up elsewhere each year (factor A), which lowers the room to deduct (<i>jaarruimte</i>).</summary>
    public decimal PensionAccrual { get; set; }

    /// <summary>Other incomes, if any.</summary>
    public List<IncomeSetting> OtherIncomes { get; set; } = [];

    /// <summary>What investing it yourself holds for the taxes on capital; investments unless set.</summary>
    public AssetClass AlternativeAssetClass { get; set; } = AssetClass.Investments;

    /// <summary>What is saved already ("already saved"): the engine's starting amount. Never negative.</summary>
    public decimal StartingCapital { get; set; }

    /// <inheritdoc />
    public int StartYear { get; set; } = 2026;

    /// <inheritdoc />
    public Currency Currency { get; set; } = Currency.EUR;

    /// <inheritdoc />
    public ScenarioSettings Scenarios { get; set; } = new();

    /// <summary>The calendar year of the first payout year: <see cref="StartYear"/> plus <see cref="AccumulationYears"/>.</summary>
    public int RetirementYear() => StartYear + AccumulationYears;

    /// <summary>
    /// The engine's options. When taxed, the taxation has the system of the <see cref="TaxRules"/>, <see cref="StartYear"/>, the salary until
    /// the year before retirement, the state pension from the state pension year, the other incomes, the state pension
    /// year and the pension accrual.
    /// </summary>
    /// <exception cref="ArgumentException">A setting breaks a rule; <see cref="Check"/> reports it first.</exception>
    public PensionOptions ToOptions()
    {
        var growth = ContributionGrowth.ToIndexation();
        return new PensionOptions
        {
            AnnualInterestRate = Return.ToRate(),
            AnnualInflationRate = Inflation.ToRate(),
            AccumulationYears = AccumulationYears,
            PayoutYears = PayoutYears,
            Contribution = Contribution,
            AnnualContributionIncrease = growth.AnnualIncrease,
            ContributionInflationLinkage = growth.InflationLinkage,
            Taxation = Taxed ? ToTaxation() : null,
            AlternativeAssetClass = AlternativeAssetClass,
            Currency = Currency,
        };
    }

    /// <inheritdoc />
    public bool HasRanges() => !Return.IsFixed || !Inflation.IsFixed;

    /// <inheritdoc />
    public bool IsTaxed() => Taxed;

    /// <inheritdoc />
    /// <remarks>The years of saving plus the years of payouts.</remarks>
    public int PeriodsToCalculate() => AccumulationYears + PayoutYears;

    /// <summary>The owner's taxes: the salary until retirement, the state pension from its year on, and the other incomes.</summary>
    private Taxation ToTaxation()
    {
        var retirementYear = RetirementYear();
        var statePensionYear = StatePensionYear ?? retirementYear;
        return new Taxation
        {
            System = TaxRules.ToTaxSystem(),
            StartYear = StartYear,
            Income =
            [
                new Income { Amount = Salary, UntilYear = retirementYear - 1, Currency = Currency },
                new Income { Amount = StatePension, FromYear = statePensionYear, Currency = Currency },
                .. OtherIncomes.Select(income => income.ToIncome(Currency)),
            ],
            StatePensionYear = statePensionYear,
            PensionAccrual = PensionAccrual,
        };
    }

    /// <inheritdoc />
    /// <remarks>
    /// Checks the contribution, the years, the salary, both rates, the contribution's growth, the state pension and its
    /// year, the pension accrual, the other incomes, what is saved already, the start year, the scenarios, and that every
    /// choice is a defined value. When taxed, it checks the tax rules too (<see cref="TaxRulesChecks"/>).
    /// </remarks>
    public IReadOnlyList<SettingsIssue> Check(bool limits = true, IReadOnlyList<Band>? bands = null)
    {
        var issues = new List<SettingsIssue>();
        Checks.AtLeast(issues, nameof(Contribution), Contribution, 0m);
        Checks.Limited(issues, nameof(AccumulationYears), AccumulationYears, 0, SettingsLimits.MaximumYears, limits);
        Checks.Limited(issues, nameof(PayoutYears), PayoutYears, 1, SettingsLimits.MaximumYears, limits);
        Checks.AtLeast(issues, nameof(StartingCapital), StartingCapital, 0m);
        issues.AddRange(Return.Check(nameof(Return), limits));
        issues.AddRange(Inflation.Check(nameof(Inflation), limits));
        issues.AddRange(ContributionGrowth.Check(nameof(ContributionGrowth)));
        if (Taxed)
        {
            issues.AddRange(TaxRulesChecks.Check(TaxRules, nameof(TaxRules)));
            Checks.AtLeast(issues, nameof(Salary), Salary, 0m);
            Checks.AtLeast(issues, nameof(StatePension), StatePension, 0m);
            Checks.Year(issues, nameof(StatePensionYear), StatePensionYear, limits);
            Checks.AtLeast(issues, nameof(PensionAccrual), PensionAccrual, 0m);
            for (var index = 0; index < OtherIncomes.Count; index++)
            {
                issues.AddRange(OtherIncomes[index].Check(Checks.Item(nameof(OtherIncomes), index), limits));
            }
        }

        Checks.Defined(issues, nameof(AlternativeAssetClass), AlternativeAssetClass);
        Checks.Year(issues, nameof(StartYear), StartYear, limits);
        Checks.Defined(issues, nameof(Currency), Currency);
        issues.AddRange(Scenarios.Check(nameof(Scenarios), limits, bands));
        return issues;
    }
}
