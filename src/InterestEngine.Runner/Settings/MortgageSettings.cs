using InterestEngine.Core;
using InterestEngine.Mortgage;

namespace InterestEngine.Runner;

/// <summary>
/// The settings of the mortgage page. The defaults are the page's example: €350,000 as an annuity at 4 %, fixed for 10
/// years and then between 3 % and 6 %, over 30 years, on a home worth €400,000 that rises with prices, with the mortgage
/// interest deduction against a gross income of €65,000.
/// </summary>
public sealed class MortgageSettings : IEngineSettings
{
    /// <inheritdoc />
    public EngineKind Engine => EngineKind.Mortgage;

    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <summary>How much is borrowed in all: the engine's starting amount. The main loan part takes what the additional parts leave.</summary>
    public decimal Amount { get; set; } = 350_000m;

    /// <summary>How the main loan part is paid back; an annuity unless set.</summary>
    public MortgageRepaymentType RepaymentType { get; set; } = MortgageRepaymentType.Annuity;

    /// <summary>The main part's agreed rate per year, for its first fixed-rate period.</summary>
    public decimal InterestRate { get; set; } = 0.04m;

    /// <summary>
    /// The main part's fixed-rate period in months (<i>rentevaste periode</i>): <see langword="null"/> keeps the agreed
    /// rate for the whole term, 1 makes the rate variable.
    /// </summary>
    public int? FixedRateMonths { get; set; } = 120;

    /// <summary>The main part's term in years, from 1 to <see cref="SettingsLimits.MaximumMortgageYears"/>; 30 unless set.</summary>
    public int TermYears { get; set; } = 30;

    /// <summary>
    /// The months in which the main part's interest is deductible; <see langword="null"/> gives the engine's default for
    /// the repayment type.
    /// </summary>
    public int? InterestDeductionMonths { get; set; }

    /// <summary>Other loan parts (<i>leningdelen</i>), each with its own principal.</summary>
    public List<MortgagePartSetting> AdditionalParts { get; set; } = [];

    /// <summary>
    /// The rate a part gets when its fixed-rate period ends (<i>vervolgrente</i>), usually a range;
    /// <see langword="null"/> fixes each part again at its own agreed rate.
    /// </summary>
    public RateSetting? FollowUpRate { get; set; } = new() { Minimum = 0.03m, Maximum = 0.06m };

    /// <summary>What the home is worth in the first year; never negative.</summary>
    public decimal HomeValue { get; set; } = 400_000m;

    /// <summary>How the home's value changes each year; it rises with prices unless set.</summary>
    public GrowthSetting HomeValueGrowth { get; set; } = new();

    /// <summary>Inflation per year, as a range.</summary>
    public RateSetting Inflation { get; set; } = new() { Minimum = 0.01m, Maximum = 0.03m };

    /// <summary>How the yearly rates convert to monthly ones; nominal (÷ 12), as Dutch lenders charge, unless set.</summary>
    public AnnualRateConvention RateConvention { get; set; } = AnnualRateConvention.Nominal;

    /// <summary>Whether the mortgage interest deduction and the imputed rent are settled; on unless set.</summary>
    public bool Taxed { get; set; } = true;

    /// <summary>The tax system when <see cref="Taxed"/>.</summary>
    public TaxPreset TaxPreset { get; set; } = TaxPreset.Netherlands;

    /// <summary>The owner's gross income ("your gross income"), which decides what the deduction is worth.</summary>
    public IncomeSetting Income { get; set; } = new() { Amount = 65_000m };

    /// <summary>The owner's other incomes, if any.</summary>
    public List<IncomeSetting> OtherIncomes { get; set; } = [];

    /// <summary>The first calendar year at the state pension age; <see langword="null"/> for never.</summary>
    public int? StatePensionYear { get; set; }

    /// <inheritdoc />
    public int StartYear { get; set; } = 2026;

    /// <inheritdoc />
    public Currency Currency { get; set; } = Currency.EUR;

    /// <inheritdoc />
    public ScenarioSettings Scenarios { get; set; } = new();

    /// <summary>
    /// The engine's options. The terms become months; when taxed, the taxation has the preset's system,
    /// <see cref="StartYear"/>, the income followed by the other incomes, and the state pension year.
    /// </summary>
    /// <exception cref="ArgumentException">A setting breaks a rule; <see cref="Check"/> reports it first.</exception>
    public MortgageOptions ToOptions() => throw new NotImplementedException();

    /// <inheritdoc />
    /// <remarks>The agreed rates are fixed; only the follow-up rate and inflation can be ranges.</remarks>
    public bool HasRanges() => throw new NotImplementedException();

    /// <inheritdoc />
    public bool IsTaxed() => throw new NotImplementedException();

    /// <inheritdoc />
    /// <remarks>The longest term of the parts, in months.</remarks>
    public int PeriodsToCalculate() => throw new NotImplementedException();

    /// <inheritdoc />
    /// <remarks>
    /// Checks the amount, the agreed rate, the terms, the fixed-rate and deduction months, every additional part and that
    /// together they don't borrow more than the amount, the follow-up rate, inflation, the home value and its growth, the
    /// incomes, the state pension year, the start year, the scenarios, and that every choice is a defined value.
    /// </remarks>
    public IReadOnlyList<SettingsIssue> Check() => throw new NotImplementedException();
}

/// <summary>An additional loan part of a mortgage (<i>leningdeel</i>).</summary>
public sealed class MortgagePartSetting
{
    /// <summary>What the part borrows; above zero.</summary>
    public decimal Principal { get; set; }

    /// <summary>How the part is paid back; an annuity unless set.</summary>
    public MortgageRepaymentType RepaymentType { get; set; } = MortgageRepaymentType.Annuity;

    /// <summary>The part's agreed rate per year, for its first fixed-rate period.</summary>
    public decimal InterestRate { get; set; }

    /// <summary>The part's term in years; 30 unless set.</summary>
    public int TermYears { get; set; } = 30;

    /// <summary>The part's fixed-rate period in months; <see langword="null"/> for the whole term.</summary>
    public int? FixedRateMonths { get; set; }

    /// <summary>The months in which the part's interest is deductible; <see langword="null"/> for the engine's default.</summary>
    public int? InterestDeductionMonths { get; set; }

    /// <summary>The engine's <see cref="MortgagePart"/>, with the term in months.</summary>
    public MortgagePart ToPart() => throw new NotImplementedException();
}
