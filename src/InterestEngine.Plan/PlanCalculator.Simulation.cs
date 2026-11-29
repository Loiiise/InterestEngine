using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Pension;
using InterestEngine.Tax;

namespace InterestEngine.Plan;

public sealed partial class PlanCalculator
{
    private static Amount Start(decimal amount) => new(amount, amount);

    /// <summary>
    /// The amounts of one year of a calculation, in money of that year: every item of the cash flow, the repayments, the
    /// amounts and targets of the savings, the contributions, the amounts of the goals, how far the homes have grown in
    /// value, and the reserve.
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
            Contributions = Array.ConvertAll(
                calculator._contributions,
                contributing => contributing.Rule.YearlyAmount ?? 0m);
            GoalAmounts = Array.ConvertAll(calculator._milestones, milestone => milestone is Goal goal ? goal.Amount : 0m);
            HomeIndexes = Array.ConvertAll(calculator._homes, _ => 1m);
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

        /// <summary>The yearly amount of every <see cref="ContributeToPension"/>.</summary>
        public decimal[] Contributions { get; }

        /// <summary>The amount of every <see cref="Goal"/>, by the index of its milestone.</summary>
        public decimal[] GoalAmounts { get; }

        /// <summary>How far the value of every home has grown since the first year.</summary>
        public decimal[] HomeIndexes { get; }

        /// <summary>The reserve of cash.</summary>
        public decimal Reserve { get; private set; }

        /// <summary>The value of a home this year: its value in money of the first year, grown by its indexation.</summary>
        public decimal HomeValue(int home) => _calculator._homes[home].Home.Value * HomeIndexes[home];

        /// <summary>Raises every amount at the start of a year after the first, with the inflation of the year before.</summary>
        /// <param name="year">The year that starts, 2 or later.</param>
        /// <param name="inflationRate">The inflation of the year before.</param>
        /// <param name="reachedIn">The month a milestone was reached in so far, which an item may start at.</param>
        public void StartYear(int year, decimal inflationRate, Func<Milestone, int?> reachedIn)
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
                if (item.Source.From.MonthIn(reachedIn) is { } first
                    && Period.Month.YearOf(first) < year
                    && _raises[index] < target.Years)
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

            for (var index = 0; index < Contributions.Length; index++)
            {
                Contributions[index] *= _calculator._contributions[index].Rule.AmountIndexation.Factor(inflationRate);
            }

            for (var index = 0; index < GoalAmounts.Length; index++)
            {
                if (_calculator._milestones[index] is Goal goal)
                {
                    GoalAmounts[index] *= goal.AmountIndexation.Factor(inflationRate);
                }
            }

            for (var index = 0; index < HomeIndexes.Length; index++)
            {
                HomeIndexes[index] *= _calculator._homes[index].Home.ValueIndexation.Factor(inflationRate);
            }

