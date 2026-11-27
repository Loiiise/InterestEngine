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
    public TaxSystem ToTaxSystem() => throw new NotImplementedException();

    /// <summary>A copy with lists and rules of its own, to edit without changing these rules.</summary>
    public TaxSystemData Copy() => throw new NotImplementedException();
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
}

/// <summary>One bracket as plain values, as <see cref="Bracket"/>.</summary>
public sealed class BracketData
{
    /// <summary>The amount the bracket starts at.</summary>
    public decimal From { get; set; }

    /// <summary>The rate from there up to the next bracket, as a fraction: 0.3575 is 35.75 %.</summary>
    public decimal Rate { get; set; }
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
}

/// <summary>How the amounts of a system follow prices as plain values, as <see cref="Indexation"/>.</summary>
public sealed class IndexationData
{
    /// <summary>How much the amounts grow every year on top of prices, as a fraction; 0 unless set.</summary>
    public decimal AnnualIncrease { get; set; }

    /// <summary>How strongly the amounts follow inflation, from 0 to 1; 1, in full, unless set.</summary>
    public decimal InflationLinkage { get; set; } = 1m;
}
