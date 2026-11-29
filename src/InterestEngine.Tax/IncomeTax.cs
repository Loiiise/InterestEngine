namespace InterestEngine.Tax;

/// <summary>
/// An income tax over a range of calendar years: brackets on the taxable income, minus tax credits, such as box 1 of the
/// Dutch income tax, together with the social contributions on the own income and the deductions that follow from it.
/// </summary>
/// <remarks>
/// The tax an engine causes is a difference: the tax with its items minus the tax on the taxpayer's own income alone.
/// Every amount is in money of the first year of a calculation and follows <see cref="TaxSystem.AmountsIndexation"/>;
/// the rates stay as they are. Two income taxes are equal when they have the same years, brackets, credits,
/// contributions and income deductions, also when their lists were built apart.
/// </remarks>
public sealed record IncomeTax : IYearRange
{
    /// <inheritdoc />
    public int? FromYear { get; init; }

    /// <inheritdoc />
    public int? UntilYear { get; init; }

    /// <summary>The brackets on the taxable income. Every rate is from 0 to 1.</summary>
    public required Brackets Brackets { get; init; }

    /// <summary>The tax credits subtracted from the tax; none unless set.</summary>
    public IReadOnlyList<TaxCredit> Credits { get; init; } = [];

    /// <summary>
    /// The social contributions on the own income, charged beside the tax, such as for a state pension or health
    /// insurance; none unless set. The Dutch national insurance contributions are part of the brackets instead.
    /// </summary>
    public IReadOnlyList<SocialContribution> Contributions { get; init; } = [];

    /// <summary>
    /// The deductions that follow from the own income itself, such as a fixed allowance for the costs of work; none unless
    /// set.
    /// </summary>
    public IReadOnlyList<IncomeDeduction> IncomeDeductions { get; init; } = [];

    /// <inheritdoc />
    public bool Equals(IncomeTax? other) =>
        other is not null
        && (ReferenceEquals(this, other)
            || (FromYear == other.FromYear
                && UntilYear == other.UntilYear
                && Equals(Brackets, other.Brackets)
                && SameItems(Credits, other.Credits)
                && SameItems(Contributions, other.Contributions)
                && SameItems(IncomeDeductions, other.IncomeDeductions)));

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(FromYear);
        hash.Add(UntilYear);
        hash.Add(Brackets);
        AddItems(ref hash, Credits);
        AddItems(ref hash, Contributions);
        AddItems(ref hash, IncomeDeductions);
        return hash.ToHashCode();
    }

    /// <summary>Calculates the tax of one year.</summary>
    /// <param name="items">What is taxed, in money of the year.</param>
    /// <param name="ownHome">
    /// The rules for the own home that apply in the year, or <see langword="null"/> when there are none: then the home
    /// value and the interest don't count.
    /// </param>
    /// <param name="index">
    /// How much the tax amounts have grown since the first year of the calculation: every amount of these rules and of
    /// <paramref name="ownHome"/> is multiplied by it. 1 in the first year.
    /// </param>
    /// <remarks>
    /// <list type="number">
    /// <item>The contributions are charged on the own income, and the income deductions worked out from it.</item>
    /// <item>The imputed rent, for the part of the year of <see cref="IncomeTaxItems.OwnHomeMonths"/>, minus the
    /// deductible interest is the net income from the home; when it is positive, the share
    /// <see cref="OwnHomeTax.ExcessImputedRentDeduction"/> of it is deducted.</item>
    /// <item>The taxable income is the own income plus additions, minus deductions, minus the deductible share of the
    /// contributions and the income deductions, plus that income from the home.</item>
    /// <item>The brackets are applied to it. When the home gives a deduction, the part of it that falls in a bracket
    /// with a rate above <see cref="OwnHomeTax.MaximumDeductionRate"/> pays the difference back.</item>
    /// <item>The credits are subtracted, each on its own basis, never taking the tax below 0.</item>
    /// <item>The contributions are added: the tax returned includes them.</item>
    /// </list>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="IncomeTaxItems.OwnHomeMonths"/> of <paramref name="items"/> is less than 0 or more than 12.
    /// </exception>
    public IncomeTaxResult Calculate(IncomeTaxItems items, OwnHomeTax? ownHome = null, decimal index = 1m)
    {
        items.Validate(nameof(items));

        // The contributions and the deductions follow from the own income alone, so what an engine adds or deducts
        // changes neither: they cancel out of the difference an engine causes.
        var contributions = 0m;
        var deductibleContributions = 0m;
        foreach (var contribution in Contributions)
        {
            var amount = contribution.Calculate(items.OwnIncome, index);
            contributions += amount;
            deductibleContributions += contribution.DeductibleShare * amount;
        }

        var incomeDeductions = 0m;
        foreach (var deduction in IncomeDeductions)
        {
            incomeDeductions += deduction.Calculate(items.OwnIncome, index);
        }

        var imputedRent = 0m;
        var excessImputedRentDeduction = 0m;
        var ownHomeIncome = 0m;
        if (ownHome is not null)
        {
            // The brackets apply to the whole value, and the months to the imputed rent they give.
            imputedRent = ownHome.ImputedRent.Apply(items.HomeValue, index);
            if (items.OwnHomeMonths is { } months and not 12)
            {
                imputedRent = imputedRent * months / 12m;
            }

            var netIncome = imputedRent - items.DeductibleInterest;
            excessImputedRentDeduction = netIncome > 0m ? ownHome.ExcessImputedRentDeduction * netIncome : 0m;
            ownHomeIncome = netIncome - excessImputedRentDeduction;
        }

        var taxableIncome = items.OwnIncome + items.Additions - items.Deductions - deductibleContributions - incomeDeductions
            + ownHomeIncome;

        // The deduction for the home took the income from taxableIncome - ownHomeIncome down to taxableIncome: the top of
        // the income left after the other deductions.
        var surcharge = ownHome?.MaximumDeductionRate is { } maximum && ownHomeIncome < 0m
            ? Brackets.ExcessAbove(maximum, taxableIncome, taxableIncome - ownHomeIncome, index)
            : 0m;
        var taxBeforeCredits = Brackets.Apply(taxableIncome, index) + surcharge;

        var credits = 0m;
        foreach (var credit in Credits)
        {
            var basis = credit.Basis == TaxCreditBasis.OwnIncome ? items.OwnIncome : taxableIncome;
            credits += credit.Calculate(basis, index);
        }

        var creditsUsed = Math.Min(credits, taxBeforeCredits);
        return new IncomeTaxResult
        {
            ImputedRent = imputedRent,
            ExcessImputedRentDeduction = excessImputedRentDeduction,
            OwnHomeIncome = ownHomeIncome,
            Contributions = contributions,
            IncomeDeductions = incomeDeductions,
            TaxableIncome = taxableIncome,
            DeductionCapSurcharge = surcharge,
            TaxBeforeCredits = taxBeforeCredits,
            Credits = creditsUsed,
            Tax = taxBeforeCredits - creditsUsed + contributions,
        };
    }

    /// <summary>
    /// Whether two lists hold equal items in the same order; a list that is <see langword="null"/> equals only another.
    /// </summary>
    private static bool SameItems<T>(IReadOnlyList<T>? first, IReadOnlyList<T>? second) =>
        ReferenceEquals(first, second) || (first is not null && second is not null && first.SequenceEqual(second));

    /// <summary>Adds the items of a list to a hash, in order.</summary>
    private static void AddItems<T>(ref HashCode hash, IReadOnlyList<T>? items)
    {
        hash.Add(items?.Count ?? -1);
        foreach (var item in items ?? [])
        {
            hash.Add(item);
        }
    }
}
