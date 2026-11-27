using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Data.TaxSystems;

/// <summary>
/// The rules of a tax system as plain values: what a file holds, what a page edits, and what a preset of one's own keeps.
/// <see cref="ToTaxSystem"/> builds the engines' <see cref="TaxSystem"/> from them.
/// </summary>
/// <remarks>
/// <para>
/// Every value can be changed, and any combination can be held, also one the engines would reject, such as a bracket that
/// doesn't yet start above the one before it while it is being typed. <see cref="ToTaxSystem"/> checks them.
/// </para>
/// <para>
/// The members mirror those of <see cref="TaxSystem"/>, which says what each rule means. New data has no rules at all, and
/// its amounts follow prices: a blank system, in which nothing is taxed until rules are added.
/// </para>
/// </remarks>
public sealed class TaxSystemData
{
    /// <summary>The income tax over time, as <see cref="TaxSystem.IncomeTax"/>.</summary>
    public List<IncomeTaxData> IncomeTax { get; set; } = [];

    /// <summary>The income tax from the state pension age on, as <see cref="TaxSystem.IncomeTaxFromStatePensionAge"/>.</summary>
    public List<IncomeTaxData> IncomeTaxFromStatePensionAge { get; set; } = [];

    /// <summary>The own home over time, as <see cref="TaxSystem.OwnHome"/>.</summary>
    public List<OwnHomeData> OwnHome { get; set; } = [];

    /// <summary>The taxes on savings, as <see cref="TaxSystem.Savings"/>.</summary>
    public List<CapitalTaxData> Savings { get; set; } = [];

    /// <summary>The taxes on investments, as <see cref="TaxSystem.Investments"/>.</summary>
    public List<CapitalTaxData> Investments { get; set; } = [];

    /// <summary>The taxes on real estate other than the own home, as <see cref="TaxSystem.RealEstate"/>.</summary>
    public List<CapitalTaxData> RealEstate { get; set; } = [];

    /// <summary>How debts lower the taxes on capital, as <see cref="TaxSystem.Debts"/>.</summary>
    public List<DebtDeductionData> Debts { get; set; } = [];

    /// <summary>
    /// How much of a pension contribution can be deducted, as a formula (<see cref="TaxSystem.PensionDeductionLimit"/>).
    /// <see langword="null"/> (the default) makes every contribution deductible in full; a country without the deduction
    /// has a formula that gives 0.
    /// </summary>
    public PensionDeductionData? PensionDeductionLimit { get; set; }

    /// <summary>How the amounts follow prices, as <see cref="TaxSystem.AmountsIndexation"/>; with inflation unless set.</summary>
    public IndexationData AmountsIndexation { get; set; } = new();

    /// <summary>
    /// Builds the engines' system from these rules. It takes a copy of every value, so changing the data afterwards doesn't
    /// change the system, and it checks the system before returning it.
    /// </summary>
    /// <returns>A new system for every call.</returns>
    /// <exception cref="ArgumentException">
    /// A list, a rule or a bracket list is <see langword="null"/>; brackets don't start at 0 or don't rise; or the system
    /// breaks a rule of <see cref="TaxSystem.Validate"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A value is out of range: those of <see cref="TaxSystem.Validate"/>, a value of the deduction formula that
    /// <see cref="PensionDeductionData"/> rules out, or an indexation that <see cref="Indexation"/> refuses.
    /// </exception>
    public TaxSystem ToTaxSystem()
    {
        var amountsIndexation = AmountsIndexation ?? throw new ArgumentException("How the amounts follow prices is null.");
        var system = new TaxSystem
        {
            IncomeTax = IncomeTaxes(IncomeTax, "income tax rules"),
            IncomeTaxFromStatePensionAge = IncomeTaxes(IncomeTaxFromStatePensionAge, "income tax rules for the state pension age"),
            OwnHome =
            [
                .. Items(OwnHome, "own-home rules").Select(rule => new OwnHomeTax
                {
                    FromYear = rule.FromYear,
                    UntilYear = rule.UntilYear,
                    ImputedRent = ToBrackets(rule.ImputedRent, "an imputed rent"),
                    ExcessImputedRentDeduction = rule.ExcessImputedRentDeduction,
                    MaximumDeductionRate = rule.MaximumDeductionRate,
                }),
            ],
            Savings = CapitalTaxes(Savings, "taxes on savings"),
            Investments = CapitalTaxes(Investments, "taxes on investments"),
            RealEstate = CapitalTaxes(RealEstate, "taxes on real estate"),
            Debts =
            [
                .. Items(Debts, "debt rules").Select(rule => new DebtDeduction
                {
                    FromYear = rule.FromYear,
                    UntilYear = rule.UntilYear,
                    Threshold = rule.Threshold,
                    DeemedReturn = rule.DeemedReturn,
                }),
            ],
            PensionDeductionLimit = PensionDeductionLimit?.ToLimit(),
            AmountsIndexation = new Indexation
            {
                AnnualIncrease = amountsIndexation.AnnualIncrease,
                InflationLinkage = amountsIndexation.InflationLinkage,
            },
        };

        system.Validate();
        return system;
    }

