using InterestEngine.CompoundInterest;
using InterestEngine.Core;

namespace InterestEngine.Plan;

public sealed partial class PlanCalculator
{
    /// <summary>
    /// The amounts of one year of a calculation, in money of that year: every item of the cash flow, the repayments, the
    /// amounts and targets of the savings, and the reserve.
    /// </summary>
    private sealed class Amounts
    {
        private readonly PlanCalculator _calculator;
        private readonly decimal[] _realAmounts;
        private readonly int[] _raises;
        private decimal _inflationIndex = 1m;

        public Amounts(PlanCalculator calculator)
        {
            _calculator = calculator;
            Items = Array.ConvertAll(calculator._items, item => item.Source.MonthlyAmount);
            _realAmounts = (decimal[])Items.Clone();
            _raises = new int[Items.Length];
            Repayments = Array.ConvertAll(calculator._repayments, repayment => repayment.Rule.MonthlyAmount);
            SaveAmounts = Array.ConvertAll(calculator._savings, saving => saving.Rule.MonthlyAmount ?? 0m);
            SaveTargets = Array.ConvertAll(calculator._savings, saving => saving.Rule.Target ?? 0m);
            Reserve = calculator.Options.Cash.Reserve;
        }

        /// <summary>The amount every month of every item of the cash flow, in the order of the calculator's items.</summary>
        public decimal[] Items { get; }

        /// <summary>The repayment of every <see cref="Repay"/>.</summary>
        public decimal[] Repayments { get; }

        /// <summary>The monthly amount of every <see cref="Save"/> that has one.</summary>
        public decimal[] SaveAmounts { get; }

        /// <summary>The target of every <see cref="Save"/> that has one.</summary>
        public decimal[] SaveTargets { get; }

        /// <summary>The reserve of cash.</summary>
        public decimal Reserve { get; private set; }

        /// <summary>Raises every amount at the start of a year after the first, with the inflation of the year before.</summary>
        /// <param name="year">The year that starts, 2 or later.</param>
        /// <param name="inflationRate">The inflation of the year before.</param>
        public void StartYear(int year, decimal inflationRate)
        {
            _inflationIndex *= 1m + inflationRate;
            for (var index = 0; index < Items.Length; index++)
            {
                var item = _calculator._items[index];
                if (item.Source.RealTarget is not { } target)
                {
                    Items[index] *= item.Source.Indexation.Factor(inflationRate);
                    continue;
                }

                // Every year after the item starts, until the target is reached, the real amount rises; the last raise
                // lands on the target itself. The item follows inflation in full, from the first year on.
                if (item.StartYear < year && _raises[index] < target.Years)
                {
                    _raises[index]++;
                    _realAmounts[index] = _raises[index] == target.Years
                        ? target.MonthlyAmount
                        : _realAmounts[index] * (1m + item.Growth);
                }

                Items[index] = _realAmounts[index] * _inflationIndex;
            }

            for (var index = 0; index < Repayments.Length; index++)
            {
                Repayments[index] *= _calculator._repayments[index].Rule.Indexation.Factor(inflationRate);
            }

            for (var index = 0; index < SaveAmounts.Length; index++)
            {
                var factor = _calculator._savings[index].Rule.AmountsIndexation.Factor(inflationRate);
                SaveAmounts[index] *= factor;
                SaveTargets[index] *= factor;
            }

            Reserve *= _calculator.Options.Cash.ReserveIndexation.Factor(inflationRate);
        }
    }

    /// <summary>
    /// Holds the state of one step-by-step calculation: one rate path, a simulation of cash and of every pot, the amounts
    /// of the year, and the adjustments passed in. The calculator itself stays stateless.
    /// </summary>
    private sealed class Simulation : IInterestSimulation<PlanPeriodResult>
    {
        private readonly PlanCalculator _calculator;
        private readonly decimal _startingAmount;
        private readonly decimal _startingNetWorth;
        private readonly IRatePath _ratePath;
        private readonly IInterestSimulation<CompoundInterestPeriodResult> _cash;
        private readonly IInterestSimulation<CompoundInterestPeriodResult>[] _pots;
        private readonly Amounts _amounts;
        private readonly List<PlanPeriodResult> _results = [];
        private decimal _pendingAdjustment;

        public Simulation(PlanCalculator calculator, decimal startingAmount)
        {
            _calculator = calculator;
            _startingAmount = startingAmount;
            _ratePath = calculator._rateSelector.StartPath(Period.Month);
            _cash = calculator._cash.StartSimulation(startingAmount);
            _pots = new IInterestSimulation<CompoundInterestPeriodResult>[calculator._pots.Length];

            var netWorth = startingAmount;
            for (var index = 0; index < _pots.Length; index++)
            {
                var startingBalance = calculator._pots[index].StartingBalance;
                _pots[index] = calculator._potEngines[index].StartSimulation(startingBalance);
                netWorth += startingBalance;
            }

            _startingNetWorth = netWorth;
            _amounts = new Amounts(calculator);
        }

