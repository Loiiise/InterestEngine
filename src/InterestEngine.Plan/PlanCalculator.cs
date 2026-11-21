using InterestEngine.CompoundInterest;
using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// Calculates a household's money month by month: what comes in and goes out, a cash account, and accounts such as
/// savings, investments and loans, with rules that decide where the money goes. It follows one scenario; use
/// <see cref="ScenarioPlanCalculator"/> when a rate is a range.
/// </summary>
/// <remarks>
/// <para>
/// Every account runs on the engine of its kind, and so does cash: a <see cref="PotAccount"/> on a
/// <see cref="CompoundInterestCalculator"/>. The engines keep their own schedules; every deposit and withdrawal is the
/// plan's. Every month the plan picks the rates once, from one rate path: the inflation, which every account shares, and a
/// position from 0 to 1 at which it places the annual rate range of every account, so their rates move together. Each
/// account gets its rate and the inflation as fixed annual rates, and turns them into monthly ones its own way.
/// </para>
/// <para>A month goes in this order:</para>
/// <list type="number">
/// <item>At the start of every year after the first, every amount follows its indexation with the inflation of the year
/// before: the items of the cash flow, the reserve and the amounts of the rules.</item>
/// <item>The income comes in and the spending goes out of cash, and so do the repayments of every <see cref="Repay"/>.
/// What cash can't pay, the <see cref="PlanOptions.Withdrawals"/> refill, in order; anything still missing takes cash below
/// zero.</item>
/// <item>Every <see cref="Save"/> takes its turn, in order, from what cash holds above its reserve and from its
/// <see cref="Save.PaidFrom"/> pots.</item>
/// <item>Cash and every account calculate the month. All the money above moves at the start of the month, so it earns, or
/// misses, the month's interest.</item>
/// </list>
/// <para>
/// The starting amount of a calculation is what cash holds at the start; every account starts with its own balance. The
/// adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a <see cref="PeriodInput"/> go to
/// cash: those at the start of a month come in before the rules, those at its end after them.
/// <see cref="PeriodInput.InterestRate"/> replaces the annual rate of cash for that month, and
/// <see cref="PeriodInput.InflationRate"/> the inflation; both are annual.
/// </para>
/// </remarks>
public sealed class PlanCalculator : IInterestEngine<PlanPeriodResult>
{
    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The plan.</param>
    /// <param name="rateSelector">
    /// Picks each month's inflation and the position of the rates. Leave <see langword="null"/> to accept fixed rates
    /// only, or pass a <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// In <paramref name="options"/>, the reserve, an amount of the cash flow, or an amount or target of a
    /// <see cref="Save"/> is negative; a real target, or the amount of its item, is not positive, or it takes fewer than
    /// one year; a share is not above 0 and at most 1; a repayment is not positive; or the options of a pot have a value
    /// that is not defined.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// In <paramref name="options"/>: the cash options, the cash flow, a list or an item in it is <see langword="null"/>;
    /// an item of the cash flow has no name, start or end, or has a real target and another indexation than inflation; an
    /// account has no name, or shares it with another; a pot has no options, isn't monthly, makes contributions of its
    /// own, or has an inflation or a taxation of its own; a rule has no start, end or account; a rule,
    /// <see cref="Save.PaidFrom"/> or <see cref="PlanOptions.Withdrawals"/> names a pot that isn't one of the accounts, or
    /// names one twice; a <see cref="Save"/> pays from the pot it saves into, or from pots without an amount or a target;
    /// or a rate is a range and no <paramref name="rateSelector"/> is given.
    /// </exception>
    public PlanCalculator(PlanOptions options, IRateSelector? rateSelector = null)
    {
        Validate(options, rateSelector);
        Options = options;
    }

    /// <summary>The plan.</summary>
    public PlanOptions Options { get; }

    /// <summary>The length of one period: always <see cref="Period.Month"/>, as incomes and spending are monthly.</summary>
    public Period Period => Period.Month;

    /// <inheritdoc />
    public PlanPeriodResult CalculateFinal(decimal startingAmount, int periods) => throw new NotImplementedException();

    /// <inheritdoc />
    public PlanPeriodResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public IReadOnlyList<PlanPeriodResult> CalculatePeriods(decimal startingAmount, int periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public IReadOnlyList<PlanPeriodResult> CalculatePeriods(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public IInterestSimulation<PlanPeriodResult> StartSimulation(decimal startingAmount) =>
        throw new NotImplementedException();

    /// <summary>Checks the plan.</summary>
    private static void Validate(PlanOptions options, IRateSelector? rateSelector) =>
        throw new NotImplementedException();
}
