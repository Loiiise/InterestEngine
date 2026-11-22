using InterestEngine.Core;

namespace InterestEngine.Tax;

/// <summary>
/// The taxes of one country over time: an income tax, the rules for the own home, the taxes on capital per kind of
/// asset, the deductible part of a pension contribution, and how the amounts follow prices.
/// </summary>
/// <remarks>
/// <para>
/// Every rule says the calendar years it applies in, so one system holds a whole timeline: the current figures and the
/// changes already decided. A ready-made system such as <see cref="Netherlands"/> is an instance like any other; change
/// one with <c>with</c>, on the system and on its rules, or build another from scratch.
/// </para>
/// <para>
/// Every amount in it is in money of the first year of a calculation and follows <see cref="AmountsIndexation"/> after
/// that; the rates stay as they are.
/// </para>
/// <para>
/// Two systems are equal when they have the same rules: equal rules in the same order in every list, the same
/// <see cref="PensionDeductionLimit"/> and the same <see cref="AmountsIndexation"/>, also when they were built apart.
/// </para>
/// <para>
/// Left out: debts, which lower a tax on capital such as box 3; losses carried back to earlier years, and losses that
/// expire; rounding to whole euros, as a tax authority does; and other taxes, such as a transfer tax when a home is
/// bought (overdrachtsbelasting), local taxes on property (OZB, waterschapsbelasting), the income-related health
/// insurance contribution on pension payouts (Zvw), a dividend tax that is set off against the income tax, and gift and
/// inheritance taxes.
/// </para>
/// </remarks>
public sealed partial record TaxSystem
{
    /// <summary>
    /// The income tax, such as box 1, as rules over time that don't overlap. In a year without a rule there is no income
    /// tax. None unless set.
    /// </summary>
    public IReadOnlyList<IncomeTax> IncomeTax { get; init; } = [];

    /// <summary>
    /// The income tax from the state pension age on, as rules over time that don't overlap. Empty (the default) means
    /// <see cref="IncomeTax"/> applies at every age.
    /// </summary>
    public IReadOnlyList<IncomeTax> IncomeTaxFromStatePensionAge { get; init; } = [];

    /// <summary>
    /// How the own home counts in the income tax, as rules over time that don't overlap. In a year without a rule the home
    /// plays no part. None unless set.
    /// </summary>
    public IReadOnlyList<OwnHomeTax> OwnHome { get; init; } = [];

    /// <summary>The taxes on savings, as rules over time that may overlap: every rule that applies is charged.</summary>
    public IReadOnlyList<CapitalTax> Savings { get; init; } = [];

    /// <summary>The taxes on investments, as rules over time that may overlap: every rule that applies is charged.</summary>
    public IReadOnlyList<CapitalTax> Investments { get; init; } = [];

    /// <summary>
    /// The taxes on real estate other than the own home, as rules over time that may overlap: every rule that applies is
    /// charged.
    /// </summary>
    public IReadOnlyList<CapitalTax> RealEstate { get; init; } = [];

    /// <summary>
    /// How debts lower the taxes on capital, as rules over time that don't overlap. In a year without a rule debts don't
    /// count. None unless set.
    /// </summary>
    /// <remarks>
    /// Debts count where a taxpayer's holdings are taxed together, through <see cref="CapitalTaxOn"/>. A pot taxed on its
    /// own, through a <see cref="CapitalTaxPosition"/>, has no debts to set against it.
    /// </remarks>
    public IReadOnlyList<DebtDeduction> Debts { get; init; } = [];

    /// <summary>
    /// How much of a pension contribution can be deducted from the income in a year, such as the Dutch jaarruimte: a
    /// formula in money of the first year of the calculation, which the engine indexes with the tax amounts. A negative
    /// limit counts as 0. <see langword="null"/> (the default) makes every contribution deductible in full.
    /// </summary>
    public Func<DeductionLimitContext, decimal>? PensionDeductionLimit { get; init; }

