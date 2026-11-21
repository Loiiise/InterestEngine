namespace InterestEngine.Mortgage;

/// <summary>
/// An additional loan part (leningdeel) of a mortgage, next to the main one: its own principal, paid off in its own way
/// at its own agreed rate. It shares the follow-up rate, the interest rate convention and the inflation of the
/// <see cref="MortgageOptions"/> it belongs to.
/// </summary>
public sealed record MortgagePart
{
    /// <summary>The amount borrowed in this part. It must be positive.</summary>
    public required decimal Principal { get; init; }

    /// <summary>How this part is paid off.</summary>
    public required MortgageRepaymentType RepaymentType { get; init; }

    /// <summary>
    /// The interest per year agreed for this part, as a fraction. It applies for the first fixed-rate period and must
    /// be greater than -100 %.
    /// </summary>
    public required decimal AnnualInterestRate { get; init; }

    /// <summary>The term of this part in months: 360, 30 years, unless set.</summary>
    public int TermInMonths { get; init; } = 360;

    /// <summary>
    /// The number of months the rate of this part stays fixed, as <see cref="MortgageOptions.FixedRatePeriodInMonths"/>
    /// describes. <see langword="null"/> keeps the agreed rate for the whole term.
    /// </summary>
    public int? FixedRatePeriodInMonths { get; init; }

    /// <summary>
    /// The number of months, counted from the first month of the calculation, in which the interest of this part is
    /// deductible, as <see cref="MortgageOptions.InterestDeductionMonths"/> describes: 360 for an annuity or linear part
    /// and none for an interest-only part unless set. It must be 0 or more.
    /// </summary>
    public int? InterestDeductionMonths { get; init; }
}
