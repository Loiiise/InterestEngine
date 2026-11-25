using InterestEngine.Core;
using InterestEngine.Plan;

namespace InterestEngine.Runner;

/// <summary>
/// The settings of the plan page: a household, month by month. A new instance is an empty plan (only the basics);
/// <see cref="Example"/> is the docs' example of saving for a first home.
/// </summary>
/// <remarks>
/// Accounts and milestones carry an id that the rules, the milestones, the cash flow's moments and the withdrawals refer
/// to, so renaming is free. <see cref="UsesOf"/> tells what refers to an item, and <see cref="Remove"/> takes an item out
/// together with what can't stay without it.
/// </remarks>
public sealed class PlanSettings : IEngineSettings
{
    /// <summary>The random runs a plan takes unless set: fewer than an engine page, because a plan month costs more.</summary>
    public const int DefaultRuns = 200;

    /// <inheritdoc />
    public EngineKind Engine => EngineKind.Plan;

    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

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

    /// <summary>The tax system when <see cref="Taxed"/>.</summary>
    public TaxPreset TaxPreset { get; set; } = TaxPreset.Netherlands;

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
    public static PlanSettings Example() => throw new NotImplementedException();

    /// <summary>
    /// The engine's options, with the engine object of every account and milestone by id. A debt becomes a pot below zero
    /// and a repayment rule, which comes before the choices.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// An id doesn't resolve, or a setting breaks a rule; <see cref="Check"/> reports both first.
    /// </exception>
    public PlanMapping Map() => throw new NotImplementedException();

    /// <summary>The engine's options: <see cref="Map"/>'s.</summary>
    /// <exception cref="ArgumentException">
    /// An id doesn't resolve, or a setting breaks a rule; <see cref="Check"/> reports both first.
    /// </exception>
    public PlanOptions ToOptions() => throw new NotImplementedException();

    /// <inheritdoc />
    /// <remarks>Inflation, the cash rate, any account's rate or any mortgage's follow-up rate.</remarks>
    public bool HasRanges() => throw new NotImplementedException();

    /// <inheritdoc />
    public bool IsTaxed() => throw new NotImplementedException();

    /// <inheritdoc />
    /// <remarks>The years times 12: a plan is monthly.</remarks>
    public int PeriodsToCalculate() => throw new NotImplementedException();

    /// <inheritdoc />
    /// <remarks>
    /// Beyond every value, it checks the ids and names (required and unique), that every id refers to an item of the
    /// right kind, that a milestone only waits for an earlier one, the homes and purchases, the rules, and what needs the
    /// taxes or a fiscal partner.
    /// </remarks>
    public IReadOnlyList<SettingsIssue> Check() => throw new NotImplementedException();

    /// <summary>
    /// What refers to an account or milestone: the paths of the references, in the order of the settings (the cash flow,
    /// the milestones, the rules, the withdrawals), such as <c>Rules[0].AccountId</c>, <c>Milestones[1].PaidFromIds</c>,
    /// <c>Incomes[0].Until</c> or <c>Withdrawals</c>. A page lists them before it removes the item.
    /// </summary>
    /// <param name="id">The id of an account or a milestone.</param>
    /// <exception cref="ArgumentNullException"><paramref name="id"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<string> UsesOf(string id) => throw new NotImplementedException();

    /// <summary>
    /// Removes an account or a milestone, and what can't stay without it: the rules that save into it or pay into it go;
    /// its id leaves every list (a goal's pots, the pots a purchase or a rule takes from, the withdrawals), and a goal left
    /// without pots goes too; a moment that waits for a milestone that goes opens up: a start becomes the plan's start and
    /// an end becomes never.
    /// </summary>
    /// <param name="id">The id of an account or a milestone.</param>
    /// <returns>Whether an account or a milestone had the id.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="id"/> is <see langword="null"/>.</exception>
    public bool Remove(string id) => throw new NotImplementedException();

    /// <summary>A new id for an item: the prefix and the lowest number from 1 that no account or milestone uses, such as <c>pot-2</c>.</summary>
    /// <param name="prefix">What the id starts with, such as <c>pot</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="prefix"/> is empty.</exception>
    public string NextId(string prefix) => throw new NotImplementedException();
}