    /// <summary>
    /// How every amount of the rules follows prices from year to year. <see cref="Indexation.Inflation"/> unless set, as
    /// most brackets and allowances are indexed.
    /// </summary>
    public Indexation AmountsIndexation { get; init; } = Indexation.Inflation;

    /// <summary>
    /// The income tax rule that applies in a calendar year: from <see cref="IncomeTaxFromStatePensionAge"/> at the state
    /// pension age when it has rules, and from <see cref="IncomeTax"/> otherwise.
    /// </summary>
    /// <param name="year">The calendar year.</param>
    /// <param name="atStatePensionAge">Whether the taxpayer has reached the state pension age.</param>
    /// <returns>The rule, or <see langword="null"/> when none applies.</returns>
    public IncomeTax? IncomeTaxIn(int year, bool atStatePensionAge = false)
    {
        var rules = atStatePensionAge && IncomeTaxFromStatePensionAge.Count > 0 ? IncomeTaxFromStatePensionAge : IncomeTax;
        return rules.FirstOrDefault(rule => rule.AppliesIn(year));
    }

    /// <summary>The rules for the own home that apply in a calendar year.</summary>
    /// <param name="year">The calendar year.</param>
    /// <returns>The rules, or <see langword="null"/> when none apply.</returns>
    public OwnHomeTax? OwnHomeIn(int year) => OwnHome.FirstOrDefault(rule => rule.AppliesIn(year));

    /// <summary>How debts lower the taxes on capital in a calendar year: the rule of <see cref="Debts"/> that applies.</summary>
    /// <param name="year">The calendar year.</param>
    /// <returns>The rule, or <see langword="null"/> when none applies and debts don't count.</returns>
    public DebtDeduction? DebtsIn(int year) => throw new NotImplementedException();

    /// <summary>The taxes on a kind of asset: <see cref="Savings"/>, <see cref="Investments"/> or <see cref="RealEstate"/>.</summary>
    /// <param name="assetClass">The kind of asset.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="assetClass"/> is not a defined value.</exception>
    public IReadOnlyList<CapitalTax> CapitalTaxes(AssetClass assetClass) => assetClass switch
    {
        AssetClass.Savings => Savings,
        AssetClass.Investments => Investments,
        AssetClass.RealEstate => RealEstate,
        _ => throw new ArgumentOutOfRangeException(nameof(assetClass), assetClass, "The asset class is not a defined value."),
    };