    /// <summary>A copy with lists and rules of its own, to edit without changing these rules.</summary>
    /// <remarks>A list or a rule that is <see langword="null"/> stays so, for <see cref="ToTaxSystem"/> to report.</remarks>
    public TaxSystemData Copy() => new()
    {
        IncomeTax = CopyAll(IncomeTax, rule => rule.Copy()),
        IncomeTaxFromStatePensionAge = CopyAll(IncomeTaxFromStatePensionAge, rule => rule.Copy()),
        OwnHome = CopyAll(OwnHome, rule => rule.Copy()),
        Savings = CopyAll(Savings, rule => rule.Copy()),
        Investments = CopyAll(Investments, rule => rule.Copy()),
        RealEstate = CopyAll(RealEstate, rule => rule.Copy()),
        Debts = CopyAll(Debts, rule => rule.Copy()),
        PensionDeductionLimit = PensionDeductionLimit?.Copy(),
        AmountsIndexation = AmountsIndexation?.Copy()!,
    };

    /// <summary>Copies a list and every item in it, keeping a missing list or item missing.</summary>
    internal static List<T> CopyAll<T>(List<T>? items, Func<T, T> copy)
        where T : class =>
        items is null ? null! : [.. items.Select(item => item is null ? null! : copy(item))];

    /// <summary>The items of a list, after checking that the list and every item in it are there.</summary>
    private static List<T> Items<T>(List<T>? items, string description)
        where T : class
    {
        if (items is null)
        {
            throw new ArgumentException($"The list of {description} is null.");
        }

        if (items.Contains(null!))
        {
            throw new ArgumentException($"One of the {description} is null.");
        }

        return items;
    }

    /// <summary>Brackets from plain values; the constructor checks that they start at 0 and rise.</summary>
    private static Brackets ToBrackets(List<BracketData>? brackets, string description) =>
        new(Items(brackets, $"brackets of {description}").Select(bracket => new Bracket(bracket.From, bracket.Rate)));

    private static IncomeTax[] IncomeTaxes(List<IncomeTaxData>? rules, string description) =>
    [
        .. Items(rules, description).Select(rule => new IncomeTax
        {
            FromYear = rule.FromYear,
            UntilYear = rule.UntilYear,
            Brackets = ToBrackets(rule.Brackets, "an income tax"),
            Credits =
            [
                .. Items(rule.Credits, "tax credits").Select(credit => new TaxCredit
                {
                    Basis = credit.Basis,
                    Amount = credit.Amount,
                    Brackets = ToBrackets(credit.Brackets, "a tax credit"),
                }),
            ],
            Contributions =
            [
                .. Items(rule.Contributions, "social contributions").Select(contribution => new SocialContribution
                {
                    Brackets = ToBrackets(contribution.Brackets, "a social contribution"),
                    DeductibleShare = contribution.DeductibleShare,
                }),
            ],
            IncomeDeductions =
            [
                .. Items(rule.IncomeDeductions, "income deductions").Select(deduction => new IncomeDeduction
                {
                    Amount = deduction.Amount,
                    Brackets = ToBrackets(deduction.Brackets, "an income deduction"),
                }),
            ],
        }),
    ];

    private static CapitalTax[] CapitalTaxes(List<CapitalTaxData>? rules, string description) =>
    [
        .. Items(rules, description).Select(rule => new CapitalTax
        {
            FromYear = rule.FromYear,
            UntilYear = rule.UntilYear,
            Base = rule.Base,
            Allowance = rule.Allowance,
            DeemedReturn = ToBrackets(rule.DeemedReturn, "a deemed return"),
            CounterEvidence = rule.CounterEvidence,
            Brackets = ToBrackets(rule.Brackets, "a capital tax"),
            CarryForwardLosses = rule.CarryForwardLosses,
            LossThreshold = rule.LossThreshold,
        }),
    ];
}

/// <summary>An income tax rule as plain values, as <see cref="Tax.IncomeTax"/>.</summary>
public sealed class IncomeTaxData
{
    /// <summary>The first calendar year it applies in; <see langword="null"/> for no first year.</summary>
    public int? FromYear { get; set; }

