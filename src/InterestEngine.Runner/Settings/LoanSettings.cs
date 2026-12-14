using System.Text.Json.Serialization;
using InterestEngine.Core;
using InterestEngine.Loan;

namespace InterestEngine.Runner;

/// <summary>
/// The settings of the loan page. The defaults are the page's example: €15,000 at 7.9 % a year (the JKP, an effective
/// rate) over 5 years, as an annuity paid every month.
/// </summary>
public sealed class LoanSettings : IEngineSettings
{
    /// <inheritdoc />
    public EngineKind Engine => EngineKind.Loan;

    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <inheritdoc />
    public string Name { get; set; } = "Loan";

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? InflationSetting { get; set; }

    /// <summary>How much is borrowed: the engine's starting amount. Above zero.</summary>
    public decimal Amount { get; set; } = 15_000m;

    /// <summary>The interest per year; fixed unless the advanced settings give it a variation.</summary>
    public RateSetting InterestRate { get; set; } = new() { Minimum = 0.079m, Maximum = 0.079m };

    /// <summary>
    /// How long, in months: the term of an annuity, linear or interest-only loan, and how long a fixed-payment loan is
    /// calculated. Whole years when the loan is paid once a year.
    /// </summary>
    public int TermInMonths { get; set; } = 60;

    /// <summary>How the loan is paid back; an annuity unless set.</summary>
    public LoanRepaymentType RepaymentType { get; set; } = LoanRepaymentType.Annuity;

    /// <summary>The payment every period of a <see cref="LoanRepaymentType.FixedPayment"/> loan; ignored for the others.</summary>
    public decimal? Payment { get; set; }

    /// <summary>How often the loan is paid: every month (the default) or every year.</summary>
    public Period Period { get; set; } = Period.Month;

    /// <summary>How the yearly rate converts to a monthly one; effective (the JKP), the engine's default, unless set.</summary>
    public AnnualRateConvention RateConvention { get; set; } = AnnualRateConvention.Effective;

    /// <summary>Inflation per year, only used to show amounts in today's money.</summary>
    public RateSetting Inflation { get; set; } = new() { Minimum = 0.02m, Maximum = 0.02m };

    /// <inheritdoc />
    public int StartYear { get; set; } = 2026;

    /// <inheritdoc />
    public Currency Currency { get; set; } = Currency.EUR;

    /// <inheritdoc />
    public ScenarioSettings Scenarios { get; set; } = new();

    /// <summary>
    /// The engine's options. A fixed-payment loan gets <see cref="Payment"/> and no term, so it runs until it is paid
    /// off; the other types get the term in periods and no payment.
    /// </summary>
    /// <exception cref="ArgumentException">A setting breaks a rule; <see cref="Check"/> reports it first.</exception>
    public LoanOptions ToOptions()
    {
        var fixedPayment = RepaymentType == LoanRepaymentType.FixedPayment;
        return new LoanOptions
        {
            Period = Period,
            AnnualInterestRate = InterestRate.ToRate(),
            InterestRateConvention = RateConvention,
            AnnualInflationRate = Inflation.ToRate(),
            RepaymentType = RepaymentType,
            TermInPeriods = fixedPayment ? null : TermInPeriods(),
            Payment = fixedPayment ? Payment : null,
            Currency = Currency,
        };
    }

    /// <inheritdoc />
    public bool HasRanges() => !InterestRate.IsFixed || !Inflation.IsFixed;

    /// <inheritdoc />
    /// <remarks>A loan is never taxed on its own.</remarks>
    public bool IsTaxed() => false;

    /// <inheritdoc />
    /// <remarks>The term in months for a monthly loan, in years for a yearly one.</remarks>
    public int PeriodsToCalculate() => TermInPeriods();

    /// <summary>The term in periods: months, or whole years for a yearly loan.</summary>
    private int TermInPeriods() => Period == Period.Year ? TermInMonths / 12 : TermInMonths;

    /// <inheritdoc />
    /// <remarks>
    /// Checks the amount, the term (at least a month, at most <see cref="SettingsLimits.MaximumYears"/> years, whole years
    /// when paid yearly), the payment of a fixed-payment loan, both rates, the start year, the scenarios, and that every
    /// choice is a defined value.
    /// </remarks>
    public IReadOnlyList<SettingsIssue> Check(bool limits = true, IReadOnlyList<Band>? bands = null)
    {
        var issues = new List<SettingsIssue>();
        Checks.Above(issues, nameof(Amount), Amount, 0m);
        Checks.Limited(issues, nameof(TermInMonths), TermInMonths, 1, SettingsLimits.MaximumYears * 12, limits);
        if (Period == Period.Year && TermInMonths % 12 != 0)
        {
            issues.Add(new SettingsIssue(nameof(TermInMonths), IssueKind.MustBeWholeYears));
        }

        if (RepaymentType == LoanRepaymentType.FixedPayment)
        {
            if (Payment is { } payment)
            {
                Checks.Above(issues, nameof(Payment), payment, 0m);
            }
            else
            {
                issues.Add(new SettingsIssue(nameof(Payment), IssueKind.Required));
            }
        }

        issues.AddRange(InterestRate.Check(nameof(InterestRate), limits));
        issues.AddRange(Inflation.Check(nameof(Inflation), limits));
        Checks.Defined(issues, nameof(RepaymentType), RepaymentType);
        Checks.Defined(issues, nameof(Period), Period);
        Checks.Defined(issues, nameof(RateConvention), RateConvention);
        Checks.Year(issues, nameof(StartYear), StartYear, limits);
        Checks.Defined(issues, nameof(Currency), Currency);
        issues.AddRange(Scenarios.Check(nameof(Scenarios), limits, bands));
        return issues;
    }
}
