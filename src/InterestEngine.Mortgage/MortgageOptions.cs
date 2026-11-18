using InterestEngine.Core;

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
    public required RepaymentType RepaymentType { get; init; }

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
}