            Reserve *= _calculator.Options.Cash.ReserveIndexation.Factor(inflationRate);
        }
    }

    /// <summary>A pension in the year it is in: what it holds now, and the return of the year's months so far.</summary>
    private sealed class PensionYear
    {
        /// <summary>What the pension holds now: between year ends, what it held plus the return of the months so far.</summary>
        public decimal Value { get; set; }

        /// <summary>The return of the year's months so far, compounded: 1 plus the return.</summary>
        public decimal Growth { get; set; } = 1m;

        /// <summary>The annual return of the first month of the year.</summary>
        public decimal FirstRate { get; set; }

        /// <summary>Whether every month of the year so far had the return of its first month.</summary>
        public bool RateStayed { get; set; } = true;
    }

    /// <summary>The money of one month of a calculation, as it moves.</summary>
    private sealed class Month
    {
        public Month(int number, decimal openingIndex, decimal[] balances, int pensions, int loans, int mortgages)
        {
            Number = number;
            OpeningIndex = openingIndex;
            Balances = balances;
            Deposits = new decimal[balances.Length];
            Withdrawals = new decimal[balances.Length];
            PensionDeposits = new decimal[pensions];
            LoanResults = new LoanPeriodResult[loans];
            MortgageResults = new MortgagePeriodResult?[mortgages];
            Borrowed = new decimal[mortgages];
            TakenOut = new bool[mortgages];
        }

        /// <summary>The number of the month, starting at 1.</summary>
        public int Number { get; }

        /// <summary>The price index at the start of the month.</summary>
        public decimal OpeningIndex { get; }

        /// <summary>What every pot holds at this moment of the start of the month.</summary>
        public decimal[] Balances { get; }

        /// <summary>What went into every pot.</summary>
        public decimal[] Deposits { get; }

        /// <summary>What came out of every pot.</summary>
        public decimal[] Withdrawals { get; }

        /// <summary>What went into every pension.</summary>
        public decimal[] PensionDeposits { get; }

        /// <summary>The month of every loan, set when the loans work out their payments.</summary>
        public LoanPeriodResult[] LoanResults { get; }

        /// <summary>The month of every mortgage that runs.</summary>
        public MortgagePeriodResult?[] MortgageResults { get; }

        /// <summary>What every mortgage taken out this month borrowed.</summary>
        public decimal[] Borrowed { get; }

        /// <summary>Whether a purchase took a mortgage out this month.</summary>
        public bool[] TakenOut { get; }

        /// <summary>The payments of the mortgages and the loans, due at the end of the month.</summary>
        public decimal Payments { get; set; }

        /// <summary>The income of the month.</summary>
        public decimal Income { get; set; }

        /// <summary>The spending of the month, the costs of buying a home included.</summary>
        public decimal Expenses { get; set; }

        /// <summary>What cash holds at this moment of the start of the month.</summary>
        public decimal Cash { get; set; }

        /// <summary>What came into cash at the start of the month, net: the adjustment its engine gets then.</summary>
        public decimal CashMove { get; set; }

        /// <summary>The price of the homes bought this month.</summary>
        public decimal HomesBought { get; set; }

        /// <summary>The change in value of the homes owned since before this month.</summary>
        public decimal HomeGrowth { get; set; }

        /// <summary>The milestones reached this month.</summary>
        public List<Milestone> Reached { get; } = [];

        /// <summary>
        /// The taxes cash pays at the end of a year: what the plan's items change in the income tax, the household's taxes
        /// on capital, and those on the gains the pots' withdrawals realized.
        /// </summary>
        public decimal CashTaxes { get; set; }

        /// <summary>The income tax of the year, in its last month.</summary>
        public YearIncomeTax? IncomeTax { get; set; }

        /// <summary>The fiscal partner's income tax of the year, in its last month.</summary>
        public YearIncomeTax? PartnerIncomeTax { get; set; }

        /// <summary>The household's taxes on capital of the year, in its last month.</summary>
        public YearCapitalTax? CapitalTax { get; set; }
    }

    /// <summary>The household's taxes on capital for a year of the plan, in money of that year.</summary>
    /// <param name="Capital">What the holdings held on 1 January.</param>
    /// <param name="Debts">What the debts owed on 1 January.</param>
    /// <param name="DebtInterest">The interest charged on the debts during the year.</param>
    /// <param name="Return">The return of the holdings during the year.</param>
    /// <param name="Result">The tax on all of it together.</param>
    private readonly record struct YearCapitalTax(
        decimal Capital,
        decimal Debts,
        decimal DebtInterest,
        decimal Return,
        CapitalTaxResult Result)
    {
        /// <summary>The taxes on capital as a result reports them: deflated at the end of the year.</summary>
        /// <param name="priceIndex">The price index at the end of the year.</param>
        public PlanCapitalTax Deflated(decimal priceIndex) => new()
        {
            Capital = Amount.Deflate(Capital, priceIndex),
            Debts = Amount.Deflate(Debts, priceIndex),
            DebtInterest = Amount.Deflate(DebtInterest, priceIndex),
            Return = Amount.Deflate(Return, priceIndex),
            TaxableAmount = Amount.Deflate(Result.TaxableAmount, priceIndex),
            Tax = Amount.Deflate(Result.Tax, priceIndex),
            LossesCarriedForward = Amount.Deflate(Result.LossesCarriedForward, priceIndex),
        };
    }

    /// <summary>The income tax of one taxpayer for a year of the plan, in money of that year.</summary>
    /// <param name="OwnIncome">The own income of the year.</param>
    /// <param name="DeductedContributions">The part of the year's contributions that is deducted.</param>
    /// <param name="TaxablePayouts">The part of the year's payouts that is taxed as income.</param>
    /// <param name="DeductibleInterest">The deductible interest of the year on the own home's mortgages.</param>
    /// <param name="WithItems">The income tax with every item of the plan.</param>
    /// <param name="TaxOnOwnIncome">The income tax on the own income alone.</param>
    private readonly record struct YearIncomeTax(
        decimal OwnIncome,
        decimal DeductedContributions,
        decimal TaxablePayouts,
        decimal DeductibleInterest,
        IncomeTaxResult WithItems,
        decimal TaxOnOwnIncome)
    {
        /// <summary>What the plan pays at the end of the year, below zero for a refund.</summary>
        public decimal Settlement => WithItems.Tax - TaxOnOwnIncome;

        /// <summary>The income tax as a result reports it: deflated at the end of the year.</summary>
        /// <param name="priceIndex">The price index at the end of the year.</param>
        public PlanIncomeTax Deflated(decimal priceIndex) => new()
        {
            OwnIncome = Amount.Deflate(OwnIncome, priceIndex),
            DeductedContributions = Amount.Deflate(DeductedContributions, priceIndex),
            TaxablePayouts = Amount.Deflate(TaxablePayouts, priceIndex),
            ImputedRent = Amount.Deflate(WithItems.ImputedRent, priceIndex),
            DeductibleInterest = Amount.Deflate(DeductibleInterest, priceIndex),
            ExcessImputedRentDeduction = Amount.Deflate(WithItems.ExcessImputedRentDeduction, priceIndex),
            TaxableIncome = Amount.Deflate(WithItems.TaxableIncome, priceIndex),
            Tax = Amount.Deflate(WithItems.Tax, priceIndex),
            TaxOnOwnIncome = Amount.Deflate(TaxOnOwnIncome, priceIndex),
            Settlement = Amount.Deflate(Settlement, priceIndex),
        };
    }

    /// <summary>The month of a pension.</summary>
    /// <param name="Deposits">The contribution, at the start of the month.</param>
    /// <param name="Payout">The payout, at its end.</param>
    /// <param name="Interest">The return of the month.</param>
    /// <param name="Closing">What the pension holds at the end of the month.</param>
    /// <param name="Engine">The year the pension calculated, in the last month of a year.</param>
    private readonly record struct PensionMonth(
        decimal Deposits,
        decimal Payout,
        decimal Interest,
        decimal Closing,
        PensionPeriodResult? Engine);

    /// <summary>
    /// Holds the state of one step-by-step calculation: one rate path, a simulation of cash and of every account, the
    /// milestones reached, the homes owned, the amounts of the year, the adjustments passed in, and in a taxed plan the tax
    /// year with its figures so far. The calculator itself stays stateless.
    /// </summary>
    private sealed class Simulation : IInterestSimulation<PlanPeriodResult>
    {
        private readonly PlanCalculator _calculator;
        private readonly decimal _startingAmount;
        private readonly decimal _startingNetWorth;
        private readonly IRatePath _ratePath;
        private readonly IInterestSimulation<CompoundInterestPeriodResult> _cash;
        private readonly IInterestSimulation<CompoundInterestPeriodResult>[] _pots;
        private readonly IInterestSimulation<PensionPeriodResult>[] _pensions;
        private readonly List<decimal>[] _pensionContributions;
        private readonly PensionYear[] _pensionYears;
        private readonly IInterestSimulation<LoanPeriodResult>[] _loans;
        private readonly IInterestSimulation<MortgagePeriodResult>?[] _mortgages;
        private readonly bool[] _homesOwned;
        private readonly int?[] _reachedIn;
        private readonly Func<Milestone, int?> _reached;
        private readonly Amounts _amounts;
        private readonly List<PlanPeriodResult> _results = [];
        private readonly decimal[] _notDeducted;
        private readonly CapitalTaxPosition?[] _homePositions;
        private decimal _pendingAdjustment;
        private decimal _yearOpeningIndex = 1m;
        private decimal _yearInflation;
        private bool _inflationStayed = true;
        private TaxYear? _taxYear;
        private TaxYear? _partnerTaxYear;
        private decimal _netIncome;

        // The figures of the year so far for each taxpayer: the first, and the fiscal partner.
        private readonly decimal[] _yearContributions = new decimal[2];
        private readonly decimal[] _yearDeducted = new decimal[2];
        private readonly decimal[] _yearTaxablePayouts = new decimal[2];
        private decimal _yearDeductibleInterest;
        private int _ownHomeMonths;

        // The household's figures of the year so far for its taxes on capital: what every pot, cash, loan and mortgage held
        // or owed on 1 January and its interest since, and the losses carried forward from earlier years.
        private readonly decimal[] _potYearOpening;
        private readonly decimal[] _potYearInterest;
        private readonly decimal[] _loanYearOpening;
        private readonly decimal[] _loanYearInterest;
        private readonly decimal[] _mortgageYearOpening;
        private readonly decimal[] _mortgageYearInterest;
        private decimal _cashYearOpening;
        private decimal _cashYearInterest;
        private decimal _capitalLosses;

        public Simulation(PlanCalculator calculator, decimal startingAmount)
        {
            _calculator = calculator;
            _startingAmount = startingAmount;
            _potYearOpening = new decimal[calculator._pots.Length];
            _potYearInterest = new decimal[calculator._pots.Length];
            _loanYearOpening = new decimal[calculator._loans.Length];
            _loanYearInterest = new decimal[calculator._loans.Length];
            _mortgageYearOpening = new decimal[calculator._mortgages.Length];
            _mortgageYearInterest = new decimal[calculator._mortgages.Length];
            _ratePath = calculator._rateSelector.StartPath(Period.Month);
            _cash = calculator._cash.StartSimulation(startingAmount);
            _amounts = new Amounts(calculator);
            _reachedIn = new int?[calculator._milestones.Length];
            _reached = milestone => _reachedIn[_calculator._milestoneIndexes[milestone]];

            var netWorth = startingAmount;
            _pots = new IInterestSimulation<CompoundInterestPeriodResult>[calculator._pots.Length];
            for (var index = 0; index < _pots.Length; index++)
            {
                var startingBalance = calculator._pots[index].StartingBalance;
                _pots[index] = calculator._potEngines[index].StartSimulation(startingBalance);
                netWorth += startingBalance;
            }

            // A pension asks for the contribution of a year when it calculates the year, at its end. Its starting balance
            // counts as deducted, so nothing of it comes back tax-free.
            _notDeducted = new decimal[calculator._pensions.Length];
            _pensions = new IInterestSimulation<PensionPeriodResult>[calculator._pensions.Length];
            _pensionContributions = new List<decimal>[_pensions.Length];
            _pensionYears = new PensionYear[_pensions.Length];
            for (var index = 0; index < _pensions.Length; index++)
            {
                var startingBalance = calculator._pensions[index].StartingBalance;
                var contributions = new List<decimal>();
                _pensionContributions[index] = contributions;
                _pensions[index] = calculator._pensionEngines[index]
                    .StartSimulation(startingBalance, year => contributions[year - 1]);
                _pensionYears[index] = new PensionYear { Value = startingBalance };
                netWorth += startingBalance;
            }

            // The loans are owed from the first month.
            _loans = new IInterestSimulation<LoanPeriodResult>[calculator._loans.Length];
            for (var index = 0; index < _loans.Length; index++)
            {
                var principal = calculator._loans[index].Principal;
                _loans[index] = calculator._loanEngines[index].StartSimulation(principal);
                netWorth -= principal;
            }

            // The homes owned from the start, and their mortgages, are there from the first month.
            _mortgages = new IInterestSimulation<MortgagePeriodResult>?[calculator._mortgages.Length];
            _homesOwned = new bool[calculator._homes.Length];
            _homePositions = new CapitalTaxPosition?[calculator._homes.Length];
            for (var home = 0; home < _homesOwned.Length; home++)
            {
                var slot = calculator._homes[home];
                if (slot.IsBought)
                {
                    continue;
                }

                // In a taxed plan a home that isn't the own home pays the taxes on real estate.
                _homesOwned[home] = true;
                if (calculator.Options.Taxation is not null && !slot.Home.IsOwnHome)
                {
                    _homePositions[home] = CapitalTaxPosition.Open(slot.Home.Value);
                }

                netWorth += slot.Home.Value;
                foreach (var mortgage in slot.Mortgages)
                {
                    var principal = calculator._mortgages[mortgage].Principal ?? 0m;
                    _mortgages[mortgage] = calculator._mortgageEngines[mortgage].StartSimulation(principal);
                    netWorth -= principal;
                }
            }

            _startingNetWorth = netWorth;
        }

        public int PeriodsCompleted => _results.Count;

        public IReadOnlyList<PlanPeriodResult> Results => _results;

        public void Adjust(decimal amount) => _pendingAdjustment += amount;

        public PlanPeriodResult Next(PeriodInput? input = null)
        {
            // The path picks first, so a rate it rejects leaves the simulation as it was. It is asked for a position
            // only when an account's rate is a range, so fixed rates draw no random numbers.
            var calculator = _calculator;
            var options = calculator.Options;
            var cashRate = input?.InterestRate ?? options.Cash.AnnualInterestRate;
            var (position, inflation) = _ratePath.Next(
                cashRate.IsRange || calculator._rateIsRange ? Positions : default,
                input?.InflationRate ?? options.AnnualInflationRate ?? default);

            var previous = _results.Count > 0 ? _results[^1] : null;
            var month = new Month(
                _results.Count + 1,
                previous?.PriceIndex ?? 1m,
                Array.ConvertAll(
                    _pots,
                    pot => pot.Results.Count > 0 ? pot.Results[^1].ClosingBalance.Nominal : 0m),
                _pensions.Length,
                _loans.Length,
                _mortgages.Length);
            if (previous is null)
            {
                for (var index = 0; index < _pots.Length; index++)
                {
                    month.Balances[index] = calculator._pots[index].StartingBalance;
                }
            }

            var firstOfYear = Period.Month.IsFirstPeriodOfYear(month.Number);
            StartMonth(month, firstOfYear, inflation);

            var passedInAtStart = _pendingAdjustment + (input?.AdjustmentAtStart ?? 0m);
            ReachMilestones(month);
            if (calculator._ownHome >= 0 && _homesOwned[calculator._ownHome])
            {
                _ownHomeMonths++;
            }

            PayMortgages(month, position, inflation);
            PayLoans(month, position, inflation);
            Move(month, passedInAtStart, firstOfYear);
            if (firstOfYear)
            {
                // A pension keeps the contribution of its year until it calculates the year, at the year's end.
                for (var index = 0; index < _pensions.Length; index++)
                {
                    _pensionContributions[index].Add(month.PensionDeposits[index]);
                }
            }

            // Every pot, every pension and cash calculate the month, each at its own rate placed at the position.
            var annualInflation = Rate.Fixed(inflation);
            var pots = new CompoundInterestPeriodResult[_pots.Length];
            for (var index = 0; index < _pots.Length; index++)
            {
                pots[index] = _pots[index].Next(new PeriodInput
                {
                    InterestRate = Rate.Fixed(Place(calculator._pots[index].Options.AnnualInterestRate, position)),
                    InflationRate = annualInflation,
                    AdjustmentAtStart = month.Deposits[index] - month.Withdrawals[index],
                });
                _potYearInterest[index] += pots[index].Interest.Nominal;
            }

            var closingIndex = month.OpeningIndex
                * (1m + AnnualRates.ToPeriodRate(inflation, Period.Month, AnnualRateConvention.Effective));
            var pensions = new PensionMonth[_pensions.Length];
            var payouts = 0m;
            for (var index = 0; index < _pensions.Length; index++)
            {
                pensions[index] = GrowPension(index, month, position, closingIndex);
                payouts += pensions[index].Payout;
            }

            var cashRateOfTheMonth = Place(cashRate, position);
            if (_taxYear is { } taxYear && Period.Month.IsLastPeriodOfYear(month.Number))
            {
                // Cash calculates the month after the taxes, as it pays them at its end, so its interest of the month is
                // worked out here the way its engine does: on what it holds after the money of the start of the month.
                var cashOpening = _cash.Results.Count > 0 ? _cash.Results[^1].ClosingBalance.Nominal : _startingAmount;
                var cashInterest = (cashOpening + month.CashMove)
                    * AnnualRates.ToPeriodRate(cashRateOfTheMonth, Period.Month, AnnualRateConvention.Effective);
                SettleYear(month, taxYear, pots, cashInterest);
            }

            var cash = _cash.Next(new PeriodInput
            {
                InterestRate = Rate.Fixed(cashRateOfTheMonth),
                InflationRate = annualInflation,
                AdjustmentAtStart = month.CashMove,
                AdjustmentAtEnd = (input?.AdjustmentAtEnd ?? 0m) - month.Payments + payouts - month.CashTaxes,
            });
            _cashYearInterest += cash.Interest.Nominal;

            var result = Report(month, previous, cash, pots, pensions, passedInAtStart);
            _results.Add(result);
            _pendingAdjustment = 0m;
            return result;
        }

        /// <summary>
        /// At the start of a year every amount follows its indexation, and the homes owned change in value; in a taxed plan
        /// the tax year moves on with them; and the year's inflation starts to be watched, for the pensions.
        /// </summary>
        private void StartMonth(Month month, bool firstOfYear, decimal inflation)
        {
            if (!firstOfYear)
            {
                _inflationStayed &= inflation == _yearInflation;
                return;
            }

            var valuesBefore = Array.ConvertAll(_homesOwned, _ => 0m);
            for (var home = 0; home < valuesBefore.Length; home++)
            {
                valuesBefore[home] = _amounts.HomeValue(home);
            }

            var previousYearInflation = 0m;
            if (month.Number > 1)
            {
                previousYearInflation = _results.PreviousYearInflationRate(Period.Month);
                _amounts.StartYear(Period.Month.YearOf(month.Number), previousYearInflation, _reached);
                for (var home = 0; home < valuesBefore.Length; home++)
                {
                    if (_homesOwned[home])
                    {
                        month.HomeGrowth += _amounts.HomeValue(home) - valuesBefore[home];
                    }
                }
            }

            if (_calculator.Options.Taxation is { } taxation)
            {
                StartTaxYear(taxation, previousYearInflation, valuesBefore);
                StartCapitalYear(month);
            }

            _yearOpeningIndex = month.OpeningIndex;
            _yearInflation = inflation;
            _inflationStayed = true;
        }

        /// <summary>
        /// Starts a tax year, the fiscal partner's too: it moves on with the inflation of the year before and its
        /// figures start again; a month's net own income is a twelfth of the year's own incomes after the income tax on
        /// each alone; and every home that pays the taxes on real estate starts its year at what it was worth before
        /// the year's change in value, which is its return.
        /// </summary>
        private void StartTaxYear(Taxation taxation, decimal previousYearInflation, decimal[] valuesBefore)
        {
            var first = _taxYear is null;
            var taxYear = NextTaxYear(taxation, _taxYear, previousYearInflation);
            _taxYear = taxYear;
            if (_calculator.Options.FiscalPartner is { } partner)
            {
                _partnerTaxYear = NextTaxYear(partner, _partnerTaxYear, previousYearInflation);
            }

            Array.Clear(_yearContributions);
            Array.Clear(_yearDeducted);
            Array.Clear(_yearTaxablePayouts);
            _yearDeductibleInterest = 0m;
            _ownHomeMonths = 0;

            if (_calculator.Options.CashFlow.NetIncomeFromTaxation)
            {
                var partnerNetIncome = _partnerTaxYear is { } partnerYear ? NetOwnIncome(partnerYear) : 0m;
                _netIncome = (NetOwnIncome(taxYear) + partnerNetIncome) / 12m;
            }

            var indexFactor = first ? 1m : taxation.System.AmountsIndexation.Factor(previousYearInflation);
            for (var home = 0; home < _homePositions.Length; home++)
            {
                if (_homePositions[home] is { } position)
                {
                    _homePositions[home] = position.StartYear(valuesBefore[home], indexFactor);
                }
            }
        }

        /// <summary>
        /// Starts the year of the household's taxes on capital: what every pot, cash, loan and mortgage holds or owes on
        /// 1 January, before any money of the month moves, and no interest yet. A mortgage taken out later counts from the
        /// next 1 January.
        /// </summary>
        private void StartCapitalYear(Month month)
        {
            Array.Copy(month.Balances, _potYearOpening, _potYearOpening.Length);
            Array.Clear(_potYearInterest);
            _cashYearOpening = _cash.Results.Count > 0 ? _cash.Results[^1].ClosingBalance.Nominal : _startingAmount;
            _cashYearInterest = 0m;
            for (var index = 0; index < _loans.Length; index++)
            {
                _loanYearOpening[index] = _loans[index].Results.Count > 0
                    ? _loans[index].Results[^1].ClosingBalance.Nominal
                    : _calculator._loans[index].Principal;
            }

            Array.Clear(_loanYearInterest);
            for (var index = 0; index < _mortgages.Length; index++)
            {
                _mortgageYearOpening[index] = _mortgages[index] switch
                {
                    null => 0m,
                    { Results.Count: > 0 } mortgage => mortgage.Results[^1].ClosingBalance.Nominal,
                    _ => _calculator._mortgages[index].Principal ?? 0m,
                };
            }

            Array.Clear(_mortgageYearInterest);
        }

        /// <summary>The tax year of a taxation after another, or its first.</summary>
        private static TaxYear NextTaxYear(Taxation taxation, TaxYear? year, decimal previousYearInflation) =>
            year is null ? taxation.FirstTaxYear() : taxation.NextTaxYear(year, previousYearInflation);

        /// <summary>The own income of a tax year after the income tax on it alone.</summary>
        private static decimal NetOwnIncome(TaxYear year) =>
            year.OwnIncome - year.IncomeTaxOn(new IncomeTaxItems { OwnIncome = year.OwnIncome }).Tax;

        /// <summary>The tax year of a taxpayer: the first's, or the fiscal partner's.</summary>
        private TaxYear TaxYearOf(int taxpayer) => taxpayer == Partner ? _partnerTaxYear! : _taxYear!;

        /// <summary>
        /// Checks the milestones, in order, on what the pots hold at this moment. A purchase that is reached buys its home.
        /// </summary>
        private void ReachMilestones(Month month)
        {
            var calculator = _calculator;
            for (var index = 0; index < calculator._milestones.Length; index++)
            {
                var milestone = calculator._milestones[index];
                if (_reachedIn[index] is not null
                    || milestone.NotBefore.MonthIn(_reached) is not { } first
                    || month.Number < first)
                {
                    continue;
                }

                var pots = calculator._milestonePots[index];
                if (milestone is HomePurchase purchase)
                {
                    // Only what the pots hold can pay the own funds.
                    var home = calculator._milestoneHomes[index];
                    var price = _amounts.HomeValue(home);
                    var ownFunds = price * (purchase.DownPaymentShare + purchase.CostsShare);
                    if (pots.Sum(pot => Math.Max(0m, month.Balances[pot])) < ownFunds)
                    {
                        continue;
                    }

                    Buy(month, purchase, home, price, ownFunds, pots);
                }
                else if (pots.Sum(pot => month.Balances[pot]) < _amounts.GoalAmounts[index])
                {
                    continue;
                }

                _reachedIn[index] = month.Number;
                month.Reached.Add(milestone);
            }
        }

        /// <summary>
        /// Buys a home: its pots pay the own funds, in order; the down payment goes into the home, the costs are spent; and
        /// its mortgages borrow the rest of the price.
        /// </summary>
        private void Buy(Month month, HomePurchase purchase, int home, decimal price, decimal ownFunds, int[] paidFrom)
        {
            var calculator = _calculator;
            var missing = ownFunds;
            foreach (var pot in paidFrom)
            {
                if (missing <= 0m)
                {
                    break;
                }

                if (month.Balances[pot] <= 0m)
                {
                    continue;
                }

                var taken = Math.Min(missing, month.Balances[pot]);
                month.Balances[pot] -= taken;
                month.Withdrawals[pot] += taken;
                missing -= taken;
            }

            month.Expenses += price * purchase.CostsShare;
            month.HomesBought += price;
            _homesOwned[home] = true;

            // A home that isn't the own home comes into the taxes on real estate as a deposit, so it pays from the next
            // 1 January, on what it is worth then.
            if (_taxYear is { } taxYear && !calculator._homes[home].Home.IsOwnHome)
            {
                _homePositions[home] = (CapitalTaxPosition.Open(0m) with { AmountsIndex = taxYear.AmountsIndex })
                    .StartYear(0m, 1m)
                    .Adjust(price, 0m);
            }

            // A mortgage with a principal borrows it, grown with the value of the home; the one without, what is left.
            var index = _amounts.HomeIndexes[home];
            var rest = price * (1m - purchase.DownPaymentShare);
            int? restMortgage = null;
            foreach (var mortgage in calculator._homes[home].Mortgages)
            {
                if (calculator._mortgages[mortgage].Principal is not { } principal)
                {
                    restMortgage = mortgage;
                    continue;
                }

                var borrowed = principal * index;
                TakeOut(month, mortgage, borrowed, index);
                rest -= borrowed;
            }

            if (restMortgage is { } last)
            {
                TakeOut(month, last, Math.Max(0m, rest), index);
            }
        }

        /// <summary>
        /// Takes out a mortgage for a home bought this month: its months count from now. Its additional loan parts follow
        /// the value of the home like the principals, as the plan checks them in money of the first year; otherwise a home
        /// whose value fell could leave the main part less than nothing.
        /// </summary>
        private void TakeOut(Month month, int mortgage, decimal borrowed, decimal index)
        {
            var engine = _calculator._mortgageEngines[mortgage];
            var parts = engine.Options.AdditionalParts;
            if (index != 1m && parts.Count > 0)
            {
                MortgagePart[] grown = [.. parts.Select(part => part with { Principal = part.Principal * index })];
                engine = new MortgageCalculator(engine.Options with { AdditionalParts = grown }, FixedRateSelector.Instance);

                // Grown apart, the parts may come to a hair more than what they share in, in decimal's last digit.
                borrowed = Math.Max(borrowed, grown.Sum(part => part.Principal));
            }

            _mortgages[mortgage] = engine.StartSimulation(borrowed);
            month.Borrowed[mortgage] = borrowed;
            month.TakenOut[mortgage] = true;
        }

        /// <summary>Every mortgage that runs works out the month, with its payment due at the end.</summary>
        private void PayMortgages(Month month, decimal position, decimal inflation)
        {
            var calculator = _calculator;
            for (var index = 0; index < _mortgages.Length; index++)
            {
                if (_mortgages[index] is not { } mortgage)
                {
                    continue;
                }

                // Without a follow-up rate a mortgage fixes its parts again at their agreed rates.
                var followUp = calculator._mortgages[index].Options.FollowUpAnnualInterestRate;
                var result = mortgage.Next(new PeriodInput
                {
                    InterestRate = followUp is { } rate ? Rate.Fixed(Place(rate, position)) : null,
                    InflationRate = Rate.Fixed(inflation),
                });
                month.MortgageResults[index] = result;
                month.Payments += result.Payment.Nominal;
                _mortgageYearInterest[index] += result.Interest.Nominal;
                if (calculator._ownHomeMortgages[index])
                {
                    _yearDeductibleInterest += result.DeductibleInterest.Nominal;
                }
            }
        }

        /// <summary>Every loan works out the month, with its payment due at the end, at its rate placed at the position.</summary>
        private void PayLoans(Month month, decimal position, decimal inflation)
        {
            var calculator = _calculator;
            for (var index = 0; index < _loans.Length; index++)
            {
                var result = _loans[index].Next(new PeriodInput
                {
                    InterestRate = Rate.Fixed(Place(calculator._loans[index].Options.AnnualInterestRate, position)),
                    InflationRate = Rate.Fixed(inflation),
                });
                month.LoanResults[index] = result;
                month.Payments += result.Payment.Nominal;
                _loanYearInterest[index] += result.Interest.Nominal;
            }
        }

        /// <summary>
        /// Moves the money of the start of a month: income and spending, the adjustments passed in for the start and the
        /// repayments go through cash; the withdrawals refill what it can't pay, the payments of the mortgages and the loans
        /// set aside; then the savings and the contributions take their turns.
        /// </summary>
        private void Move(Month month, decimal passedInAtStart, bool firstOfYear)
        {
            var calculator = _calculator;

            // Owning the home the household lives in stops the rent, and every home owned costs a share of its value.
            var ownHome = false;
            var runningCosts = 0m;
            for (var home = 0; home < _homesOwned.Length; home++)
            {
                if (_homesOwned[home])
                {
                    var slot = calculator._homes[home];
                    ownHome |= slot.Home.IsOwnHome;
                    runningCosts += slot.Home.YearlyCostShare * _amounts.HomeValue(home) / 12m;
                }
            }

            var income = calculator.Options.CashFlow.NetIncomeFromTaxation ? _netIncome : 0m;
            var expenses = runningCosts;
            for (var index = 0; index < calculator._items.Length; index++)
            {
                var item = calculator._items[index];
                if (!Moment.Contains(item.Source.From, item.Source.Until, month.Number, _reached)
                    || (item.Kind == ItemKind.Rent && ownHome))
                {
                    continue;
                }

                if (item.Kind == ItemKind.Income)
                {
                    income += _amounts.Items[index];
                }
                else
                {
                    expenses += _amounts.Items[index];
                }
            }

            month.Income = income;
            month.Expenses += expenses;
            month.CashMove = passedInAtStart + income - expenses;
            month.Cash = (_cash.Results.Count > 0 ? _cash.Results[^1].ClosingBalance.Nominal : _startingAmount)
                + month.CashMove;

            // Repayments are paid like the spending, but never more than a loan owes.
            for (var index = 0; index < calculator._repayments.Length; index++)
            {
                var (rule, pot) = calculator._repayments[index];
                if (!Moment.Contains(rule.From, rule.Until, month.Number, _reached) || month.Balances[pot] >= 0m)
                {
                    continue;
                }

                var paid = Math.Min(_amounts.Repayments[index], -month.Balances[pot]);
                month.Balances[pot] += paid;
                month.Deposits[pot] += paid;
                month.Cash -= paid;
                month.CashMove -= paid;
            }

            // What cash can't pay, with the payments due at the end set aside, the withdrawals refill to zero.
            foreach (var pot in calculator._withdrawals)
            {
                var shortfall = month.Payments - month.Cash;
                if (shortfall <= 0m)
                {
                    break;
                }

                if (month.Balances[pot] <= 0m)
                {
                    continue;
                }

                var taken = Math.Min(month.Balances[pot], shortfall);
                month.Balances[pot] -= taken;
                month.Withdrawals[pot] += taken;
                month.Cash += taken;
                month.CashMove += taken;
            }

            foreach (var turn in calculator._turns)
            {
                switch (turn)
                {
                    case Saving saving:
                        Save(month, saving);
                        break;
                    case Contributing contributing when firstOfYear:
                        Contribute(month, contributing);
                        break;
                }
            }
        }

        /// <summary>
        /// A saving takes its turn: cash gives its share of what it holds above the reserve, with the payments of the
        /// mortgages and the loans set aside, up to what the rule wants; the pots the rule pays from give the rest, as far as
        /// they hold it.
        /// </summary>
        private void Save(Month month, Saving saving)
        {
            var (rule, pot, paidFrom, index) = saving;
            if (!Moment.Contains(rule.From, rule.Until, month.Number, _reached))
            {
                return;
            }

            decimal? wish = rule.MonthlyAmount is null ? null : _amounts.SaveAmounts[index];
            if (rule.Target is not null)
            {
                var room = Math.Max(0m, _amounts.SaveTargets[index] - month.Balances[pot]);
                wish = wish is { } most ? Math.Min(most, room) : room;
            }

            var fromCash = rule.Share * Math.Max(0m, month.Cash - month.Payments - _amounts.Reserve);
            if (wish is { } limit)
            {
                fromCash = Math.Min(fromCash, limit);
            }

            month.Balances[pot] += fromCash;
            month.Deposits[pot] += fromCash;
            month.Cash -= fromCash;
            month.CashMove -= fromCash;

            if (wish is { } wanted)
            {
                var given = TakeFrom(month, paidFrom, wanted - fromCash);
                month.Balances[pot] += given;
                month.Deposits[pot] += given;
            }
        }

        /// <summary>
        /// A contribution takes its turn, in the first month of a year in its window that is one of its pension's
        /// accumulation years: cash gives what it holds above the reserve, with the payments of the mortgages and the loans
        /// set aside, up to the yearly amount; the pots the rule pays from give the rest, as far as they hold it.
        /// </summary>
        private void Contribute(Month month, Contributing contributing)
        {
            var (rule, pension, paidFrom, index) = contributing;
            if (!Moment.Contains(rule.From, rule.Until, month.Number, _reached)
                || Period.Month.YearOf(month.Number) > _calculator._pensions[pension].Options.AccumulationYears)
            {
                return;
            }

            // Without an amount it contributes what the year's deduction limit of the pension's holder has left.
            var holder = _calculator._pensionHolders[pension];
            var wanted = rule.YearlyAmount is null
                ? Math.Max(0m, TaxYearOf(holder).PensionDeductionLimit!.Value - _yearDeducted[holder])
                : _amounts.Contributions[index];
            var fromCash = Math.Min(wanted, Math.Max(0m, month.Cash - month.Payments - _amounts.Reserve));
            month.Cash -= fromCash;
            month.CashMove -= fromCash;
            var contribution = fromCash + TakeFrom(month, paidFrom, wanted - fromCash);
            month.PensionDeposits[pension] += contribution;
            if (_taxYear is not null && contribution > 0m)
            {
                Deduct(holder, pension, contribution);
            }
        }

        /// <summary>
        /// Deducts a contribution: what it adds to the deductible contributions of the year of the pension's holder,
        /// whose pensions share that holder's deduction limit in the order the contributions are made. The rest comes
        /// back tax-free with the payouts of its pension.
        /// </summary>
        private void Deduct(int holder, int pension, decimal contribution)
        {
            _yearContributions[holder] += contribution;
            var deductible = TaxYearOf(holder).DeductibleContributions(_yearContributions[holder]);
            _notDeducted[pension] += contribution - (deductible - _yearDeducted[holder]);
            _yearDeducted[holder] = deductible;
        }

        /// <summary>Takes up to an amount from pots, in order, each as far as it holds it, and returns what they gave.</summary>
        private static decimal TakeFrom(Month month, int[] pots, decimal amount)
        {
            var given = 0m;
            foreach (var pot in pots)
            {
                var missing = amount - given;
                if (missing <= 0m)
                {
                    break;
                }

                if (month.Balances[pot] <= 0m)
                {
                    continue;
                }

                var taken = Math.Min(missing, month.Balances[pot]);
                month.Balances[pot] -= taken;
                month.Withdrawals[pot] += taken;
                given += taken;
            }

            return given;
        }

        /// <summary>
        /// A pension grows by the month's return, and in the last month of a year calculates the year: with the return and
        /// the inflation of the year's months compounded, which is the annual rate itself while it stayed the same all year.
        /// </summary>
        private PensionMonth GrowPension(int index, Month month, decimal position, decimal closingIndex)
        {
            var year = _pensionYears[index];
            var annualRate = Place(_calculator._pensions[index].Options.AnnualInterestRate, position);
            var monthlyRate = AnnualRates.ToPeriodRate(annualRate, Period.Month, AnnualRateConvention.Effective);
            if (Period.Month.IsFirstPeriodOfYear(month.Number))
            {
                year.Growth = 1m;
                year.FirstRate = annualRate;
                year.RateStayed = true;
            }
            else
            {
                year.RateStayed &= annualRate == year.FirstRate;
            }

            year.Growth *= 1m + monthlyRate;
            var deposits = month.PensionDeposits[index];
            var balance = year.Value + deposits;
            var interest = balance * monthlyRate;
            var closing = balance + interest;
            var payout = 0m;
            PensionPeriodResult? engine = null;
            if (Period.Month.IsLastPeriodOfYear(month.Number))
            {
                var yearRate = year.RateStayed ? year.FirstRate : year.Growth - 1m;
                var yearInflation = _inflationStayed ? _yearInflation : closingIndex / _yearOpeningIndex - 1m;
                engine = _pensions[index].Next(new PeriodInput
                {
                    InterestRate = Rate.Fixed(yearRate),
                    InflationRate = Rate.Fixed(yearInflation),
                });
                payout = engine.Payout.Nominal;
                closing = engine.ClosingBalance.Nominal;
                interest = closing + payout - balance;

                // What pays back contributions that weren't deducted comes back tax-free; the rest is taxed as income.
                if (_taxYear is not null && payout > 0m)
                {
                    var taxFree = Math.Min(payout, _notDeducted[index]);
                    _notDeducted[index] -= taxFree;
                    _yearTaxablePayouts[_calculator._pensionHolders[index]] += payout - taxFree;
                }
            }

            year.Value = closing;
            return new PensionMonth(deposits, payout, interest, closing, engine);
        }

        /// <summary>
        /// Settles the taxes of a year at the end of its last month, all from cash: the taxes on the gains the pots'
        /// withdrawals realized, which their engines took out of what was withdrawn; the household's taxes on capital; and
        /// what the plan's items change in the income tax on the own income of each taxpayer, or what comes back of it.
        /// </summary>
        private void SettleYear(Month month, TaxYear taxYear, CompoundInterestPeriodResult[] pots, decimal cashInterest)
        {
            for (var index = 0; index < pots.Length; index++)
            {
                month.CashTaxes += pots[index].Tax.Nominal;
            }

            var capitalTax = CapitalTaxOf(taxYear, cashInterest);
            month.CapitalTax = capitalTax;
            month.CashTaxes += capitalTax.Result.Tax;
            _capitalLosses = capitalTax.Result.LossesCarriedForward;

            // One calculation per taxpayer of their own income with their items of the plan, against their own income
            // alone. Each has the contributions to and the payouts of their own pensions; the own home goes to one of
            // them.
            var first = OwnItems(First, taxYear);
            var firstWithHome = WithOwnHome(first);
            var firstTaxWithHome = taxYear.IncomeTaxOn(firstWithHome);
            if (_partnerTaxYear is not { } partnerYear)
            {
                month.IncomeTax = IncomeTaxOf(taxYear, firstWithHome, firstTaxWithHome);
            }
            else
            {
                // The own home goes to the partner with whom the income tax of both together is lowest, and to the
                // first when it is the same.
                var partner = OwnItems(Partner, partnerYear);
                var partnerWithHome = WithOwnHome(partner);
                var firstTax = taxYear.IncomeTaxOn(first);
                var partnerTax = partnerYear.IncomeTaxOn(partner);
                var partnerTaxWithHome = partnerYear.IncomeTaxOn(partnerWithHome);
                if (firstTaxWithHome.Tax + partnerTax.Tax <= firstTax.Tax + partnerTaxWithHome.Tax)
                {
                    month.IncomeTax = IncomeTaxOf(taxYear, firstWithHome, firstTaxWithHome);
                    month.PartnerIncomeTax = IncomeTaxOf(partnerYear, partner, partnerTax);
                }
                else
                {
                    month.IncomeTax = IncomeTaxOf(taxYear, first, firstTax);
                    month.PartnerIncomeTax = IncomeTaxOf(partnerYear, partnerWithHome, partnerTaxWithHome);
                }

                month.CashTaxes += month.PartnerIncomeTax.Value.Settlement;
            }

            month.CashTaxes += month.IncomeTax.Value.Settlement;
        }

        /// <summary>
        /// The household's taxes on capital of a year: one calculation of the pots and cash with an asset class and the homes
        /// that aren't the own home, minus the loans, the pots without an asset class that started the year below zero and
        /// the mortgages of the homes that aren't the own home. A holding's return is its interest, or for a home its change
        /// in value, as the money the plan moves in and out isn't a return.
        /// </summary>
        /// <param name="taxYear">The tax year.</param>
        /// <param name="cashInterest">The interest of cash in the last month, which it calculates after the taxes.</param>
        private YearCapitalTax CapitalTaxOf(TaxYear taxYear, decimal cashInterest)
        {
            var calculator = _calculator;
            var currency = calculator._currency;
            var holdings = new List<CapitalHolding>();
            var debts = 0m;
            var debtInterest = 0m;
            for (var index = 0; index < _potYearOpening.Length; index++)
            {
                if (calculator._potClasses[index] is { } assetClass)
                {
                    holdings.Add(Holding(assetClass, _potYearOpening[index], _potYearInterest[index]));
                }
                else if (_potYearOpening[index] < 0m)
                {
                    debts -= _potYearOpening[index];
                    debtInterest -= _potYearInterest[index];
                }
            }

            if (calculator._cashClass is { } cashClass)
            {
                holdings.Add(Holding(cashClass, _cashYearOpening, _cashYearInterest + cashInterest));
            }

            for (var home = 0; home < _homePositions.Length; home++)
            {
                if (_homePositions[home] is { } position)
                {
                    var growth = _amounts.HomeValue(home) - position.YearOpeningBalance - position.YearNetDeposits;
                    holdings.Add(Holding(AssetClass.RealEstate, position.YearOpeningBalance, growth));
                }
            }

            for (var index = 0; index < _loanYearOpening.Length; index++)
            {
                debts += Math.Max(0m, _loanYearOpening[index]);
                debtInterest += _loanYearInterest[index];
            }

            for (var index = 0; index < _mortgageYearOpening.Length; index++)
            {
                if (!calculator._ownHomeMortgages[index])
                {
                    debts += Math.Max(0m, _mortgageYearOpening[index]);
                    debtInterest += _mortgageYearInterest[index];
                }
            }

            var items = new CapitalTaxItems
            {
                Holdings = holdings,
                Debts = debts,
                DebtInterest = debtInterest,
                LossesCarriedForward = _capitalLosses,
            };
            var result = calculator._capitalTaxes!.CapitalTaxOn(taxYear.CalendarYear, items, taxYear.AmountsIndex);
            return new YearCapitalTax(
                holdings.Sum(holding => holding.Year.OpeningBalance),
                debts,
                debtInterest,
                holdings.Sum(holding => holding.Year.Return),
                result);

            // Every holding is the plan's own, so it is in the plan's currency.
            CapitalHolding Holding(AssetClass assetClass, decimal openingBalance, decimal yearReturn) =>
                new(assetClass, new CapitalTaxYear { OpeningBalance = openingBalance, Return = yearReturn })
                {
                    Currency = currency,
                };
        }

        /// <summary>
        /// A taxpayer's own items of a year: the own income, the deducted contributions to their pensions and the
        /// taxable part of their payouts.
        /// </summary>
        private IncomeTaxItems OwnItems(int taxpayer, TaxYear year) => new()
        {
            OwnIncome = year.OwnIncome,
            Additions = _yearTaxablePayouts[taxpayer],
            Deductions = _yearDeducted[taxpayer],
        };

        /// <summary>
        /// Items with the own home of the year: its imputed rent for the months it was owned, and the deductible
        /// interest of its mortgages.
        /// </summary>
        private IncomeTaxItems WithOwnHome(IncomeTaxItems items) => items with
        {
            HomeValue = _ownHomeMonths > 0 ? _amounts.HomeValue(_calculator._ownHome) : 0m,
            DeductibleInterest = _yearDeductibleInterest,
            OwnHomeMonths = _ownHomeMonths,
        };

        /// <summary>
        /// A taxpayer's income tax of a year, with the tax on their items and on their own income alone.
        /// </summary>
        private static YearIncomeTax IncomeTaxOf(TaxYear year, IncomeTaxItems items, IncomeTaxResult withItems) => new(
            items.OwnIncome,
            items.Deductions,
            items.Additions,
            items.DeductibleInterest,
            withItems,
            year.IncomeTaxOn(new IncomeTaxItems { OwnIncome = items.OwnIncome }).Tax);

        /// <summary>The result of a month: every account, the homes, and the household's net worth.</summary>
        private PlanPeriodResult Report(
            Month month,
            PlanPeriodResult? previous,
            CompoundInterestPeriodResult cash,
            CompoundInterestPeriodResult[] pots,
            PensionMonth[] pensions,
            decimal passedInAtStart)
        {
            var calculator = _calculator;
            var openingIndex = month.OpeningIndex;
            var closingIndex = cash.PriceIndex;
            var adjustment = cash.Adjustment;
            var interest = cash.Interest;
            var closing = cash.ClosingBalance;
            var accounts = new PlanAccountResult[calculator._accounts.Length];
            for (var slot = 0; slot < accounts.Length; slot++)
            {
                var (kind, index) = calculator._accounts[slot];
                PlanAccountResult account;
                switch (kind)
                {
                    case AccountKind.Pot:
                        var pot = pots[index];
                        account = new PlanAccountResult
                        {
                            Account = calculator._pots[index],
                            OpeningBalance = pot.OpeningBalance,
                            Deposits = Amount.Deflate(month.Deposits[index], openingIndex),
                            Withdrawals = Amount.Deflate(month.Withdrawals[index], openingIndex),
                            Interest = pot.Interest,
                            ClosingBalance = pot.ClosingBalance,
                            EngineResult = pot,
                        };
                        adjustment += pot.Adjustment;
                        break;
                    case AccountKind.Pension:
                        var pension = pensions[index];
                        account = new PlanAccountResult
                        {
                            Account = calculator._pensions[index],
                            OpeningBalance = previous?.Accounts[slot].ClosingBalance
                                ?? Start(calculator._pensions[index].StartingBalance),
                            Deposits = Amount.Deflate(pension.Deposits, openingIndex),
                            Withdrawals = Amount.Deflate(pension.Payout, closingIndex),
                            Interest = Amount.Deflate(pension.Interest, closingIndex),
                            ClosingBalance = Amount.Deflate(pension.Closing, closingIndex),
                            EngineResult = pension.Engine,
                        };
                        adjustment += account.Deposits - account.Withdrawals;
                        break;
                    case AccountKind.Loan:
                        account = LoanAccountResult(month, previous, slot, index, closingIndex);
                        adjustment += account.Deposits - account.Withdrawals;
                        break;
                    default:
                        account = MortgageAccountResult(month, previous, slot, index, closingIndex);
                        adjustment += account.Deposits - account.Withdrawals;
                        break;
                }

                accounts[slot] = account;
                interest += account.Interest;
                closing += account.ClosingBalance;
            }

            // The homes: what came in by buying them, their change in value, and what they are worth now.
            var homeValue = 0m;
            for (var home = 0; home < _homesOwned.Length; home++)
            {
                if (_homesOwned[home])
                {
                    homeValue += _amounts.HomeValue(home);
                }
            }

            var homes = Amount.Deflate(homeValue, closingIndex);
            adjustment += Amount.Deflate(month.HomesBought, openingIndex);
            interest += Amount.Deflate(month.HomeGrowth, closingIndex);
            closing += homes;

            // The return is earned on the opening net worth and what came in at the start of the month; the money moved
            // between the accounts, and into a home, adds up to nothing but the costs of buying it.
            var opening = previous?.ClosingBalance ?? Start(_startingNetWorth);
            var earnedOn = opening.Nominal + month.Income - month.Expenses + passedInAtStart;
            var interestRate = earnedOn > 0m ? interest.Nominal / earnedOn : 0m;
            return new PlanPeriodResult(
                new PeriodResult
                {
                    PeriodNumber = month.Number,
                    Currency = _calculator._currency,
                    InterestRate = interestRate,
                    InflationRate = cash.InflationRate,
                    RealInterestRate = (1m + interestRate) / (1m + cash.InflationRate) - 1m,
                    PriceIndex = closingIndex,
                    OpeningBalance = opening,
                    Adjustment = adjustment,
                    Interest = interest,
                    ClosingBalance = closing,
                    TotalAdjustments = previous is null ? adjustment : previous.TotalAdjustments + adjustment,
                    TotalInterest = previous is null ? interest : previous.TotalInterest + interest,
                },
                cash,
                new PlanAccountResults(accounts))
            {
                Income = Amount.Deflate(month.Income, openingIndex),
                Expenses = Amount.Deflate(month.Expenses, openingIndex),
                HomeValue = homes,
                Milestones = month.Reached.Count > 0 ? new ReachedMilestones(month.Reached) : ReachedMilestones.None,
                Taxes = Amount.Deflate(month.CashTaxes, closingIndex),
                IncomeTax = month.IncomeTax?.Deflated(closingIndex),
                PartnerIncomeTax = month.PartnerIncomeTax?.Deflated(closingIndex),
                CapitalTax = month.CapitalTax?.Deflated(closingIndex),
            };
        }

        /// <summary>
        /// The month of a loan as the plan sees it: a debt below zero, owed from the start, into which its payment goes.
        /// </summary>
        private PlanAccountResult LoanAccountResult(
            Month month,
            PlanPeriodResult? previous,
            int slot,
            int index,
            decimal closingIndex)
        {
            var result = month.LoanResults[index];
            return new PlanAccountResult
            {
                Account = _calculator._loans[index],
                OpeningBalance = previous?.Accounts[slot].ClosingBalance ?? Start(-result.OpeningBalance.Nominal),
                Deposits = Amount.Deflate(result.Payment.Nominal, closingIndex),
                Withdrawals = default,
                Interest = Amount.Deflate(-result.Interest.Nominal, closingIndex),
                ClosingBalance = Amount.Deflate(-result.ClosingBalance.Nominal, closingIndex),
                EngineResult = result,
            };
        }

        /// <summary>
        /// The month of a mortgage as the plan sees it: a debt below zero, into which its payment goes and out of which
        /// what it borrowed came. Before its home is the plan's, it has nothing.
        /// </summary>
        private PlanAccountResult MortgageAccountResult(
            Month month,
            PlanPeriodResult? previous,
            int slot,
            int index,
            decimal closingIndex)
        {
            var account = _calculator._mortgages[index];
            if (month.MortgageResults[index] is not { } result)
            {
                return new PlanAccountResult
                {
                    Account = account,
                    OpeningBalance = default,
                    Deposits = default,
                    Withdrawals = default,
                    Interest = default,
                    ClosingBalance = default,
                };
            }

            var opening = month.TakenOut[index]
                ? default
                : previous?.Accounts[slot].ClosingBalance ?? Start(-result.OpeningBalance.Nominal);
            return new PlanAccountResult
            {
                Account = account,
                OpeningBalance = opening,
                Deposits = Amount.Deflate(result.Payment.Nominal, closingIndex),
                Withdrawals = Amount.Deflate(month.Borrowed[index], month.OpeningIndex),
                Interest = Amount.Deflate(-result.Interest.Nominal, closingIndex),
                ClosingBalance = Amount.Deflate(-result.ClosingBalance.Nominal, closingIndex),
                EngineResult = result,
            };
        }
    }
}
