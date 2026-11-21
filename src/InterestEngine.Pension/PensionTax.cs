using InterestEngine.Tax;

namespace InterestEngine.Pension;

/// <summary>
/// The income tax of the owner of a pension, settled once a year: what deducting the contribution saves, and what the
/// payout costs, both on top of the owner's own income.
/// </summary>
/// <remarks>
/// It holds the settings only, so the calculator stays stateless: every simulation carries the <see cref="TaxYear"/> it
/// is in, which adds to the year of the taxation the contributions that weren't deducted.
/// </remarks>
internal sealed class PensionTax
{
    private readonly Taxation _taxation;

    /// <summary>Creates the tax from a checked taxation.</summary>
    /// <param name="taxation">How the owner is taxed.</param>
    public PensionTax(Taxation taxation) => _taxation = taxation;

    /// <summary>The first tax year of a calculation: no contributions yet.</summary>
    public TaxYear FirstYear => new(_taxation.FirstTaxYear(), NotDeducted: 0m);

    /// <summary>
    /// The tax year after another: the year of the taxation moves on with the inflation of the year before, and the
    /// contributions that weren't deducted stay.
    /// </summary>
    /// <param name="year">The year before.</param>
    /// <param name="inflationRate">The inflation over <paramref name="year"/>.</param>
    public TaxYear NextYear(TaxYear year, decimal inflationRate) =>
        year with { Year = _taxation.NextTaxYear(year.Year, inflationRate) };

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

        var taxYear = year.Year;
        var deducted = taxYear.DeductibleContributions(contribution);
        var ownIncome = new IncomeTaxItems { OwnIncome = taxYear.OwnIncome };
        var refund = taxYear.IncomeTaxOn(ownIncome).Tax - taxYear.IncomeTaxOn(ownIncome with { Deductions = deducted }).Tax;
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
        var ownIncome = new IncomeTaxItems { OwnIncome = year.Year.OwnIncome };
        var tax = year.Year.IncomeTaxOn(ownIncome with { Additions = payout - taxFree }).Tax
            - year.Year.IncomeTaxOn(ownIncome).Tax;
        return (tax, year with { NotDeducted = year.NotDeducted - taxFree });
    }

    /// <summary>A tax year of a calculation, as far as the calculation has got.</summary>
    /// <param name="Year">The year of the taxation: its incomes, rules and deduction limit.</param>
    /// <param name="NotDeducted">The contributions so far that were not deducted and haven't come back yet.</param>
    public sealed record TaxYear(Tax.TaxYear Year, decimal NotDeducted);
}
