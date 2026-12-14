using System.Text.Json.Serialization;
using InterestEngine.Core;
using InterestEngine.Data.TaxSystems;
using InterestEngine.Mortgage;
using InterestEngine.Tax;

namespace InterestEngine.Runner;

/// <summary>
/// The settings of the plan page: a household, month by month. A new instance is an empty plan (only the basics);
/// <see cref="Example"/> is the docs' example of saving for a first home.
/// </summary>
/// <remarks>
/// Accounts and milestones carry an id that the rules, the milestones, the cash flow's moments and the withdrawals refer
/// to, so renaming is free. <see cref="Map"/> resolves the ids into the engine's options, <see cref="UsesOf"/> tells what
/// refers to an item, and <see cref="Remove"/> takes an item out together with what can't stay without it.
/// </remarks>
public sealed partial class PlanSettings : ITaxedSettings
{
    /// <summary>
    /// The random runs a plan takes, when they are included, unless set: fewer than an engine page, because a plan month
    /// costs more.
    /// </summary>
    public const int DefaultRuns = 200;

    /// <inheritdoc />
    public EngineKind Engine => EngineKind.Plan;

    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <inheritdoc />
    public string Name { get; set; } = "Plan";

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? InflationSetting { get; set; }

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TaxSetting { get; set; }

    /// <inheritdoc />
    public int StartYear { get; set; } = 2026;

    /// <summary>How many years, from 1 to <see cref="SettingsLimits.MaximumYears"/>; 40 unless set.</summary>
    public int Years { get; set; } = 40;

    /// <summary>The cash at the start: the engine's starting amount.</summary>
    public decimal StartingCash { get; set; }

    /// <summary>Inflation per year, shared by every account.</summary>
    public RateSetting Inflation { get; set; } = new() { Minimum = 0.01m, Maximum = 0.03m };

    /// <inheritdoc />
    public Currency Currency { get; set; } = Currency.EUR;

    /// <inheritdoc />
    public ScenarioSettings Scenarios { get; set; } = new() { Runs = DefaultRuns };

    /// <summary>The current account.</summary>
    public CashSetting Cash { get; set; } = new();

    /// <summary>Whether the household's taxes are paid; on unless set.</summary>
    public bool Taxed { get; set; } = true;

    /// <inheritdoc />
    /// <remarks>
    /// <see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/> puts a copy of the rules of the Settings page here. They count only when
    /// <see cref="Taxed"/>.
    /// </remarks>
    public TaxSystemData TaxRules { get; set; } = TaxDefaults.Rules();

    /// <summary>The first taxpayer.</summary>
    public TaxpayerSetting You { get; set; } = new();

    /// <summary>The fiscal partner, taxed under the same system; <see langword="null"/> for none.</summary>
    public TaxpayerSetting? Partner { get; set; }

    /// <summary>
    /// Whether the net income worked out from the taxpayers' gross incomes comes in every month, as one more income; it
    /// needs <see cref="Taxed"/>.
    /// </summary>
    public bool NetIncomeFromTaxation { get; set; }

    /// <summary>Incomes, next to the net income.</summary>
    public List<CashFlowSetting> Incomes { get; set; } = [];

    /// <summary>The rent, paid in months without an own home; <see langword="null"/> for none.</summary>
    public CashFlowSetting? Rent { get; set; }

    /// <summary>The living costs (<i>kosten van levensonderhoud</i>), always paid; <see langword="null"/> for none.</summary>
    public CashFlowSetting? LivingCosts { get; set; }

    /// <summary>Other spending.</summary>
    public List<CashFlowSetting> OtherExpenses { get; set; } = [];

    /// <summary>The pots, loans, debts and pensions, in the order the results list them.</summary>
    public List<AccountSetting> Accounts { get; set; } = [];

    /// <summary>The homes owned from the start, with their mortgages.</summary>
    public List<HomeSetting> Homes { get; set; } = [];

    /// <summary>The milestones, checked every month in this order; a purchase holds the home it buys.</summary>
    public List<MilestoneSetting> Milestones { get; set; } = [];

    /// <summary>The choices of where money goes, taken in this order.</summary>
    public List<RuleSetting> Rules { get; set; } = [];

    /// <summary>The ids of the pots that refill cash when it falls below zero, in order.</summary>
    public List<string> Withdrawals { get; set; } = [];