        public int PeriodsCompleted => _results.Count;

        public IReadOnlyList<PlanPeriodResult> Results => _results;

        public void Adjust(decimal amount) => _pendingAdjustment += amount;

        public PlanPeriodResult Next(PeriodInput? input = null)
        {
            // The path picks first, so a rate it rejects leaves the simulation as it was. It is asked for a position
            // only when an account's rate is a range, so fixed rates draw no random numbers.
            var calculator = _calculator;
            var cashRate = input?.InterestRate ?? calculator.Options.Cash.AnnualInterestRate;
            var (position, inflation) = _ratePath.Next(
                cashRate.IsRange || calculator._potRateIsRange ? Positions : default,
                input?.InflationRate ?? calculator.Options.AnnualInflationRate ?? default);

            var month = _results.Count + 1;
            if (month > 1 && Period.Month.IsFirstPeriodOfYear(month))
            {
                _amounts.StartYear(Period.Month.YearOf(month), _results.PreviousYearInflationRate(Period.Month));
            }

            var moves = Move(month, input?.AdjustmentAtStart ?? 0m);

            // Cash and every pot calculate the month, each at its own rate placed at the position, all at the inflation.
            var previous = _results.Count > 0 ? _results[^1] : null;
            var openingIndex = previous?.PriceIndex ?? 1m;
            var annualInflation = Rate.Fixed(inflation);
            var cash = _cash.Next(new PeriodInput
            {
                InterestRate = Rate.Fixed(Place(cashRate, position)),
                InflationRate = annualInflation,
                AdjustmentAtStart = moves.Cash,
                AdjustmentAtEnd = input?.AdjustmentAtEnd ?? 0m,
            });

            var accounts = new PlanAccountResult[_pots.Length];
            var adjustment = cash.Adjustment;
            var interest = cash.Interest;
            var closing = cash.ClosingBalance;
            var atStart = moves.Cash;
            for (var index = 0; index < _pots.Length; index++)
            {
                var deposits = moves.Deposits[index];
                var withdrawals = moves.Withdrawals[index];
                var pot = _pots[index].Next(new PeriodInput
                {
                    InterestRate = Rate.Fixed(Place(calculator._pots[index].Options.AnnualInterestRate, position)),
                    InflationRate = annualInflation,
                    AdjustmentAtStart = deposits - withdrawals,
                });

                accounts[index] = new PlanAccountResult
                {
                    Account = calculator._pots[index],
                    OpeningBalance = pot.OpeningBalance,
                    Deposits = Deflate(deposits, openingIndex),
                    Withdrawals = Deflate(withdrawals, openingIndex),
                    Interest = pot.Interest,
                    ClosingBalance = pot.ClosingBalance,
                    EngineResult = pot,
                };
                adjustment = Add(adjustment, pot.Adjustment);
                interest = Add(interest, pot.Interest);
                closing = Add(closing, pot.ClosingBalance);
                atStart += deposits - withdrawals;
            }

            // The return is earned on the opening net worth and what came in at the start of the month; the money moved
            // between cash and the pots adds up to nothing.
            var opening = previous?.ClosingBalance ?? new Amount(_startingNetWorth, _startingNetWorth);
            var earnedOn = opening.Nominal + atStart;
            var interestRate = earnedOn > 0m ? interest.Nominal / earnedOn : 0m;
            var result = new PlanPeriodResult(
                new PeriodResult
                {
                    PeriodNumber = month,
                    InterestRate = interestRate,
                    InflationRate = cash.InflationRate,
                    RealInterestRate = (1m + interestRate) / (1m + cash.InflationRate) - 1m,
                    PriceIndex = cash.PriceIndex,
                    OpeningBalance = opening,
                    Adjustment = adjustment,
                    Interest = interest,
                    ClosingBalance = closing,
                    TotalAdjustments = previous is null ? adjustment : Add(previous.TotalAdjustments, adjustment),
                    TotalInterest = previous is null ? interest : Add(previous.TotalInterest, interest),
                },
                cash,
                new PlanAccountResults(accounts))
            {
                Income = Deflate(moves.Income, openingIndex),
                Expenses = Deflate(moves.Expenses, openingIndex),
            };

            _results.Add(result);
            _pendingAdjustment = 0m;
            return result;
        }