    /// <summary>The last calendar year it applies in; <see langword="null"/> for no last year.</summary>
    public int? UntilYear { get; set; }

    /// <summary>The brackets on the taxable income, from 0 up.</summary>
    public List<BracketData> Brackets { get; set; } = [];

    /// <summary>The tax credits.</summary>
    public List<TaxCreditData> Credits { get; set; } = [];

    /// <summary>The social contributions on the own income.</summary>
    public List<SocialContributionData> Contributions { get; set; } = [];

    /// <summary>The deductions that follow from the own income itself.</summary>
    public List<IncomeDeductionData> IncomeDeductions { get; set; } = [];

    /// <summary>A copy with lists and items of its own.</summary>
    internal IncomeTaxData Copy() => new()
    {
        FromYear = FromYear,
        UntilYear = UntilYear,
        Brackets = TaxSystemData.CopyAll(Brackets, bracket => bracket.Copy()),
        Credits = TaxSystemData.CopyAll(Credits, credit => credit.Copy()),
        Contributions = TaxSystemData.CopyAll(Contributions, contribution => contribution.Copy()),
        IncomeDeductions = TaxSystemData.CopyAll(IncomeDeductions, deduction => deduction.Copy()),
    };
}

/// <summary>One bracket as plain values, as <see cref="Bracket"/>.</summary>
public sealed class BracketData
{
    /// <summary>The amount the bracket starts at.</summary>
    public decimal From { get; set; }

    /// <summary>The rate from there up to the next bracket, as a fraction: 0.3575 is 35.75 %.</summary>
    public decimal Rate { get; set; }

    /// <summary>A copy.</summary>
    internal BracketData Copy() => new() { From = From, Rate = Rate };
}

/// <summary>A tax credit as plain values, as <see cref="TaxCredit"/>.</summary>
public sealed class TaxCreditData
{
    /// <summary>What it is called where it applies, such as <c>Arbeidskorting</c>; only for showing it.</summary>
    public string? Name { get; set; }

    /// <summary>The income it builds up and phases out with; the taxable income unless set.</summary>
    public TaxCreditBasis Basis { get; set; } = TaxCreditBasis.TaxableIncome;

    /// <summary>The credit at an income of 0.</summary>
    public decimal Amount { get; set; }

    /// <summary>How the credit changes per euro of income.</summary>
    public List<BracketData> Brackets { get; set; } = [];

    /// <summary>A copy with brackets of its own.</summary>
    internal TaxCreditData Copy() => new()
    {
        Name = Name,
        Basis = Basis,
        Amount = Amount,
        Brackets = TaxSystemData.CopyAll(Brackets, bracket => bracket.Copy()),
    };
}

/// <summary>A social contribution as plain values, as <see cref="SocialContribution"/>.</summary>
public sealed class SocialContributionData
{
    /// <summary>What it is called where it applies, such as <c>Rentenversicherung</c>; only for showing it.</summary>
    public string? Name { get; set; }

    /// <summary>The rates on the own income; a ceiling is a bracket at 0 %.</summary>
    public List<BracketData> Brackets { get; set; } = [];

    /// <summary>The share of the contribution that lowers the taxable income, from 0 to 1.</summary>
    public decimal DeductibleShare { get; set; }

    /// <summary>A copy with brackets of its own.</summary>
    internal SocialContributionData Copy() => new()
    {
        Name = Name,
        Brackets = TaxSystemData.CopyAll(Brackets, bracket => bracket.Copy()),
        DeductibleShare = DeductibleShare,
    };
}

/// <summary>A deduction from the own income as plain values, as <see cref="IncomeDeduction"/>.</summary>
public sealed class IncomeDeductionData
{
    /// <summary>What it is called where it applies, such as <c>Werbungskosten-Pauschbetrag</c>; only for showing it.</summary>
    public string? Name { get; set; }

    /// <summary>A fixed amount.</summary>
    public decimal Amount { get; set; }

    /// <summary>Brackets on the own income, added to the amount.</summary>
    public List<BracketData> Brackets { get; set; } = [];

    /// <summary>A copy with brackets of its own.</summary>
    internal IncomeDeductionData Copy() => new()
    {
        Name = Name,
        Amount = Amount,
        Brackets = TaxSystemData.CopyAll(Brackets, bracket => bracket.Copy()),
    };
}

/// <summary>An own-home rule as plain values, as <see cref="OwnHomeTax"/>.</summary>
public sealed class OwnHomeData
{
    /// <summary>The first calendar year it applies in; <see langword="null"/> for no first year.</summary>
    public int? FromYear { get; set; }

