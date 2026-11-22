namespace InterestEngine.Tax;

/// <summary>
/// How one person is taxed in a calculation: the tax system, the calendar year the calculation starts in, and the
/// person's own situation. Every engine takes the same one.
/// </summary>
/// <remarks>
/// <para>
/// A tax year is a year of the calculation: twelve months from its first period. Year n is calendar year
/// <see cref="StartYear"/> + n - 1, which decides the rules and incomes that apply. Every tax is settled once a year, at
/// the end of the year's last period, so a year the calculation doesn't complete is not settled. There is no tax year
/// that starts in another month: a calculation that starts in July still counts its first twelve months as calendar
/// year <see cref="StartYear"/>.
/// </para>
/// <para>
/// It describes one taxpayer. The household plan takes a second taxation for a fiscal partner; for the other engines,
/// enter the partner who takes the deductions, and give the capital taxes twice the allowance. Every engine also works
/// out its taxes on its own, against the own income alone, so the taxes of one person's engines aren't combined: a
/// mortgage and a pension in the same year don't share the brackets their deductions fall in, and every pot has the
/// whole allowance of a capital tax and its own losses. A calculation of several engines together can settle their
/// income tax in one go instead, from the same <see cref="TaxYear"/>.
/// </para>
/// </remarks>
public sealed record Taxation
{
    /// <summary>The taxes that apply.</summary>
    public required TaxSystem System { get; init; }

    /// <summary>The calendar year of the first year of the calculation. It must be 1 or more.</summary>
    public required int StartYear { get; init; }

    /// <summary>
    /// The person's own incomes, such as wages or a pension from an employer; those that apply in the same year add up.
    /// None unless set.
    /// </summary>
    public IReadOnlyList<Income> Income { get; init; } = [];

    /// <summary>
    /// The first calendar year in which the person is at the state pension age, from which
    /// <see cref="TaxSystem.IncomeTaxFromStatePensionAge"/> applies. <see langword="null"/> (the default) means never.
    /// </summary>
    public int? StatePensionYear { get; init; }

    /// <summary>
    /// The pension the person builds up elsewhere every year, such as with an employer (factor A in the Netherlands), in
    /// money of the first year: <see cref="TaxSystem.PensionDeductionLimit"/> can lower the deductible part of a pension
    /// contribution by it. It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal PensionAccrual { get; init; }