    /// <summary>
    /// The docs' example: saving for a first home. €10,000 in cash and a gross income of €65,000 that comes in net, rent
    /// and living costs; a savings account, investments, a car loan and a lijfrente; a savings goal of €50,000, then
    /// buying a home of €350,000 with a bank and a family mortgage; and the rules and withdrawals of the docs, over 40 years
    /// with inflation of 1–4 %. Its ids are <c>savings</c>, <c>investments</c>, <c>car-loan</c>, <c>pension</c>,
    /// <c>goal</c> and <c>house</c>.
    /// </summary>
    public static PlanSettings Example() => new()
    {
        StartYear = 2026,
        Years = 40,
        StartingCash = 10_000m,
        Inflation = new() { Minimum = 0.01m, Maximum = 0.04m },
        You = new() { Incomes = [new() { Amount = 65_000m }] },
        NetIncomeFromTaxation = true,
        Rent = new() { Name = "Huur", MonthlyAmount = 1_300m },
        LivingCosts = new() { Name = "Levensonderhoud", MonthlyAmount = 1_500m },
        Accounts =
        [
            new PotSetting
            {
                Id = "savings",
                Name = "Spaarrekening",
                Return = new() { Minimum = 0.01m, Maximum = 0.03m },
                AssetClass = AssetClass.Savings,
            },
            new PotSetting
            {
                Id = "investments",
                Name = "Beleggingen",
                Return = new() { Minimum = -0.02m, Maximum = 0.10m },
                AssetClass = AssetClass.Investments,
            },
            new LoanAccountSetting
            {
                Id = "car-loan",
                Name = "Autolening",
                Principal = 15_000m,
                InterestRate = new() { Minimum = 0.07m, Maximum = 0.07m },
                TermInMonths = 48,
            },
            new PensionAccountSetting
            {
                Id = "pension",
                Name = "Lijfrente",
                Return = new() { Minimum = 0.02m, Maximum = 0.08m },
                AccumulationYears = 30,
                PayoutYears = 20,
            },
        ],
        Milestones =
        [
            new GoalSetting { Id = "goal", Name = "Spaardoel", AccountIds = ["savings"], Amount = 50_000m },
            new PurchaseSetting
            {
                Id = "house",
                Name = "Huis gekocht",
                Home = new()
                {
                    Name = "Huis",
                    Value = 350_000m,
                    YearlyCostShare = 0.01m,
                    Mortgages =
                    [
                        // No principal: it borrows the rest of the price.
                        new() { Name = "Bank", RepaymentType = MortgageRepaymentType.Annuity, InterestRate = 0.04m },
                        new()
                        {
                            Name = "Familielening",
                            Principal = 30_000m,
                            RepaymentType = MortgageRepaymentType.Linear,
                            InterestRate = 0.02m,
                        },
                    ],
                },
                DownPaymentShare = 0.05m,
                CostsShare = 0.04m,
                PaidFromIds = ["savings"],
                NotBefore = At("goal"),
            },
        ],
        Rules =
        [
            new SaveSetting { AccountId = "savings", Until = At("house") },

            // No amount: it pays as much as can be deducted.
            new ContributeSetting { PensionId = "pension", From = At("house"), PaidFromIds = ["investments"] },
            new SaveSetting { AccountId = "investments", From = At("house") },
        ],
        Withdrawals = ["savings", "investments"],
    };

    /// <inheritdoc />
    /// <remarks>Inflation, the cash rate, any account's rate or any mortgage's follow-up rate.</remarks>
    public bool HasRanges() =>
        !Inflation.IsFixed
        || !Cash.InterestRate.IsFixed
        || Accounts.Exists(account => !RateOf(account).IsFixed)
        || AllMortgages().Any(mortgage => mortgage.FollowUpRate is { IsFixed: false });

    /// <inheritdoc />
    public bool IsTaxed() => Taxed;

    /// <inheritdoc />
    /// <remarks>The years times 12: a plan is monthly.</remarks>
    public int PeriodsToCalculate() => Years * 12;

    /// <summary>Every mortgage: those of the homes owned from the start, then those of the purchases, in milestone order.</summary>
    internal IEnumerable<MortgageSetting> AllMortgages() =>
        Homes.SelectMany(home => home.Mortgages)
            .Concat(Milestones.OfType<PurchaseSetting>().SelectMany(purchase => purchase.Home.Mortgages));

    /// <summary>The rate of an account: a pot's or pension's return, a loan's or debt's interest.</summary>
    private static RateSetting RateOf(AccountSetting account) => account switch
    {
        PotSetting pot => pot.Return,
        LoanAccountSetting loan => loan.InterestRate,
        DebtSetting debt => debt.InterestRate,
        PensionAccountSetting pension => pension.Return,
        _ => throw new ArgumentException($"The account \"{account.Name}\" is of a kind the plan doesn't know.", nameof(account)),
    };

    /// <summary>The month a milestone is reached in.</summary>
    private static MomentSetting At(string milestoneId) => new() { Kind = MomentKind.Milestone, MilestoneId = milestoneId };
}