    /// <summary>The last calendar year it applies in; <see langword="null"/> for no last year.</summary>
    public int? UntilYear { get; set; }

    /// <summary>The imputed rent (eigenwoningforfait): brackets on the home value.</summary>
    public List<BracketData> ImputedRent { get; set; } = [];

    /// <summary>The share of the imputed rent above the deductible interest that is deducted again (Wet Hillen), from 0 to 1.</summary>
    public decimal ExcessImputedRentDeduction { get; set; }

    /// <summary>The highest rate a deduction for the own home saves; <see langword="null"/> for no maximum.</summary>
    public decimal? MaximumDeductionRate { get; set; }

    /// <summary>A copy with brackets of its own.</summary>
    internal OwnHomeData Copy() => new()
    {
        FromYear = FromYear,
        UntilYear = UntilYear,
        ImputedRent = TaxSystemData.CopyAll(ImputedRent, bracket => bracket.Copy()),
        ExcessImputedRentDeduction = ExcessImputedRentDeduction,
        MaximumDeductionRate = MaximumDeductionRate,
    };
}

/// <summary>A tax on capital as plain values, as <see cref="CapitalTax"/>.</summary>
public sealed class CapitalTaxData
{
    /// <summary>The first calendar year it applies in; <see langword="null"/> for no first year.</summary>
    public int? FromYear { get; set; }

    /// <summary>The last calendar year it applies in; <see langword="null"/> for no last year.</summary>
    public int? UntilYear { get; set; }

    /// <summary>What it taxes; wealth unless set.</summary>
    public CapitalTaxBase Base { get; set; }

    /// <summary>The part that stays untaxed.</summary>
    public decimal Allowance { get; set; }

    /// <summary>The deemed return, for <see cref="CapitalTaxBase.DeemedReturn"/> only.</summary>
    public List<BracketData> DeemedReturn { get; set; } = [];

    /// <summary>Whether a lower actual return is taxed instead, for <see cref="CapitalTaxBase.DeemedReturn"/> only.</summary>
    public bool CounterEvidence { get; set; }

    /// <summary>The tariff.</summary>
    public List<BracketData> Brackets { get; set; } = [];

    /// <summary>Whether losses are carried forward, for the actual return and realized gains only.</summary>
    public bool CarryForwardLosses { get; set; }

    /// <summary>The part of a year's loss that isn't carried forward.</summary>
    public decimal LossThreshold { get; set; }

    /// <summary>A copy with brackets of its own.</summary>
    internal CapitalTaxData Copy() => new()
    {
        FromYear = FromYear,
        UntilYear = UntilYear,
        Base = Base,
        Allowance = Allowance,
        DeemedReturn = TaxSystemData.CopyAll(DeemedReturn, bracket => bracket.Copy()),
        CounterEvidence = CounterEvidence,
        Brackets = TaxSystemData.CopyAll(Brackets, bracket => bracket.Copy()),
        CarryForwardLosses = CarryForwardLosses,
        LossThreshold = LossThreshold,
    };
}

/// <summary>A rule on debts as plain values, as <see cref="DebtDeduction"/>.</summary>
public sealed class DebtDeductionData
{
    /// <summary>The first calendar year it applies in; <see langword="null"/> for no first year.</summary>
    public int? FromYear { get; set; }

    /// <summary>The last calendar year it applies in; <see langword="null"/> for no last year.</summary>
    public int? UntilYear { get; set; }

    /// <summary>The part of the debts that doesn't count against the capital (schuldendrempel).</summary>
    public decimal Threshold { get; set; }

    /// <summary>The deemed return on the debts above the threshold.</summary>
    public decimal DeemedReturn { get; set; }

    /// <summary>A copy.</summary>
    internal DebtDeductionData Copy() => new()
    {
        FromYear = FromYear,
        UntilYear = UntilYear,
        Threshold = Threshold,
        DeemedReturn = DeemedReturn,
    };
}

/// <summary>How the amounts of a system follow prices as plain values, as <see cref="Indexation"/>.</summary>
public sealed class IndexationData
{
    /// <summary>How much the amounts grow every year on top of prices, as a fraction; 0 unless set.</summary>
    public decimal AnnualIncrease { get; set; }

    /// <summary>How strongly the amounts follow inflation, from 0 to 1; 1, in full, unless set.</summary>
    public decimal InflationLinkage { get; set; } = 1m;

    /// <summary>A copy.</summary>
    internal IndexationData Copy() => new() { AnnualIncrease = AnnualIncrease, InflationLinkage = InflationLinkage };
}