    /// <summary>The calendar year of a year of the calculation: <see cref="StartYear"/> + <paramref name="calculationYear"/> - 1.</summary>
    /// <param name="calculationYear">The year of the calculation, starting at 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="calculationYear"/> is less than 1.</exception>
    public int CalendarYear(int calculationYear)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(calculationYear, 1);
        return StartYear + calculationYear - 1;
    }

    /// <summary>Whether the person is at the state pension age in a calendar year.</summary>
    /// <param name="year">The calendar year.</param>
    public bool AtStatePensionAge(int year) => StatePensionYear is { } statePensionYear && year >= statePensionYear;

    /// <summary>
    /// The first tax year of a calculation: year 1, in calendar year <see cref="StartYear"/>, with every amount as given
    /// and its own income standing in for last year's.
    /// </summary>
    /// <remarks>
    /// It works out the deduction limit of the year with <see cref="TaxSystem.PensionDeductionLimit"/>, so an exception
    /// that formula throws comes through. Check the taxation with <see cref="Validate"/> first.
    /// </remarks>
    public TaxYear FirstTaxYear()
    {
        var incomeIndexes = new decimal[Income.Count];
        Array.Fill(incomeIndexes, 1m);
        var ownIncome = OwnIncome(StartYear, incomeIndexes);
        return CreateTaxYear(1, 1m, incomeIndexes, ownIncome, previousYearIncome: ownIncome);
    }

    /// <summary>
    /// The tax year after another: the tax amounts follow <see cref="TaxSystem.AmountsIndexation"/> and every income its
    /// own <see cref="Income.Indexation"/> with the inflation of the year before, and the own income of that year becomes
    /// last year's.
    /// </summary>
    /// <param name="year">The year before, one of this taxation's.</param>
    /// <param name="inflationRate">The inflation over <paramref name="year"/>.</param>
    /// <remarks>
    /// It works out the deduction limit of the year with <see cref="TaxSystem.PensionDeductionLimit"/>, so an exception
    /// that formula throws comes through.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="year"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="year"/> has another number of incomes than this taxation, so it isn't one of its years.
    /// </exception>
    public TaxYear NextTaxYear(TaxYear year, decimal inflationRate)
    {
        ArgumentNullException.ThrowIfNull(year);
        if (year.IncomeIndexes.Count != Income.Count)
        {
            throw new ArgumentException(
                "The year has another number of incomes than the taxation, so it isn't one of its years.",
                nameof(year));
        }

        var incomeIndexes = new decimal[Income.Count];
        for (var index = 0; index < incomeIndexes.Length; index++)
        {
            incomeIndexes[index] = year.IncomeIndexes[index] * Income[index].Indexation.Factor(inflationRate);
        }

        var number = year.Number + 1;
        return CreateTaxYear(
            number,
            year.AmountsIndex * System.AmountsIndexation.Factor(inflationRate),
            incomeIndexes,
            OwnIncome(CalendarYear(number), incomeIndexes),
            previousYearIncome: year.OwnIncome);
    }

    /// <summary>
    /// A tax year from its figures: the rules of its calendar year at the person's age, and its deduction limit, which
    /// the formula of the system gives in money of the first year, never below 0.
    /// </summary>
    private TaxYear CreateTaxYear(
        int number,
        decimal amountsIndex,
        decimal[] incomeIndexes,
        decimal ownIncome,
        decimal previousYearIncome)
    {
        var calendarYear = CalendarYear(number);
        decimal? firstYearLimit = null;
        decimal? limit = null;
        if (System.PensionDeductionLimit is { } deductionLimit)
        {
            // The incomes go in, and the limit comes out, in money of the first year, against this year's tax amounts.
            var inFirstYearMoney = Math.Max(0m, deductionLimit(new DeductionLimitContext(
                calendarYear,
                ownIncome / amountsIndex,
                previousYearIncome / amountsIndex,
                PensionAccrual)));
            firstYearLimit = inFirstYearMoney;
            limit = amountsIndex <= 1m || inFirstYearMoney <= decimal.MaxValue / amountsIndex
                ? inFirstYearMoney * amountsIndex
                : decimal.MaxValue;
        }

        return new TaxYear(
            number,
            calendarYear,
            amountsIndex,
            incomeIndexes,
            ownIncome,
            previousYearIncome,
            System.IncomeTaxIn(calendarYear, AtStatePensionAge(calendarYear)),
            System.OwnHomeIn(calendarYear),
            firstYearLimit,
            limit);
    }

    /// <summary>The incomes that apply in a calendar year together, each grown by its own index.</summary>
    private decimal OwnIncome(int calendarYear, decimal[] incomeIndexes)
    {
        var total = 0m;
        for (var index = 0; index < incomeIndexes.Length; index++)
        {
            if (Income[index].AppliesIn(calendarYear))
            {
                total += Income[index].Amount * incomeIndexes[index];
            }
        }

        return total;
    }

    /// <summary>Checks the taxation and its <see cref="System"/>.</summary>
    /// <param name="paramName">The name of the parameter the taxation came in, for the exceptions.</param>
    /// <exception cref="ArgumentException">
    /// <see cref="System"/>, the list of incomes or an income in it is <see langword="null"/>, an income's first year is
    /// after its last, or the system is invalid (see <see cref="TaxSystem.Validate"/>).
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="StartYear"/>, <see cref="StatePensionYear"/> or a year of an income is less than 1, an income or
    /// <see cref="PensionAccrual"/> is negative, or a value in the system is out of range.
    /// </exception>
    public void Validate(string? paramName = null)
    {
        if (System is null)
        {
            throw new ArgumentException("The tax system is null.", paramName);
        }

        if (StartYear < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, StartYear, "The start year is less than 1.");
        }

        if (StatePensionYear is < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, StatePensionYear, "The state pension year is less than 1.");
        }

        Validation.NotNegative(PensionAccrual, "The pension accrual", paramName);
        foreach (var income in Validation.Items(Income, "incomes", paramName))
        {
            Validation.Years(income, "an income", paramName);
            Validation.NotNegative(income.Amount, "An income", paramName);
        }

        System.Validate(paramName);
    }
}
