using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Mortgage;

/// <summary>
/// The income tax of the owner of a mortgage, settled once every tax year: what the deductible interest of the year and
/// the imputed rent on the home change in the income tax on the owner's own income.
/// </summary>
/// <remarks>
/// It holds the settings only, so the calculator stays stateless: every simulation carries the <see cref="TaxYear"/> it
/// is in. The amounts of the settings are in money of the first year, and a tax year holds how much each has grown since.
/// </remarks>
internal sealed class HomeOwnerTax
{
    private readonly Taxation _taxation;
    private readonly Income[] _incomes;
    private readonly decimal _homeValue;
    private readonly Indexation _homeValueIndexation;

    /// <summary>Creates the tax from checked settings.</summary>
    /// <param name="taxation">How the owner is taxed.</param>
    /// <param name="homeValue">The value of the home in the first year.</param>
    /// <param name="homeValueIndexation">How the home value changes from year to year.</param>
    public HomeOwnerTax(Taxation taxation, decimal homeValue, Indexation homeValueIndexation)
    {
        _taxation = taxation;
        _incomes = [.. taxation.Income];
        _homeValue = homeValue;
        _homeValueIndexation = homeValueIndexation;
    }

    /// <summary>The first tax year of a calculation: every amount as given, and no interest yet.</summary>
    public TaxYear FirstYear => new(1, 1m, 1m, Array.ConvertAll(_incomes, _ => 1m), 0m);

    /// <summary>
    /// The tax year after another: the tax amounts, the home value and every income follow their indexation with the
    /// inflation of the year before, and no interest has been deducted yet.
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

        return new TaxYear(
            year.Number + 1,
            year.AmountsIndex * _taxation.System.AmountsIndexation.Factor(inflationRate),
            year.HomeValueIndex * _homeValueIndexation.Factor(inflationRate),
            incomeIndexes,
            DeductibleInterest: 0m);
    }

    /// <summary>
    /// Settles a tax year once its deductible interest is complete: the income tax on the own income alone minus the
    /// income tax with the deductible interest and the imputed rent, under the rules of its calendar year.
    /// </summary>
    /// <param name="year">The tax year.</param>
    /// <returns>The settlement in money of the year; nothing in a year without an income tax.</returns>
    public Settlement Settle(TaxYear year)
    {
        var calendarYear = _taxation.CalendarYear(year.Number);
        var system = _taxation.System;
        if (system.IncomeTaxIn(calendarYear, _taxation.AtStatePensionAge(calendarYear)) is not { } incomeTax)
        {
            return default;
        }

        var ownHome = system.OwnHomeIn(calendarYear);
        var ownIncome = OwnIncome(year, calendarYear);
        var withHome = incomeTax.Calculate(
            new IncomeTaxItems
            {
                OwnIncome = ownIncome,
                HomeValue = _homeValue * year.HomeValueIndex,
                DeductibleInterest = year.DeductibleInterest,
            },
            ownHome,
            year.AmountsIndex);
        var withoutHome = incomeTax.Calculate(new IncomeTaxItems { OwnIncome = ownIncome }, ownHome, year.AmountsIndex);

        return new Settlement(withHome.ImputedRent, withHome.ExcessImputedRentDeduction, withoutHome.Tax - withHome.Tax);
    }

    /// <summary>The incomes that apply in a calendar year together, each grown by its own index.</summary>
    private decimal OwnIncome(TaxYear year, int calendarYear)
    {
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
    /// <param name="HomeValueIndex">How much the home value has grown since the first year.</param>
    /// <param name="IncomeIndexes">How much every income has grown since the first year, in the order of the incomes.</param>
    /// <param name="DeductibleInterest">The deductible interest of the year so far.</param>
    public sealed record TaxYear(
        int Number,
        decimal AmountsIndex,
        decimal HomeValueIndex,
        IReadOnlyList<decimal> IncomeIndexes,
        decimal DeductibleInterest);

    /// <summary>The settlement of a tax year, in money of that year.</summary>
    /// <param name="ImputedRent">The imputed rent of the year.</param>
    /// <param name="ExcessImputedRentDeduction">What is deducted because the imputed rent exceeds the interest.</param>
    /// <param name="TaxBenefit">What the mortgage saves in income tax in the year.</param>
    public readonly record struct Settlement(decimal ImputedRent, decimal ExcessImputedRentDeduction, decimal TaxBenefit);
}
