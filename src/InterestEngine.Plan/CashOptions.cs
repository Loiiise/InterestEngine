using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// The cash account of a plan (betaalrekening): every income comes in and every expense goes out here, and what the rules
/// don't move stays here.
/// </summary>
public sealed record CashOptions
{
    /// <summary>
    /// The interest per year on cash, fixed or a range, as an effective rate: 0 % unless set. It is charged on a balance
    /// below zero too.
    /// </summary>
    public Rate AnnualInterestRate { get; init; }

    /// <summary>
    /// What cash keeps before any <see cref="Save"/> takes something (buffer), in money of the first year: it follows
    /// <see cref="ReserveIndexation"/>. It doesn't hold back spending or repayments. It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal Reserve { get; init; }

    /// <summary>How <see cref="Reserve"/> changes from year to year. <see cref="Indexation.Inflation"/> unless set.</summary>
    public Indexation ReserveIndexation { get; init; } = Indexation.Inflation;
}
