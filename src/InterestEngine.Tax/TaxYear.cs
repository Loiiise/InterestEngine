namespace InterestEngine.Tax;

/// <summary>
/// A tax year of a calculation under one <see cref="Taxation"/>: its number and calendar year, how much the tax amounts
/// have grown, the own income of the year and of the year before, and the rules that apply in it.
/// </summary>
/// <remarks>
/// <para>
/// A calculation starts with <see cref="Taxation.FirstTaxYear"/> and moves on a year at a time with
/// <see cref="Taxation.NextTaxYear"/>, so it carries its tax year from period to period and the taxation keeps no state.
/// Every engine that settles an income tax works from it, and so can a calculation that settles the income tax of several
/// engines together, so their items share the brackets.
/// </para>
/// <para>
/// Every amount is in money of the year. Two tax years are equal when all their figures are, with the same rules.
/// </para>
/// </remarks>
public sealed record TaxYear
{
    private readonly decimal? _firstYearDeductionLimit;

    /// <summary>Creates a tax year from figures a <see cref="Taxation"/> worked out.</summary>
    internal TaxYear(
        int number,
        int calendarYear,
        decimal amountsIndex,
        IReadOnlyList<decimal> incomeIndexes,
        decimal ownIncome,
        decimal previousYearIncome,
        IncomeTax? incomeTax,
        OwnHomeTax? ownHome,
        decimal? firstYearDeductionLimit,
        decimal? pensionDeductionLimit)
    {
        Number = number;
        CalendarYear = calendarYear;
        AmountsIndex = amountsIndex;
        IncomeIndexes = incomeIndexes;
        OwnIncome = ownIncome;
        PreviousYearIncome = previousYearIncome;
        IncomeTax = incomeTax;
        OwnHome = ownHome;
        _firstYearDeductionLimit = firstYearDeductionLimit;
        PensionDeductionLimit = pensionDeductionLimit;
    }

    /// <summary>The year of the calculation, starting at 1.</summary>
    public int Number { get; }

    /// <summary>
    /// The calendar year: <see cref="Taxation.StartYear"/> + <see cref="Number"/> - 1. It decides the rules and the
    /// incomes that apply.
    /// </summary>
    public int CalendarYear { get; }

    /// <summary>
    /// How much the tax amounts have grown since the first year, by <see cref="TaxSystem.AmountsIndexation"/>: 1 in the
    /// first year.
    /// </summary>
    public decimal AmountsIndex { get; }

    /// <summary>
    /// The taxpayer's own income in the year: the incomes of <see cref="Taxation.Income"/> that apply in it, each grown by
    /// its own indexation.
    /// </summary>
    public decimal OwnIncome { get; }

    /// <summary>
    /// The own income of the year before, in money of that year. In the first year, which has no year before it, its own
    /// income.
    /// </summary>
    public decimal PreviousYearIncome { get; }

    /// <summary>
    /// The income tax that applies in the year at the taxpayer's age (see <see cref="TaxSystem.IncomeTaxIn"/>), or
    /// <see langword="null"/> when none does.
    /// </summary>
    public IncomeTax? IncomeTax { get; }

    /// <summary>The rules for the own home that apply in the year, or <see langword="null"/> when none do.</summary>
    public OwnHomeTax? OwnHome { get; }

    /// <summary>
    /// The most of the year's pension contributions that can be deducted from the income, in money of the year:
    /// <see cref="TaxSystem.PensionDeductionLimit"/> on the figures of the year, raised with the tax amounts, never below 0
    /// and at most <see cref="decimal.MaxValue"/>. <see langword="null"/> when the system has no limit, so every
    /// contribution is deductible.
    /// </summary>
    public decimal? PensionDeductionLimit { get; }

    /// <summary>How much every income has grown since the first year, in the order of the incomes.</summary>
    internal IReadOnlyList<decimal> IncomeIndexes { get; }

    /// <summary>
    /// The income tax of the year on some items, under the rules of the year and with its amounts index: nothing in a
    /// year without an income tax.
    /// </summary>
    /// <param name="items">What is taxed, in money of the year, the own income included: usually <see cref="OwnIncome"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="IncomeTaxItems.OwnHomeMonths"/> of <paramref name="items"/> is less than 0 or more than 12.
    /// </exception>
    public IncomeTaxResult IncomeTaxOn(IncomeTaxItems items)
    {
        items.Validate(nameof(items));
        return IncomeTax?.Calculate(items, OwnHome, AmountsIndex) ?? default;
    }

    /// <summary>
    /// The part of the year's pension contributions that can be deducted from the income: all of them without a
    /// <see cref="PensionDeductionLimit"/>, and at most the limit with one.
    /// </summary>
    /// <param name="contributions">The contributions of the year together, to every pension. It must be 0 or more.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="contributions"/> is negative.</exception>
    public decimal DeductibleContributions(decimal contributions)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(contributions);
        if (_firstYearDeductionLimit is not { } limit)
        {
            return contributions;
        }

        // Compared before it is raised, so a limit too large to raise deducts every contribution.
        return limit >= contributions / AmountsIndex
            ? contributions
            : Math.Min(contributions, limit * AmountsIndex);
    }

    /// <inheritdoc />
    public bool Equals(TaxYear? other) =>
        other is not null
        && (ReferenceEquals(this, other)
            || (Number == other.Number
                && CalendarYear == other.CalendarYear
                && AmountsIndex == other.AmountsIndex
                && OwnIncome == other.OwnIncome
                && PreviousYearIncome == other.PreviousYearIncome
                && Equals(IncomeTax, other.IncomeTax)
                && Equals(OwnHome, other.OwnHome)
                && _firstYearDeductionLimit == other._firstYearDeductionLimit
                && PensionDeductionLimit == other.PensionDeductionLimit
                && IncomeIndexes.SequenceEqual(other.IncomeIndexes)));

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Number);
        hash.Add(CalendarYear);
        hash.Add(AmountsIndex);
        hash.Add(OwnIncome);
        hash.Add(PreviousYearIncome);
        hash.Add(IncomeTax);
        hash.Add(OwnHome);
        hash.Add(_firstYearDeductionLimit);
        hash.Add(PensionDeductionLimit);
        foreach (var index in IncomeIndexes)
        {
            hash.Add(index);
        }

        return hash.ToHashCode();
    }
}
