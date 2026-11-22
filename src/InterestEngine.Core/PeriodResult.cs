namespace InterestEngine.Core;

/// <summary>The outcome of one period in one scenario, or a summary of several consecutive periods.</summary>
/// <remarks>
/// <para>
/// Not sealed, so specialised engines can extend it with their own figures.
/// A real value is the nominal value divided by the price index at the moment it occurs: adjustments at the start of
/// a period use the index at the start, everything else the index at the end. Real values therefore don't add up;
/// the difference is the purchasing power lost to inflation.
/// </para>
/// <para>
/// <see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/> turns the results of consecutive
/// periods into one result of the same type that covers them all, as if they were one longer period: see
/// <see cref="Combine(PeriodResult)"/> for how each figure combines.
/// </para>
/// </remarks>
public record PeriodResult
{
    /// <summary>
    /// The number of the period, starting at 1. For a summary of several periods, the number of the last of them; see
    /// <see cref="FirstPeriodNumber"/>.
    /// </summary>
    public required int PeriodNumber { get; init; }

    /// <summary>
    /// How many periods this result covers: 1 for the result of a period, which is what every engine reports, and the
    /// number of periods for a summary of several (<see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/>).
    /// </summary>
    public int PeriodCount { get; init; } = 1;

    /// <summary>
    /// The number of the first period this result covers: <see cref="PeriodNumber"/> for the result of a period, and
    /// <see cref="PeriodNumber"/> - <see cref="PeriodCount"/> + 1 for a summary of several.
    /// </summary>
    public int FirstPeriodNumber => PeriodNumber - PeriodCount + 1;

    /// <summary>The currency of every amount in this result: the currency of the engine that calculated it.</summary>
    public required Currency Currency { get; init; }

    /// <summary>
    /// The interest rate applied in this period. For a summary of several periods, the rates of its periods
    /// compounded, Π(1 + rate) - 1: the rate over the whole span, not per year. A year of months at 5 % a year gives
    /// 5 %, and thirty years give about 332 %.
    /// </summary>
    public required decimal InterestRate { get; init; }

    /// <summary>
    /// The inflation applied in this period; 0 when none was given. For a summary of several periods, the inflation of
    /// its periods compounded, Π(1 + inflation) - 1: the inflation over the whole span, not per year.
    /// </summary>
    public required decimal InflationRate { get; init; }

    /// <summary>
    /// The real interest rate by the Fisher equation: (1 + interest) / (1 + inflation) - 1. For a summary of several
    /// periods it follows from the compounded <see cref="InterestRate"/> and <see cref="InflationRate"/>, so it too is
    /// the rate over the whole span.
    /// </summary>
    public required decimal RealInterestRate { get; init; }

    /// <summary>
    /// The price index at the end of this period: the product of (1 + inflation) over all periods so far.
    /// It is 1 at the start of the calculation.
    /// </summary>
    public required decimal PriceIndex { get; init; }

    /// <summary>The balance at the start of the period, before adjustments: the previous closing balance.</summary>
    public required Amount OpeningBalance { get; init; }

    /// <summary>The net deposits and withdrawals of this period, at its start and its end.</summary>
    public required Amount Adjustment { get; init; }

    /// <summary>The interest earned (or charged) in this period.</summary>
    public required Amount Interest { get; init; }

    /// <summary>The balance at the end of the period: opening balance + adjustment + interest.</summary>
    public required Amount ClosingBalance { get; init; }

    /// <summary>The sum of all adjustments up to and including this period.</summary>
    public required Amount TotalAdjustments { get; init; }

    /// <summary>The sum of all interest up to and including this period.</summary>
    public required Amount TotalInterest { get; init; }

    /// <summary>
    /// Combines this result with the result of the period right after it into one result that covers both, as if they
    /// were one longer period. <see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/> calls it for
    /// every period in turn.
    /// </summary>
    /// <remarks>
    /// <para>The figures of a period result combine as follows:</para>
    /// <list type="bullet">
    /// <item><see cref="OpeningBalance"/> is this result's.</item>
    /// <item><see cref="Adjustment"/> and <see cref="Interest"/>, money that moves in the periods, are summed, nominal
    /// and real alike.</item>
    /// <item><see cref="ClosingBalance"/>, <see cref="PriceIndex"/>, <see cref="TotalAdjustments"/> and
    /// <see cref="TotalInterest"/>, figures of a moment, are <paramref name="next"/>'s, and so is
    /// <see cref="PeriodNumber"/>.</item>
    /// <item><see cref="PeriodCount"/> is the sum of both, and <see cref="Currency"/> is this result's.</item>
    /// <item><see cref="InterestRate"/> and <see cref="InflationRate"/> are compounded, (1 + this) × (1 + next) - 1:
    /// the rate over both together, not per year. The interest rate is so time-weighted: what one unit that stayed in
    /// all along grew by, whenever money came in or went out.</item>
    /// <item><see cref="RealInterestRate"/> follows from the compounded rates by the Fisher equation.</item>
    /// </list>
    /// <para>
    /// A derived result overrides it to combine its own figures as well, starting from the figures this one combines:
    /// <c>new MyResult(base.Combine(next)) { … }</c>. The results of a derived type that doesn't can't be summarized.
    /// </para>
    /// </remarks>
    /// <param name="next">
    /// The result of the period right after the ones this result covers, of the same type and from the same
    /// calculation. <see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/> checks that before it
    /// combines.
    /// </param>
    /// <returns>A result that covers the periods of both.</returns>
    protected virtual PeriodResult Combine(PeriodResult next)
    {
        ArgumentNullException.ThrowIfNull(next);

        // Compounded, so a summary's rate is the rate over its whole span: (1 + r1)(1 + r2)… - 1.
        var interestRate = (1m + InterestRate) * (1m + next.InterestRate) - 1m;
        var inflationRate = (1m + InflationRate) * (1m + next.InflationRate) - 1m;

        return new PeriodResult
        {
            PeriodNumber = next.PeriodNumber,
            PeriodCount = PeriodCount + next.PeriodCount,
            Currency = Currency,
            InterestRate = interestRate,
            InflationRate = inflationRate,
            RealInterestRate = (1m + interestRate) / (1m + inflationRate) - 1m,
            PriceIndex = next.PriceIndex,
            OpeningBalance = OpeningBalance,
            Adjustment = Adjustment + next.Adjustment,
            Interest = Interest + next.Interest,
            ClosingBalance = next.ClosingBalance,
            TotalAdjustments = next.TotalAdjustments,
            TotalInterest = next.TotalInterest,
        };
    }

    /// <summary>
    /// Combines two results in order, for <see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/>,
    /// which can't call the protected <see cref="Combine(PeriodResult)"/> itself.
    /// </summary>
    /// <param name="earlier">The result that comes first.</param>
    /// <param name="next">The result of the period right after it.</param>
    /// <returns>A result that covers the periods of both.</returns>
    internal static PeriodResult CombineInOrder(PeriodResult earlier, PeriodResult next) => earlier.Combine(next);
}
