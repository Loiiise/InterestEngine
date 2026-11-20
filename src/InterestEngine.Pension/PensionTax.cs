using InterestEngine.Tax;

namespace InterestEngine.Pension;

/// <summary>
/// The income tax of the owner of a pension, settled once a year: what deducting the contribution saves, and what the
/// payout costs, both on top of the owner's own income.
/// </summary>
/// <remarks>
/// It holds the settings only, so the calculator stays stateless: every simulation carries the <see cref="TaxYear"/> it
/// is in. The amounts of the settings are in money of the first year, and a tax year holds how much each has grown since.
/// </remarks>
internal sealed class PensionTax
{
    private readonly Taxation _taxation;
    private readonly Income[] _incomes;

    /// <summary>Creates the tax from a checked taxation.</summary>
    /// <param name="taxation">How the owner is taxed.</param>
    public PensionTax(Taxation taxation)
    {
        _taxation = taxation;
        _incomes = [.. taxation.Income];
    }

    /// <summary>
    /// The first tax year of a calculation: every amount as given, and no contributions yet. It has no year before it, so
    /// its own income stands in for last year's.
    /// </summary>
    public TaxYear FirstYear
    {
        get
        {
            var year = new TaxYear(1, 1m, Array.ConvertAll(_incomes, _ => 1m), PreviousIncome: 0m, NotDeducted: 0m);
            return year with { PreviousIncome = OwnIncome(year) };
        }
    }

    /// <summary>
    /// The tax year after another: the tax amounts and every income follow their indexation with the inflation of the
    /// year before, whose own income becomes last year's.
    /// </summary>
    /// <param name="year">The year before.</param>
    /// <param name="inflationRate">The inflation over <paramref name="year"/>.</param>
    public TaxYear NextYear(TaxYear year, decimal inflationRate)
    {
        var incomeIndexes = new decimal[_incomes.Length];
        for (var index = 0; index < incomeIndexes.Length; index++)
        {
            incomeIndexes[index] = year.IncomeIndexes[index] * _incomes[index].Indexation.Factor(inflationRate);
        }

        return year with
        {
            Number = year.Number + 1,
            AmountsIndex = year.AmountsIndex * _taxation.System.AmountsIndexation.Factor(inflationRate),
            IncomeIndexes = incomeIndexes,
            PreviousIncome = OwnIncome(year),
        };
    }

    /// <summary>
    /// Deducts a contribution in a tax year: the part up to the deduction limit, and what deducting it saves in income tax.
    /// The part that isn't deducted comes back tax-free with the payouts.
    /// </summary>
    /// <param name="year">The tax year.</param>
    /// <param name="contribution">The contribution, 0 or more.</param>
    /// <returns>The deducted part, the refund, and the tax year after the contribution.</returns>
    public (decimal Deducted, decimal Refund, TaxYear Year) Contribute(TaxYear year, decimal contribution)
    {
        if (contribution <= 0m)
        {
            return (0m, 0m, year);
        }

        var ownIncome = OwnIncome(year);
        var deducted = Deducted(year, ownIncome, contribution);
        var refund = IncomeTaxIn(year) is { } rules
            ? Tax(rules, year, new IncomeTaxItems { OwnIncome = ownIncome })
                - Tax(rules, year, new IncomeTaxItems { OwnIncome = ownIncome, Deductions = deducted })
            : 0m;
        return (deducted, refund, year with { NotDeducted = year.NotDeducted + (contribution - deducted) });
    }

    /// <summary>
    /// Taxes a payout in a tax year, on top of the own income, after the contributions that were not deducted have come
    /// back tax-free (saldomethode).
    /// </summary>
    /// <param name="year">The tax year.</param>
    /// <param name="payout">The payout, 0 or more.</param>
    /// <returns>The tax, and the tax year after the payout.</returns>
    public (decimal Tax, TaxYear Year) PayOut(TaxYear year, decimal payout)
    {
        if (payout <= 0m)
        {
            return (0m, year);
        }

        var taxFree = Math.Min(payout, year.NotDeducted);
        var ownIncome = OwnIncome(year);
        var tax = IncomeTaxIn(year) is { } rules
            ? Tax(rules, year, new IncomeTaxItems { OwnIncome = ownIncome, Additions = payout - taxFree })
                - Tax(rules, year, new IncomeTaxItems { OwnIncome = ownIncome })
            : 0m;
        return (tax, year with { NotDeducted = year.NotDeducted - taxFree });
    }

    /// <summary>
    /// The part of a contribution that is deducted: all of it without a deduction limit, and otherwise at most the limit,
    /// which the formula of the system gives in money of the first year, never below 0.
    /// </summary>
    private decimal Deducted(TaxYear year, decimal ownIncome, decimal contribution)
    {
        if (_taxation.System.PensionDeductionLimit is not { } deductionLimit)
        {
            return contribution;
        }

        // The incomes go in, and the limit comes out, in money of the first year, against this year's tax amounts.
        var limit = Math.Max(0m, deductionLimit(new DeductionLimitContext(
            _taxation.CalendarYear(year.Number),
            ownIncome / year.AmountsIndex,
            year.PreviousIncome / year.AmountsIndex,
            _taxation.PensionAccrual)));

        // Compared before it is raised, so a limit too large to raise deducts the whole contribution.
        return limit >= contribution / year.AmountsIndex
            ? contribution
            : Math.Min(contribution, limit * year.AmountsIndex);
    }

    /// <summary>The income tax that applies in a tax year, at the owner's age: <see langword="null"/> when none does.</summary>
    private IncomeTax? IncomeTaxIn(TaxYear year)
    {
        var calendarYear = _taxation.CalendarYear(year.Number);
        return _taxation.System.IncomeTaxIn(calendarYear, _taxation.AtStatePensionAge(calendarYear));
    }

    /// <summary>The tax on some items in a tax year, without the own home, which the pension has nothing to do with.</summary>
    private static decimal Tax(IncomeTax rules, TaxYear year, IncomeTaxItems items) =>
        rules.Calculate(items, ownHome: null, year.AmountsIndex).Tax;

    /// <summary>The incomes that apply in a tax year together, each grown by its own index.</summary>
    private decimal OwnIncome(TaxYear year)
    {
        var calendarYear = _taxation.CalendarYear(year.Number);
        var total = 0m;
        for (var index = 0; index < _incomes.Length; index++)
        {
            if (_incomes[index].AppliesIn(calendarYear))
            {
                total += _incomes[index].Amount * year.IncomeIndexes[index];
            }
        }

        return total;
    }

    /// <summary>A tax year of a calculation, as far as the calculation has got.</summary>
    /// <param name="Number">The year of the calculation, starting at 1.</param>
    /// <param name="AmountsIndex">How much the tax amounts have grown since the first year.</param>
    /// <param name="IncomeIndexes">How much every income has grown since the first year, in the order of the incomes.</param>
    /// <param name="PreviousIncome">
    /// The own income of the year before, in money of that year; in the first year, its own income.
    /// </param>
    /// <param name="NotDeducted">The contributions so far that were not deducted and haven't come back yet.</param>
    public sealed record TaxYear(
        int Number,
        decimal AmountsIndex,
        IReadOnlyList<decimal> IncomeIndexes,
        decimal PreviousIncome,
        decimal NotDeducted);
}
