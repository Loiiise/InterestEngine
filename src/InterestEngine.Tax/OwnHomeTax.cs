namespace InterestEngine.Tax;

/// <summary>
/// How the own home counts in the income tax over a range of calendar years: an imputed rent on its value, the interest
/// on its debt as a deduction, a deduction when the imputed rent is higher, and a maximum rate the deduction saves.
/// </summary>
/// <remarks>
/// They form a timeline of their own, beside <see cref="TaxSystem.IncomeTax"/>, because they change on their own: the
/// Dutch deduction for an imputed rent above the interest (Wet Hillen) shrinks every year until it is gone. In a year
/// without these rules the home plays no part in the income tax.
/// </remarks>
public sealed record OwnHomeTax : IYearRange
{
    /// <inheritdoc />
    public int? FromYear { get; init; }

    /// <inheritdoc />
    public int? UntilYear { get; init; }

    /// <summary>
    /// The imputed rent (eigenwoningforfait): brackets on the home value, added to the income.
    /// <see cref="Brackets.Empty"/> (the default) charges none.
    /// </summary>
    public Brackets ImputedRent { get; init; } = Brackets.Empty;

    /// <summary>
    /// The share of the imputed rent above the deductible interest that is deducted again (Wet Hillen), from 0 to 1.
    /// 0 unless set.
    /// </summary>
    public decimal ExcessImputedRentDeduction { get; init; }

    /// <summary>
    /// The highest rate at which a deduction for the own home saves tax (aftrekbeperking), as a fraction:
    /// the part of the deduction that falls in a bracket with a higher rate saves only this rate.
    /// <see langword="null"/> (the default) means no maximum.
    /// </summary>
    public decimal? MaximumDeductionRate { get; init; }
}