        /// <summary>
        /// Moves the money of the start of a month: income and spending, the adjustments passed in for the start and the
        /// repayments go through cash; the withdrawals refill what it can't pay; then the savings take their turns.
        /// </summary>
        /// <param name="month">The month, starting at 1.</param>
        /// <param name="adjustmentAtStart">The adjustment passed in for the start of the month.</param>
        private Moves Move(int month, decimal adjustmentAtStart)
        {
            var calculator = _calculator;

            // What every pot holds at each step of the start of the month, and what moved in and out of it.
            var balances = new decimal[_pots.Length];
            for (var index = 0; index < balances.Length; index++)
            {
                balances[index] = _pots[index].Results.Count > 0
                    ? _pots[index].Results[^1].ClosingBalance.Nominal
                    : calculator._pots[index].StartingBalance;
            }

            var deposits = new decimal[_pots.Length];
            var withdrawals = new decimal[_pots.Length];

            var income = 0m;
            var expenses = 0m;
            for (var index = 0; index < calculator._items.Length; index++)
            {
                var item = calculator._items[index];
                if (!Moment.Contains(item.Source.From, item.Source.Until, month))
                {
                    continue;
                }

                if (item.IsIncome)
                {
                    income += _amounts.Items[index];
                }
                else
                {
                    expenses += _amounts.Items[index];
                }
            }

            // The move of cash is what goes to its engine; its balance is what the rules look at. Both change alike.
            var cashMove = _pendingAdjustment + adjustmentAtStart + income - expenses;
            var cash = (_cash.Results.Count > 0 ? _cash.Results[^1].ClosingBalance.Nominal : _startingAmount) + cashMove;

            // Repayments are paid like the spending, but never more than a loan owes.
            for (var index = 0; index < calculator._repayments.Length; index++)
            {
                var (rule, pot) = calculator._repayments[index];
                if (!Moment.Contains(rule.From, rule.Until, month) || balances[pot] >= 0m)
                {
                    continue;
                }

                var paid = Math.Min(_amounts.Repayments[index], -balances[pot]);
                balances[pot] += paid;
                deposits[pot] += paid;
                cash -= paid;
                cashMove -= paid;
            }

            // What cash can't pay, the withdrawals refill to zero, in order, each as far as it holds anything.
            foreach (var pot in calculator._withdrawals)
            {
                if (cash >= 0m)
                {
                    break;
                }

                if (balances[pot] <= 0m)
                {
                    continue;
                }

                var taken = Math.Min(balances[pot], -cash);
                balances[pot] -= taken;
                withdrawals[pot] += taken;
                cash += taken;
                cashMove += taken;
            }

            // The savings take their turns: cash gives its share of what it holds above the reserve, up to what the rule
            // wants, and the pots the rule pays from give the rest, as far as they hold it.
            for (var index = 0; index < calculator._savings.Length; index++)
            {
                var (rule, pot, paidFrom) = calculator._savings[index];
                if (!Moment.Contains(rule.From, rule.Until, month))
                {
                    continue;
                }

                decimal? wish = rule.MonthlyAmount is null ? null : _amounts.SaveAmounts[index];
                if (rule.Target is not null)
                {
                    var room = Math.Max(0m, _amounts.SaveTargets[index] - balances[pot]);
                    wish = wish is { } most ? Math.Min(most, room) : room;
                }

                var fromCash = rule.Share * Math.Max(0m, cash - _amounts.Reserve);
                if (wish is { } limit)
                {
                    fromCash = Math.Min(fromCash, limit);
                }

                balances[pot] += fromCash;
                deposits[pot] += fromCash;
                cash -= fromCash;
                cashMove -= fromCash;

                if (wish is not { } wanted)
                {
                    continue;
                }

                var missing = wanted - fromCash;
                foreach (var source in paidFrom)
                {
                    if (missing <= 0m)
                    {
                        break;
                    }

                    if (balances[source] <= 0m)
                    {
                        continue;
                    }

                    var taken = Math.Min(missing, balances[source]);
                    balances[source] -= taken;
                    withdrawals[source] += taken;
                    balances[pot] += taken;
                    deposits[pot] += taken;
                    missing -= taken;
                }
            }

            return new Moves(income, expenses, cashMove, deposits, withdrawals);
        }
    }

    /// <summary>The money of the start of a month.</summary>
    /// <param name="Income">The income that came in.</param>
    /// <param name="Expenses">The spending that went out.</param>
    /// <param name="Cash">What came into cash, net: the adjustment its engine gets at the start of the month.</param>
    /// <param name="Deposits">What went into every pot, by its index.</param>
    /// <param name="Withdrawals">What came out of every pot, by its index.</param>
    private readonly record struct Moves(
        decimal Income,
        decimal Expenses,
        decimal Cash,
        decimal[] Deposits,
        decimal[] Withdrawals);
}
