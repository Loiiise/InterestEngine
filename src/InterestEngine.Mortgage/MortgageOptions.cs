using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Mortgage;

/// <summary>
/// The configuration of a <see cref="MortgageCalculator"/>: the main loan part, any additional loan parts, and the rates
/// they share. Every rate is per year.
/// </summary>
/// <remarks>
/// The amount borrowed is the starting amount of a calculation. The <see cref="AdditionalParts"/> each take their own
/// principal and the main loan part takes the rest, so a mortgage of one part needs nothing but its main part.
/// </remarks>
public sealed record MortgageOptions
{
    /// <summary>How the main loan part is paid off.</summary>
    public required MortgageRepaymentType RepaymentType { get; init; }

    /// <summary>
    /// The interest per year agreed for the main loan part, as a fraction: <c>0.04m</c> for 4 %. It applies for the
    /// first fixed-rate period, turned into a monthly rate as <see cref="InterestRateConvention"/> describes. It must be
    /// greater than -100 %.
    /// </summary>
    public required decimal AnnualInterestRate { get; init; }

    /// <summary>
    /// The term of the main loan part in months (looptijd): 360, 30 years, unless set. The last month of the term
    /// repays everything still owed.
    /// </summary>
    public int TermInMonths { get; init; } = 360;

    /// <summary>
    /// The number of months the rate of the main loan part stays fixed (rentevaste periode). The agreed rate applies
    /// for the first of these periods; every later one starts at the follow-up rate of its first month.
    /// <see langword="null"/> keeps the agreed rate for the whole term, and 1 makes the rate variable.
    /// </summary>
    public int? FixedRatePeriodInMonths { get; init; }

    /// <summary>
    /// The other loan parts (leningdelen), each with its own principal; none unless set. Together they may take no
    /// more than the amount borrowed.
    /// </summary>
    public IReadOnlyList<MortgagePart> AdditionalParts { get; init; } = [];

    /// <summary>
    /// The interest per year (vervolgrente) a loan part is fixed at again when one of its fixed-rate periods ends,
    /// fixed or a range. <see langword="null"/> fixes each part again at its own agreed rate.
    /// </summary>
    public Rate? FollowUpAnnualInterestRate { get; init; }

    /// <summary>
    /// How the annual interest rates turn into monthly ones. <see cref="AnnualRateConvention.Nominal"/> unless set: the
    /// annual rate divided by 12, the way Dutch lenders charge mortgage interest.
    /// </summary>
    public AnnualRateConvention InterestRateConvention { get; init; } = AnnualRateConvention.Nominal;

    /// <summary>
    /// The inflation per year, fixed or a range, always as an effective rate. <see langword="null"/> means 0 %.
    /// </summary>
    public Rate? AnnualInflationRate { get; init; }

    /// <summary>
    /// The number of months, counted from the first month of the calculation, in which the interest of the main loan part
    /// is deductible: it counts in <see cref="MortgagePeriodResult.DeductibleInterest"/>, taxed or not, and is deducted
    /// when the mortgage is taxed. <see langword="null"/> (the default) gives 360 for an annuity or linear
    /// part and none for an interest-only part, as the Dutch rules for a mortgage taken out since 2013 do; set it for an
    /// older mortgage or one under the transitional rules (overgangsrecht). It must be 0 or more.
    /// </summary>
    public int? InterestDeductionMonths { get; init; }

    /// <summary>
    /// How the owner is taxed: the deduction of the interest (hypotheekrenteaftrek) and the imputed rent
    /// (eigenwoningforfait) of <see cref="Taxation.System"/>, against the owner's own income, each in the calendar years
    /// it applies in. <see langword="null"/> (the default) leaves the mortgage untaxed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The income tax is settled once a year, in the last month of every tax year: the income tax on the owner's own
    /// income alone, minus the income tax with the deductible interest of the year and the imputed rent on
    /// <see cref="HomeValue"/>, is the tax benefit of the year. A year the calculation doesn't complete is not settled.
    /// </para>
    /// <para>
    /// Left out: the imputed rent is charged on the home value of the year itself, where the Dutch rules take the value of
    /// a year earlier; and a loan part whose interest isn't deductible doesn't count as a debt in a capital tax, as it
    /// would in box 3.
    /// </para>
    /// </remarks>
    public Taxation? Taxation { get; init; }

    /// <summary>
    /// The value of the home in the first year of the calculation; it follows <see cref="HomeValueIndexation"/> after
    /// that. Every month reports it, taxed or not, as <see cref="MortgagePeriodResult.HomeValue"/>, with the equity above
    /// the debt as <see cref="MortgagePeriodResult.Equity"/>. A taxed mortgage also charges the imputed rent of
    /// <see cref="Taxation"/> on it, so it is both the market value and the WOZ-waarde. It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal HomeValue { get; init; }

    /// <summary>
    /// How <see cref="HomeValue"/> changes at the start of every year after the first, with the inflation of the year
    /// before. <see cref="Indexation.Inflation"/> unless set.
    /// </summary>
    public Indexation HomeValueIndexation { get; init; } = Indexation.Inflation;

    /// <summary>The currency of every amount the engine takes and returns. <see cref="Currency.EUR"/> unless set.</summary>
    public Currency Currency { get; init; } = Currency.EUR;
}
