namespace InterestEngine.Tax;

/// <summary>What an <see cref="IncomeTax"/> taxes in one year, in money of that year.</summary>
public readonly record struct IncomeTaxItems
{
    /// <summary>
    /// The taxpayer's own income, such as wages or a pension from an employer: the sum of the incomes of
    /// <see cref="Taxation.Income"/> that apply in the year.
    /// </summary>
    public decimal OwnIncome { get; init; }

    /// <summary>Income an engine adds on top of the own income, such as the payout of a pension it calculates.</summary>
    public decimal Additions { get; init; }

    /// <summary>
    /// What an engine deducts from the income, such as a deductible pension contribution. It is deducted at the full rate:
    /// <see cref="OwnHomeTax.MaximumDeductionRate"/> doesn't apply to it.
    /// </summary>
    public decimal Deductions { get; init; }

    /// <summary>The value of the own home, on which <see cref="OwnHomeTax.ImputedRent"/> is charged.</summary>
    public decimal HomeValue { get; init; }

    /// <summary>
    /// The months of the year in which the home was the own home, from 0 to 12: the imputed rent on
    /// <see cref="HomeValue"/> counts for that part of the year (naar tijdsgelang). <see langword="null"/> (the default)
    /// counts the whole year.
    /// </summary>
    public int? OwnHomeMonths { get; init; }

    /// <summary>Checks that <see cref="OwnHomeMonths"/>, when set, is from 0 to 12.</summary>
    /// <param name="paramName">The name of the parameter the items came in, for the exception.</param>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="OwnHomeMonths"/> is less than 0 or more than 12.</exception>
    internal void Validate(string paramName)
    {
        if (OwnHomeMonths is < 0 or > 12)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                OwnHomeMonths,
                "The months in which the home was the own home are not from 0 to 12.");
        }
    }

    /// <summary>The interest on the debt for the own home that is deductible this year.</summary>
    public decimal DeductibleInterest { get; init; }
}