    /// <summary>
    /// Calculates the taxes on what a taxpayer's holdings hold, together, in one year: one allowance and one tariff for
    /// all of them, lowered by the debts as the year's rule of <see cref="Debts"/> says. It applies the rules of the
    /// classes that apply in the year and tax <see cref="CapitalTaxBase.Wealth"/>, a
    /// <see cref="CapitalTaxBase.DeemedReturn"/> or the <see cref="CapitalTaxBase.ActualReturn"/>; the taxes on realized
    /// gains stay with each holding.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Box 3 counts a taxpayer's capital as one. The rules on holdings that apply in the year must therefore agree across
    /// the classes: the same base, allowance, tariff, counter-evidence and loss settings, with at most one such rule per
    /// class. Only the deemed return may differ per class. A holding of a class without such a rule in the year doesn't
    /// count.
    /// </para>
    /// <para>
    /// With C the opening balances of the holdings that count, D the debts above the threshold and F the allowance:
    /// </para>
    /// <list type="bullet">
    /// <item><see cref="CapitalTaxBase.Wealth"/> taxes C − D above F.</item>
    /// <item><see cref="CapitalTaxBase.DeemedReturn"/> spreads the allowance over the capital net of the debts: with
    /// k = (C − D − F) / (C − D), it taxes the deemed return of each class on its opening balances times k, minus the
    /// debts' deemed return on D times k, and nothing when C − D is F or less. With flat rates that is the deemed return
    /// of the holdings minus that of the debts, over C − D, times C − D − F, as Dutch box 3 has calculated since 2023.
    /// With counter-evidence the returns minus the interest on all debts are taxed instead when they are lower.</item>
    /// <item><see cref="CapitalTaxBase.ActualReturn"/> taxes the returns minus the interest on the debts, above F and
    /// after the losses carried forward, and carries forward the part of a loss above the loss threshold.</item>
    /// </list>
    /// <para>
    /// For one holding without debts this is what <see cref="CapitalTax.Calculate"/> of its class's rule gives. In a year
    /// without rules on holdings nothing is taxed and the losses carried forward stay as they are; without debt rule the
    /// debts and their interest don't count.
    /// </para>
    /// </remarks>
    /// <param name="year">The calendar year.</param>
    /// <param name="items">The holdings, the debts and the losses carried forward, in money of the year.</param>
    /// <param name="index">
    /// How much the tax amounts have grown since the first year of the calculation: the allowance, the loss threshold, the
    /// debt threshold and every bracket are multiplied by it. 1 in the first year.
    /// </param>
    /// <returns>
    /// What the tariff applied to, the tax, and the losses carried forward to next year: those of
    /// <see cref="CapitalTaxItems.LossesCarriedForward"/> after this year's.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> or its holdings are <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The debts or the losses carried forward are negative, or a holding's class is not a defined value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The rules on holdings that apply in the year don't agree across the classes, or a class has more than one.
    /// </exception>
    public CapitalTaxResult CapitalTaxOn(int year, CapitalTaxItems items, decimal index = 1m) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public bool Equals(TaxSystem? other) =>
        other is not null
        && (ReferenceEquals(this, other)
            || (SameRules(IncomeTax, other.IncomeTax)
                && SameRules(IncomeTaxFromStatePensionAge, other.IncomeTaxFromStatePensionAge)
                && SameRules(OwnHome, other.OwnHome)
                && SameRules(Savings, other.Savings)
                && SameRules(Investments, other.Investments)
                && SameRules(RealEstate, other.RealEstate)
                && Equals(PensionDeductionLimit, other.PensionDeductionLimit)
                && Equals(AmountsIndexation, other.AmountsIndexation)));

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        AddRules(ref hash, IncomeTax);
        AddRules(ref hash, IncomeTaxFromStatePensionAge);
        AddRules(ref hash, OwnHome);
        AddRules(ref hash, Savings);
        AddRules(ref hash, Investments);
        AddRules(ref hash, RealEstate);
        hash.Add(PensionDeductionLimit);
        hash.Add(AmountsIndexation);
        return hash.ToHashCode();
    }

    /// <summary>
    /// Whether two lists hold equal rules in the same order; a list that is <see langword="null"/> equals only another.
    /// </summary>
    private static bool SameRules<TRule>(IReadOnlyList<TRule>? first, IReadOnlyList<TRule>? second) =>
        ReferenceEquals(first, second) || (first is not null && second is not null && first.SequenceEqual(second));

    /// <summary>Adds the rules of a list to a hash, in order.</summary>
    private static void AddRules<TRule>(ref HashCode hash, IReadOnlyList<TRule>? rules)
    {
        hash.Add(rules?.Count ?? -1);
        foreach (var rule in rules ?? [])
        {
            hash.Add(rule);
        }
    }

    /// <summary>Checks every rule of the system.</summary>
    /// <param name="paramName">The name of the parameter the system came in, for the exceptions.</param>
    /// <exception cref="ArgumentException">
    /// A list or a rule in it is <see langword="null"/>; a rule's first year is after its last; two income tax rules, or
    /// two own-home rules, apply in the same year; or a capital tax has a setting its base doesn't use, or lacks the
    /// deemed return its base needs.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A year is less than 1; a tariff rate is not from 0 to 1; a deemed return or imputed rent rate is negative; an
    /// allowance, loss threshold or credit amount is negative; a share or maximum rate of the own-home rules is not from
    /// 0 to 1; or a credit basis or capital tax base is not a defined value.
    /// </exception>
    public void Validate(string? paramName = null)
    {
        ValidateIncomeTaxes(IncomeTax, "income tax rules", paramName);
        ValidateIncomeTaxes(IncomeTaxFromStatePensionAge, "income tax rules for the state pension age", paramName);

        var ownHome = Validation.Items(OwnHome, "own-home rules", paramName);
        foreach (var rule in ownHome)
        {
            Validation.Years(rule, "an own-home rule", paramName);
            Validation.Rates(rule.ImputedRent, atMostOne: false, "an imputed rent", paramName);
            Validation.Fraction(rule.ExcessImputedRentDeduction, "The excess imputed rent deduction", paramName);
            if (rule.MaximumDeductionRate is { } maximum)
            {
                Validation.Fraction(maximum, "The maximum deduction rate", paramName);
            }
        }

        Validation.NoOverlap(ownHome, "own-home rules", paramName);

        ValidateCapitalTaxes(Savings, "taxes on savings", paramName);
        ValidateCapitalTaxes(Investments, "taxes on investments", paramName);
        ValidateCapitalTaxes(RealEstate, "taxes on real estate", paramName);

        if (Debts is null || Debts.Count > 0)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>Checks a timeline of income tax rules.</summary>
    private static void ValidateIncomeTaxes(IReadOnlyList<IncomeTax>? rules, string description, string? paramName)
    {
        var checkedRules = Validation.Items(rules, description, paramName);
        foreach (var rule in checkedRules)
        {
            Validation.Years(rule, "an income tax rule", paramName);
            Validation.Rates(rule.Brackets, atMostOne: true, "an income tax", paramName);
            foreach (var credit in Validation.Items(rule.Credits, "tax credits", paramName))
            {
                if (!Enum.IsDefined(credit.Basis))
                {
                    throw new ArgumentOutOfRangeException(
                        paramName,
                        credit.Basis,
                        "The basis of a tax credit is not a defined value.");
                }

                Validation.NotNegative(credit.Amount, "The amount of a tax credit", paramName);
                if (credit.Brackets is null)
                {
                    throw new ArgumentException("The brackets of a tax credit are null.", paramName);
                }
            }
        }

        Validation.NoOverlap(checkedRules, description, paramName);
    }

    /// <summary>Checks the capital taxes of a kind of asset; they may overlap.</summary>
    private static void ValidateCapitalTaxes(IReadOnlyList<CapitalTax>? rules, string description, string? paramName)
    {
        foreach (var rule in Validation.Items(rules, description, paramName))
        {
            if (!Enum.IsDefined(rule.Base))
            {
                throw new ArgumentOutOfRangeException(paramName, rule.Base, "The base of a capital tax is not a defined value.");
            }

            Validation.Years(rule, "a capital tax", paramName);
            Validation.Rates(rule.Brackets, atMostOne: true, "a capital tax", paramName);
            Validation.Rates(rule.DeemedReturn, atMostOne: false, "a deemed return", paramName);
            Validation.NotNegative(rule.Allowance, "The allowance of a capital tax", paramName);
            Validation.NotNegative(rule.LossThreshold, "The loss threshold of a capital tax", paramName);

            var onDeemedReturn = rule.Base == CapitalTaxBase.DeemedReturn;
            if (onDeemedReturn && rule.DeemedReturn.Count == 0)
            {
                throw new ArgumentException("A tax on a deemed return has no deemed return.", paramName);
            }

            if (!onDeemedReturn && rule.DeemedReturn.Count > 0)
            {
                throw new ArgumentException("A capital tax has a deemed return, which only its base can use.", paramName);
            }

            if (!onDeemedReturn && rule.CounterEvidence)
            {
                throw new ArgumentException("Counter-evidence applies to a tax on a deemed return only.", paramName);
            }

            if (rule.Base is CapitalTaxBase.Wealth or CapitalTaxBase.DeemedReturn
                && (rule.CarryForwardLosses || rule.LossThreshold != 0m))
            {
                throw new ArgumentException(
                    "A tax on wealth or a deemed return has no losses to carry forward.",
                    paramName);
            }
        }
    }
}
