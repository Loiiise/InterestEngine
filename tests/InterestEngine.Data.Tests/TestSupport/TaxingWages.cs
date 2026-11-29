using System.Globalization;
using System.Reflection;

namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// OECD Taxing Wages: the income tax and employee contributions of a single person without children at 67, 100 and
/// 167 % of the average wage, for the euro countries that are OECD members, from 2000 on. It's an independent
/// calculation of the same rules, so a version that misses it by more than its notes explain has a mistake.
/// </summary>
/// <remarks>The figures and where they come from are in <c>TaxingWages.csv</c>, embedded in the test assembly.</remarks>
internal static class TaxingWages
{
    private static readonly Lazy<IReadOnlyList<TaxingWagesRow>> Rows = new(Read);

    /// <summary>Every row, in the order of the file.</summary>
    public static IReadOnlyList<TaxingWagesRow> All => Rows.Value;

    /// <summary>The row of a country, year and wage level.</summary>
    public static TaxingWagesRow Row(Country country, int year, int wageLevel) =>
        All.Single(row => row.Country == country && row.Year == year && row.WageLevel == wageLevel);

    /// <summary>
    /// The income tax plus employee contributions of a version on a row's wage: the version in force in the row's year,
    /// with what depends on the person rather than the tax system taken off the wage
    /// (<see cref="TaxingWagesRow.PersonalDeductions"/>) or added to the taxable income (<see cref="TaxingWagesRow.TaxableAdditions"/>).
    /// </summary>
    public static decimal Calculate(TaxingWagesRow row)
    {
        var tax = TaxSystemPresets.For(row.Country, row.Year).IncomeTaxIn(row.Year)
            ?? throw new InvalidOperationException($"{row.Country} has no income tax in {row.Year}.");
        return tax.Calculate(new IncomeTaxItems { OwnIncome = row.GrossWage - row.PersonalDeductions, Additions = row.TaxableAdditions }).Tax;
    }

    private static IReadOnlyList<TaxingWagesRow> Read()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("TaxingWages.csv")
            ?? throw new InvalidOperationException("TaxingWages.csv isn't embedded.");
        using var reader = new StreamReader(stream);
        var lines = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return
        [
            .. lines.Where(line => !line.StartsWith('#')).Skip(1).Select(line => line.Split(',')).Select(fields => new TaxingWagesRow(
                Enum.Parse<Country>(fields[0]),
                int.Parse(fields[1], CultureInfo.InvariantCulture),
                int.Parse(fields[2], CultureInfo.InvariantCulture),
                decimal.Parse(fields[3], CultureInfo.InvariantCulture),
                decimal.Parse(fields[4], CultureInfo.InvariantCulture),
                decimal.Parse(fields[8], CultureInfo.InvariantCulture),
                decimal.Parse(fields[9], CultureInfo.InvariantCulture))),
        ];
    }
}

/// <summary>One row of <see cref="TaxingWages"/>.</summary>
/// <param name="Country">The country.</param>
/// <param name="Year">The calendar year of the figures.</param>
/// <param name="WageLevel">The wage as a percentage of the average wage: 67, 100 or 167.</param>
/// <param name="GrossWage">The gross wage, in euros.</param>
/// <param name="PersonalDeductions">
/// What OECD takes off the wage before the tax that depends on the person rather than on the tax system: the occupational
/// pension contributions of the Dutch average worker, which are withheld before the fiscal wage (<i>fiscaal loon</i>),
/// and the tax- and contribution-free inflation bonus OECD assumes in Germany in 2023 and 2024
/// (<i>Inflationsausgleichsprämie</i>), which was up to the employer.
/// </param>
/// <param name="Total">The income tax, central and local, plus the employee contributions, in euros.</param>
/// <param name="TaxableAdditions">
/// What OECD taxes beside the wage, without contributions: the German energy price allowance of 2022
/// (<i>Energiepreispauschale</i>), a one-off payment.
/// </param>
internal sealed record TaxingWagesRow(
    Country Country, int Year, int WageLevel, decimal GrossWage, decimal PersonalDeductions, decimal Total, decimal TaxableAdditions);
