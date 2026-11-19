using InterestEngine.Core;

namespace InterestEngine.Pension;

/// <summary>
/// Calculates what saving for a pension (lijfrente) yields year by year, next to investing the same money elsewhere:
/// contributions during the accumulation years, then payouts during the payout years. It follows one scenario; use
/// <see cref="ScenarioPensionCalculator"/> when the return or the inflation is a range.
/// </summary>
/// <remarks>
/// <para>
/// The same money takes two routes: the pension pot, and the alternative, invested outside a pension. Each runs on an
/// engine of its own. Every year the calculator picks the return and the inflation once, for both, so they see the same
/// market, also in a random run. The results are those of the pension pot, with the alternative's in
/// <see cref="PensionPeriodResult.Alternative"/>.
/// </para>
/// <para>
/// Taxes are not calculated yet, so both routes come out the same. The Dutch tax benefit of a pension will set them
/// apart: contributions to it are deductible in box 1, its pot is exempt from box 3, and its payouts are taxed in box 1,
/// while the alternative is invested from net income and its balance is taxed in box 3.
/// </para>
/// <para>
/// The starting amount is capital both routes start with. Every accumulation year starts with a contribution:
/// <see cref="PensionOptions.Contribution"/>, raised by <see cref="PensionOptions.AnnualContributionIncrease"/> every
/// year after the first. Every payout year ends with a payout, recalculated from what the pot holds as an annuity over
/// the payout years left: it stays the same while the return does, and the last payout year pays out everything left.
/// Any year after it pays out whatever is left. A payout is never negative: a pot below zero pays nothing.
/// </para>
/// <para>
/// Every rate is annual, also in a <see cref="PeriodInput"/>, and so are the rates in the results, as every period is a
/// year.
/// </para>
/// <para>
/// The adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a <see cref="PeriodInput"/>
/// go to both routes, in full. The payouts after them are recalculated, so the payout years keep their end; an
/// adjustment at the end of a year counts from the next year.
/// </para>
/// </remarks>
public sealed class PensionCalculator : IInterestEngine<PensionPeriodResult>
{
    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each year's return and inflation. Leave <see langword="null"/> to accept fixed rates only, or pass a
    /// <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// In <paramref name="options"/>, the accumulation years or the contribution are negative, the payout years are
    /// fewer than one, or the annual contribution increase is -100 % or lower.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// In <paramref name="options"/>, the return or the inflation is a range and no <paramref name="rateSelector"/> is
    /// given.
    /// </exception>
    public PensionCalculator(PensionOptions options, IRateSelector? rateSelector = null)
    {
        Validate(options, rateSelector);
        Options = options;
    }

    /// <summary>The configuration.</summary>
    public PensionOptions Options { get; }

    /// <summary>
    /// The length of one period: always <see cref="Period.Year"/>, as the taxes that set a pension apart are settled
    /// yearly.
    /// </summary>
    public Period Period => Period.Year;

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public PensionPeriodResult CalculateFinal(decimal startingAmount, int periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public PensionPeriodResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public IReadOnlyList<PensionPeriodResult> CalculatePeriods(decimal startingAmount, int periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public IReadOnlyList<PensionPeriodResult> CalculatePeriods(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="startingAmount"/> is negative.</exception>
    public IInterestSimulation<PensionPeriodResult> StartSimulation(decimal startingAmount) =>
        throw new NotImplementedException();

    /// <summary>Checks the options.</summary>
    private static void Validate(PensionOptions options, IRateSelector? rateSelector) =>
        throw new NotImplementedException();
}
