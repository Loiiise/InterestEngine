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
/// It describes one taxpayer: fiscal partners are left out. For partners, enter the partner who takes the deductions,
/// and give the capital taxes twice the allowance. Every engine also works out its taxes on its own, against the own
/// income alone, so the taxes of one person's engines aren't combined: a mortgage and a pension in the same year don't
/// share the brackets their deductions fall in, and every pot has the whole allowance of a capital tax and its own
/// losses.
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
