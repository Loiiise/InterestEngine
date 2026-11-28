using InterestEngine.Core;

namespace InterestEngine.Tax;

/// <summary>
/// The taxes of one country over time: an income tax, the rules for the own home, the taxes on capital per kind of
/// asset and how debts lower them, the deductible part of a pension contribution, and how the amounts follow prices.
/// </summary>
/// <remarks>
/// <para>
/// Every rule says the calendar years it applies in, so one system holds a whole timeline: the current figures and the
/// changes already decided. The ready-made systems of the presets in InterestEngine.Data (<c>TaxSystemPresets</c>), such
/// as the Dutch one, are instances like any other; change one with <c>with</c>, on the system and on its rules, or build
/// another from scratch.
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
/// Left out: losses carried back to earlier years, and losses that expire; rounding to whole euros, as a tax authority does; and other taxes, such as a transfer tax when a home is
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
    public DebtDeduction? DebtsIn(int year) => Debts.FirstOrDefault(rule => rule.AppliesIn(year));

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
    /// Calculates the taxes on what a taxpayer's holdings hold, together, in one year. Every rule on holdings that applies
    /// in the year taxes the holdings of the classes that have it, with its allowance and its tariff: rules of different
    /// classes that are alike apart from their deemed return are one tax over those classes together, as box 3 is, and
    /// other rules are taxes of their own. A tax on <see cref="CapitalTaxBase.Wealth"/>, a
    /// <see cref="CapitalTaxBase.DeemedReturn"/> or the <see cref="CapitalTaxBase.ActualReturn"/> is a rule on holdings;
    /// the taxes on realized gains stay with each holding.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The rules are taken by asset class, then in list order; a rule joins the first tax it is alike with that has no rule
    /// of its class yet, so a class with two rules pays two taxes. Most countries tax their kinds of capital apart, such as
    /// interest on savings and the value of a securities account; box 3 counts a taxpayer's capital as one.
    /// </para>
    /// <para>
    /// Debts count against capital taxed as one, so in a year with a rule of <see cref="Debts"/> the rules on holdings
    /// must form a single tax: at most one per class, alike apart from their deemed return. The taxpayer keeps one pool of
    /// losses carried forward, so at most one tax in a year may carry losses forward; the losses go to it, or else to the
    /// first tax. What the tariffs applied to and the taxes add up.
    /// </para>
    /// <para>
    /// For a tax, with C the opening balances of the holdings of its classes, D the debts above the threshold and F the
    /// allowance:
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
    /// For one holding without debts this is what <see cref="CapitalTax.Calculate"/> of its class's rules gives. In a year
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
    /// What the tariffs applied to, the taxes, and the losses carried forward to next year: those of
    /// <see cref="CapitalTaxItems.LossesCarriedForward"/> after this year's.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> or its holdings are <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The debts or the losses carried forward are negative, or a holding's class is not a defined value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A debt rule applies in the year and the rules on holdings don't form a single tax, or two taxes that carry losses
    /// forward apply in the year.
    /// </exception>
    public CapitalTaxResult CapitalTaxOn(int year, CapitalTaxItems items, decimal index = 1m)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Holdings is null)
        {
            throw new ArgumentNullException(nameof(items), "The holdings are null.");
        }

        Validation.NotNegative(items.Debts, "The debts", nameof(items));
        Validation.NotNegative(items.LossesCarriedForward, "The losses carried forward", nameof(items));
        foreach (var holding in items.Holdings)
        {
            if (!Enum.IsDefined(holding.AssetClass))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(items),
                    holding.AssetClass,
                    "The asset class of a holding is not a defined value.");
            }
        }

        var taxes = HoldingsTaxesIn(year);
        if (taxes.Count == 0)
        {
            return new CapitalTaxResult(0m, 0m, items.LossesCarriedForward);
        }

        var debtRule = DebtsIn(year);
        if (debtRule is not null && taxes.Count > 1)
        {
            throw new InvalidOperationException(
                $"Debts count against capital taxed as one, but the rules on holdings in {year} make {taxes.Count} taxes: in a year with a debt rule they may differ in their deemed return alone, with one per asset class.");
        }

        var carrying = taxes.FindAll(tax => tax.Rule.CarryForwardLosses);
        if (carrying.Count > 1)
        {
            throw new InvalidOperationException(
                $"Two taxes on holdings carry losses forward in {year}, where a taxpayer keeps one pool of losses.");
        }

        var lossTax = carrying.Count == 1 ? carrying[0] : taxes[0];
        var taxable = 0m;
        var total = 0m;
        var losses = items.LossesCarriedForward;
        foreach (var tax in taxes)
        {
            var result = TaxTogether(tax, items, debtRule, tax == lossTax ? items.LossesCarriedForward : 0m, index);
            taxable += result.TaxableAmount;
            total += result.Tax;
            if (tax == lossTax)
            {
                losses = result.LossesCarriedForward;
            }
        }

        return new CapitalTaxResult(taxable, total, losses);
    }

    /// <summary>The asset classes, in the order a <see cref="HoldingsTax"/> holds their rules.</summary>
    private static readonly AssetClass[] Classes = Enum.GetValues<AssetClass>();

    /// <summary>
    /// The taxes on holdings that apply in a calendar year: the rules on holdings of every class, by class and then in
    /// list order, each joining the first tax it is alike with that has no rule of its class yet.
    /// </summary>
    private List<HoldingsTax> HoldingsTaxesIn(int year)
    {
        var taxes = new List<HoldingsTax>();
        for (var assetClass = 0; assetClass < Classes.Length; assetClass++)
        {
            foreach (var rule in CapitalTaxes(Classes[assetClass]))
            {
                if (!rule.IsOnHoldings || !rule.AppliesIn(year))
                {
                    continue;
                }

                var tax = taxes.Find(candidate => candidate.Rules[assetClass] is null && AlikeButForTheDeemedReturn(candidate.Rule, rule));
                if (tax is null)
                {
                    tax = new HoldingsTax(rule, new CapitalTax?[Classes.Length]);
                    taxes.Add(tax);
                }

                tax.Rules[assetClass] = rule;
            }
        }

        return taxes;
    }

    /// <summary>Whether two rules are alike apart from their years and deemed return, so they can be one tax.</summary>
    private static bool AlikeButForTheDeemedReturn(CapitalTax first, CapitalTax second) =>
        second with { FromYear = first.FromYear, UntilYear = first.UntilYear, DeemedReturn = first.DeemedReturn } == first;

    /// <summary>
    /// Calculates one tax over the holdings of its classes together, with one allowance and one tariff, lowered by the
    /// debts when a debt rule applies.
    /// </summary>
    private static CapitalTaxResult TaxTogether(
        HoldingsTax tax,
        CapitalTaxItems items,
        DebtDeduction? debtRule,
        decimal losses,
        decimal index)
    {
        // Only the debts above the threshold count against the capital, but the interest on all of them lowers the
        // return; without a rule for the year neither counts.
        var debts = debtRule is null ? 0m : Math.Max(0m, items.Debts - debtRule.Threshold * index);
        var interest = debtRule is null ? 0m : items.DebtInterest;

        // A holding counts only when its class has a rule in the tax, such as real estate before the bill.
        var capital = new decimal[Classes.Length];
        var totalReturn = 0m;
        foreach (var holding in items.Holdings)
        {
            var assetClass = Array.IndexOf(Classes, holding.AssetClass);
            if (tax.Rules[assetClass] is not null)
            {
                capital[assetClass] += holding.Year.OpeningBalance;
                totalReturn += holding.Year.Return;
            }
        }

        var rule = tax.Rule;
        var netCapital = capital.Sum() - debts;
        switch (rule.Base)
        {
            case CapitalTaxBase.Wealth:
                return rule.Calculate(new CapitalTaxYear { OpeningBalance = netCapital }, losses, index);

            case CapitalTaxBase.ActualReturn:
                return rule.Calculate(new CapitalTaxYear { Return = totalReturn - interest }, losses, index);

            default:
            {
                // The allowance is spread over the capital net of the debts, so every class and the debts count for the
                // share of it that is above the allowance. Multiplying before dividing keeps one holding's figures exact.
                var deemed = 0m;
                var allowance = rule.Allowance * index;
                if (netCapital > allowance)
                {
                    var aboveAllowance = netCapital - allowance;
                    for (var assetClass = 0; assetClass < Classes.Length; assetClass++)
                    {
                        if (tax.Rules[assetClass] is { } classRule)
                        {
                            deemed += classRule.DeemedReturn.Apply(capital[assetClass] * aboveAllowance / netCapital, index);
                        }
                    }

                    var debtsDeemedReturn = debtRule?.DeemedReturn ?? 0m;
                    deemed = Math.Max(0m, deemed - debtsDeemedReturn * debts * aboveAllowance / netCapital);
                }

                var taxable = rule.CounterEvidence ? Math.Min(deemed, Math.Max(0m, totalReturn - interest)) : deemed;
                return new CapitalTaxResult(taxable, rule.Brackets.Apply(taxable, index), losses);
            }
        }
    }

    /// <summary>
    /// One tax on holdings in a year: the first rule of it, which sets the base, the allowance and the tariff, and the rule
    /// of every class it covers, <see langword="null"/> for a class it doesn't, for the deemed returns.
    /// </summary>
    private sealed record HoldingsTax(CapitalTax Rule, CapitalTax?[] Rules);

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
                && SameRules(Debts, other.Debts)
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
        AddRules(ref hash, Debts);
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
    /// A list or a rule in it is <see langword="null"/>, the brackets of a credit, a contribution or an income deduction
    /// among them; a rule's first year is after its last; two income tax rules, two own-home rules or two debt rules apply
    /// in the same year; or a capital tax has a setting its base doesn't use, or lacks the deemed return its base needs.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A year is less than 1; a tariff or contribution rate is not from 0 to 1; a deemed return or imputed rent rate is
    /// negative; an allowance, loss threshold, debt threshold, credit amount or income deduction amount is negative; a
    /// share or maximum rate of the own-home rules, or the deductible share of a contribution, is not from 0 to 1; or a
    /// credit basis or capital tax base is not a defined value.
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

        var debts = Validation.Items(Debts, "debt rules", paramName);
        foreach (var rule in debts)
        {
            Validation.Years(rule, "a debt rule", paramName);
            Validation.NotNegative(rule.Threshold, "The threshold of a debt rule", paramName);
            Validation.NotNegative(rule.DeemedReturn, "The deemed return on debts", paramName);
        }

        Validation.NoOverlap(debts, "debt rules", paramName);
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

            foreach (var contribution in Validation.Items(rule.Contributions, "social contributions", paramName))
            {
                Validation.Rates(contribution.Brackets, atMostOne: true, "a social contribution", paramName);
                Validation.Fraction(contribution.DeductibleShare, "The deductible share of a social contribution", paramName);
            }

            foreach (var deduction in Validation.Items(rule.IncomeDeductions, "income deductions", paramName))
            {
                Validation.NotNegative(deduction.Amount, "The amount of an income deduction", paramName);
                if (deduction.Brackets is null)
                {
                    throw new ArgumentException("The brackets of an income deduction are null.", paramName);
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
