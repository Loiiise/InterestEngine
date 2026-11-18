using InterestEngine.Core;

namespace InterestEngine.Mortgage;

/// <summary>
/// Calculates the cost of a Dutch mortgage month by month: one or more loan parts, each paid off as an annuity,
/// linearly or interest-only, with fixed-rate periods. It follows one scenario; use
/// <see cref="ScenarioMortgageCalculator"/> when the follow-up rate or the inflation is a range.
/// </summary>
/// <remarks>
/// <para>
/// The starting amount of a calculation is the amount borrowed: each of the
/// <see cref="MortgageOptions.AdditionalParts"/> takes its own principal, and the main loan part takes the rest. Every
/// part runs on an engine of its own. Every month the calculator picks the follow-up rate and the inflation once, for
/// all parts, so every part sees the same inflation, also in a random run.
/// </para>
/// <para>
/// Each part pays at the end of every month, recalculated from the debt it still owes: an annuity pays the same while
/// its rate stays the same, a linear part repays the same every month, and an interest-only part pays only interest. In
/// the last month of its term, and in any month after it, a part repays everything it still owes.
/// </para>
/// <para>
/// A part pays its agreed rate for its first fixed-rate period. After that it is fixed again every fixed-rate period,
/// at the follow-up rate of the month the period starts in. In a random run that rate holds for the whole period, while
/// the inflation moves every month.
/// </para>
/// <para>
/// Every rate is annual, also in a <see cref="PeriodInput"/>: <see cref="PeriodInput.InterestRate"/> replaces the
/// follow-up rate of that month, so only the parts fixed again that month take it, and
/// <see cref="PeriodInput.InflationRate"/> replaces the inflation of that month. The results report monthly rates.
/// </para>
/// <para>
/// The adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a <see cref="PeriodInput"/>
/// go to the main part, in full: a negative adjustment is an extra repayment, a positive one extra borrowing. The
/// payments after it are recalculated, so an extra repayment lowers them and keeps the end of the term.
/// </para>
/// </remarks>
public sealed class MortgageCalculator : IInterestEngine<MortgagePeriodResult>
{
    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each month's annual follow-up rate and inflation. Leave <see langword="null"/> to accept fixed rates only,
    /// or pass a <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// In <paramref name="options"/>, a repayment type or the interest rate convention is not a defined value, an
    /// agreed rate is -100 % or lower, a term or a fixed-rate period is shorter than a month, or the principal of an
    /// additional part is not positive.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// In <paramref name="options"/>, the additional parts are <see langword="null"/> or contain
    /// <see langword="null"/>, or the follow-up rate or the inflation is a range and no <paramref name="rateSelector"/>
    /// is given.
    /// </exception>
    public MortgageCalculator(MortgageOptions options, IRateSelector? rateSelector = null)
    {
        Validate(options, rateSelector);
        Options = options;
    }

    /// <summary>The configuration.</summary>
    public MortgageOptions Options { get; }

    /// <summary>The length of one period: always <see cref="Period.Month"/>, as Dutch mortgages are paid monthly.</summary>
    public Period Period => Period.Month;

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public MortgagePeriodResult CalculateFinal(decimal startingAmount, int periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public MortgagePeriodResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public IReadOnlyList<MortgagePeriodResult> CalculatePeriods(decimal startingAmount, int periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public IReadOnlyList<MortgagePeriodResult> CalculatePeriods(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public IInterestSimulation<MortgagePeriodResult> StartSimulation(decimal startingAmount) =>
        throw new NotImplementedException();

    /// <summary>Checks the options.</summary>
    private static void Validate(MortgageOptions options, IRateSelector? rateSelector) =>
        throw new NotImplementedException();
}
