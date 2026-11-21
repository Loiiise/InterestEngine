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
public sealed partial class PlanCalculator : IInterestEngine<PlanPeriodResult>
{
    private const string OptionsName = "options";

    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioPlanCalculator to calculate "
        + "all four.";

    /// <summary>What the path is asked for when a rate is a range: a position anywhere from 0 to 1.</summary>
    private static readonly Rate Positions = Rate.Range(0m, 1m);

    private readonly IRateSelector _rateSelector;
    private readonly CompoundInterestCalculator _cash;
    private readonly PotAccount[] _pots;
    private readonly CompoundInterestCalculator[] _potEngines;
    private readonly bool _potRateIsRange;
    private readonly Item[] _items;
    private readonly Repayment[] _repayments;
    private readonly Saving[] _savings;
    private readonly int[] _withdrawals;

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
        _rateSelector = rateSelector ?? FixedRates.Instance;

        // The engines take the rates the plan picks, always fixed, so they never draw rates of their own.
        _cash = new CompoundInterestCalculator(
            new CompoundInterestOptions { Period = Period.Month, AnnualInterestRate = options.Cash.AnnualInterestRate },
            FixedRates.Instance);
        _pots = [.. options.Accounts.Cast<PotAccount>()];
        _potEngines = Array.ConvertAll(_pots, pot => new CompoundInterestCalculator(pot.Options, FixedRates.Instance));
        _potRateIsRange = Array.Exists(_pots, pot => pot.Options.AnnualInterestRate.IsRange);

        var cashFlow = options.CashFlow;
        List<Item> items = [.. cashFlow.Income.Select(item => Item.Of(item, isIncome: true))];
        if (cashFlow.Rent is { } rent)
        {
            items.Add(Item.Of(rent, isIncome: false));
        }

        if (cashFlow.LivingCosts is { } livingCosts)
        {
            items.Add(Item.Of(livingCosts, isIncome: false));
        }

        items.AddRange(cashFlow.OtherExpenses.Select(item => Item.Of(item, isIncome: false)));
        _items = [.. items];

        _repayments = [.. options.Allocation.OfType<Repay>().Select(rule => new Repayment(rule, IndexOf(rule.Account)))];
        _savings =
        [
            .. options.Allocation.OfType<Save>()
                .Select(rule => new Saving(rule, IndexOf(rule.Account), [.. rule.PaidFrom.Select(IndexOf)])),
        ];
        _withdrawals = [.. options.Withdrawals.Select(IndexOf)];
    }

    /// <summary>The plan.</summary>
    public PlanOptions Options { get; }

    /// <summary>The length of one period: always <see cref="Period.Month"/>, as incomes and spending are monthly.</summary>
    public Period Period => Period.Month;

    /// <inheritdoc />
    public PlanPeriodResult CalculateFinal(decimal startingAmount, int periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    public PlanPeriodResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    public IReadOnlyList<PlanPeriodResult> CalculatePeriods(decimal startingAmount, int periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    public IReadOnlyList<PlanPeriodResult> CalculatePeriods(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    public IInterestSimulation<PlanPeriodResult> StartSimulation(decimal startingAmount) =>
        new Simulation(this, startingAmount);

    /// <summary>The value at a position in a rate's range: the rate itself when it is fixed.</summary>
    private static decimal Place(Rate rate, decimal position) =>
        rate.IsRange ? rate.Minimum + (rate.Maximum - rate.Minimum) * position : rate.Minimum;

    private static Amount Deflate(decimal nominal, decimal priceIndex) => new(nominal, nominal / priceIndex);

    private static Amount Add(Amount first, Amount second) =>
        new(first.Nominal + second.Nominal, first.Real + second.Real);

    /// <summary>The positive root of a positive value, by Newton's method in decimal.</summary>
    private static decimal Root(decimal value, int degree)
    {
        // Newton's method doubles the number of correct digits every step, so from a double's 15 digits it reaches
        // decimal's precision in two or three steps.
        var root = (decimal)Math.Pow((double)value, 1.0 / degree);
        for (var step = 0; step < 10; step++)
        {
            var next = ((degree - 1) * root + value / Power(root, degree - 1)) / degree;
            if (next == root)
            {
                break;
            }

            root = next;
        }

        return root;
    }

    /// <summary>Raises a value to a whole power of 0 or more by repeated squaring.</summary>
    private static decimal Power(decimal value, int exponent)
    {
        var result = 1m;
        for (var factor = value; exponent > 0; exponent >>= 1)
        {
            if ((exponent & 1) == 1)
            {
                result *= factor;
            }

            if (exponent > 1)
            {
                factor *= factor;
            }
        }

        return result;
    }

    /// <summary>The index of a pot among the plan's accounts; an equal copy of a pot finds it too.</summary>
    private int IndexOf(PotAccount pot) => Array.IndexOf(_pots, pot);

    /// <summary>An item of the cash flow as the calculator runs it.</summary>
    /// <param name="Source">The item.</param>
    /// <param name="IsIncome">Whether it comes in, rather than goes out.</param>
    /// <param name="StartYear">
    /// The year of the plan the item starts in, or <see langword="null"/> when it never starts.
    /// </param>
    /// <param name="Growth">The real rise at every raise towards a real target; 0 without one.</param>
    private sealed record Item(CashFlowItem Source, bool IsIncome, int? StartYear, decimal Growth)
    {
        public static Item Of(CashFlowItem source, bool isIncome) =>
            new(
                source,
                isIncome,
                source.From.MonthNumber is { } month ? Period.Month.YearOf(month) : null,
                source.RealTarget is { } target ? Root(target.MonthlyAmount / source.MonthlyAmount, target.Years) - 1m : 0m);
    }

    /// <summary>A <see cref="Repay"/> as the calculator runs it.</summary>
    /// <param name="Rule">The rule.</param>
    /// <param name="Pot">The index of the loan among the pots.</param>
    private sealed record Repayment(Repay Rule, int Pot);

    /// <summary>A <see cref="Save"/> as the calculator runs it.</summary>
    /// <param name="Rule">The rule.</param>
    /// <param name="Pot">The index of the pot it saves into.</param>
    /// <param name="PaidFrom">The indexes of the pots it pays from, in order.</param>
    private sealed record Saving(Save Rule, int Pot, int[] PaidFrom);

    /// <summary>The rate selector of the engines, and of a plan without one: it accepts fixed rates only.</summary>
    private sealed class FixedRates : IRateSelector, IRatePath
    {
        public static FixedRates Instance { get; } = new();

        // Fixed rates carry nothing over between periods, so every calculation can share this path.
        public IRatePath StartPath(Period period) => this;

        public PeriodRates Next(Rate interestRate, Rate inflationRate) =>
            new(Fixed(interestRate, nameof(interestRate)), Fixed(inflationRate, nameof(inflationRate)));

        private static decimal Fixed(Rate rate, string parameterName) =>
            rate.IsRange ? throw new ArgumentException(RangeMessage, parameterName) : rate.Minimum;
    }
}
