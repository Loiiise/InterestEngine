using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Mortgage;

/// <summary>
/// The income tax of the owner of a mortgage, settled once every tax year: what the deductible interest of the year and
/// the imputed rent on the home change in the income tax on the owner's own income.
/// </summary>
/// <remarks>
/// It holds the settings only, so the calculator stays stateless: every simulation carries the <see cref="TaxYear"/> it
/// is in, which adds to the year of the taxation how much the home value has grown and the interest deducted so far.
/// </remarks>
internal sealed class HomeOwnerTax
{
    private readonly Taxation _taxation;
    private readonly decimal _homeValue;
    private readonly Indexation _homeValueIndexation;

    /// <summary>Creates the tax from checked settings.</summary>
    /// <param name="taxation">How the owner is taxed.</param>
    /// <param name="homeValue">The value of the home in the first year.</param>
    /// <param name="homeValueIndexation">How the home value changes from year to year.</param>
    public HomeOwnerTax(Taxation taxation, decimal homeValue, Indexation homeValueIndexation)
    {
        _taxation = taxation;
        _homeValue = homeValue;
        _homeValueIndexation = homeValueIndexation;
    }

    /// <summary>The first tax year of a calculation: the home value as given, and no interest yet.</summary>
    public TaxYear FirstYear => new(_taxation.FirstTaxYear(), HomeValueIndex: 1m, DeductibleInterest: 0m);

    /// <summary>
    /// The tax year after another: the year of the taxation and the home value move on with the inflation of the year
    /// before, and no interest has been deducted yet.
    /// </summary>
    /// <param name="year">The year before.</param>
    /// <param name="inflationRate">The inflation over <paramref name="year"/>.</param>
    public TaxYear NextYear(TaxYear year, decimal inflationRate) => new(
        _taxation.NextTaxYear(year.Year, inflationRate),
        year.HomeValueIndex * _homeValueIndexation.Factor(inflationRate),
        DeductibleInterest: 0m);

    /// <summary>
    /// Settles a tax year once its deductible interest is complete: the income tax on the own income alone minus the
    /// income tax with the deductible interest and the imputed rent, under the rules of its calendar year.
    /// </summary>
    /// <param name="year">The tax year.</param>
    /// <returns>The settlement in money of the year; nothing in a year without an income tax.</returns>
    public Settlement Settle(TaxYear year)
    {
        var taxYear = year.Year;
        if (taxYear.IncomeTax is null)
        {
            return default;
        }

        var ownIncome = new IncomeTaxItems { OwnIncome = taxYear.OwnIncome };
        var withHome = taxYear.IncomeTaxOn(ownIncome with
        {
            HomeValue = _homeValue * year.HomeValueIndex,
            DeductibleInterest = year.DeductibleInterest,
        });
        var withoutHome = taxYear.IncomeTaxOn(ownIncome);

        return new Settlement(withHome.ImputedRent, withHome.ExcessImputedRentDeduction, withoutHome.Tax - withHome.Tax);
    }

    /// <summary>A tax year of a calculation, as far as the calculation has got.</summary>
    /// <param name="Year">The year of the taxation: its incomes and rules.</param>
    /// <param name="HomeValueIndex">How much the home value has grown since the first year.</param>
    /// <param name="DeductibleInterest">The deductible interest of the year so far.</param>
    public sealed record TaxYear(Tax.TaxYear Year, decimal HomeValueIndex, decimal DeductibleInterest);

    /// <summary>The settlement of a tax year, in money of that year.</summary>
    /// <param name="ImputedRent">The imputed rent of the year.</param>
    /// <param name="ExcessImputedRentDeduction">What is deducted because the imputed rent exceeds the interest.</param>
    /// <param name="TaxBenefit">What the mortgage saves in income tax in the year.</param>
    public readonly record struct Settlement(decimal ImputedRent, decimal ExcessImputedRentDeduction, decimal TaxBenefit);
}
