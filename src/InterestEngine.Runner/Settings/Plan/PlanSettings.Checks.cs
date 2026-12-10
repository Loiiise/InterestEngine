using InterestEngine.Loan;
using InterestEngine.Tax;

namespace InterestEngine.Runner;

public sealed partial class PlanSettings
{
    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// Beyond every value, it checks the ids and names (required and unique), that every id refers to an item of the
    /// right kind, that a milestone only waits for an earlier one, the homes and purchases, the rules, and what needs the
    /// taxes or a fiscal partner. A taxed plan checks its tax rules (<see cref="TaxRulesChecks.Check"/>), that they can tax
    /// the household's holdings together (<see cref="TaxRulesChecks.CheckJoint"/>), and that they have a limit on pension
    /// deductions when a contribution without an amount pays the most that can be deducted.
    /// </para>
    /// <para>
    /// Ids are unique among the accounts and milestones, names among the accounts and mortgages, among the homes, and among
    /// the milestones; the second of two is reported. Rules, goals, purchases and withdrawals refer to pots (a debt only
    /// pays itself off), and a moment's calendar year can't come before <see cref="StartYear"/>. An untaxed plan leaves out
    /// what only the taxes use: the tax rules, the taxpayers and the asset classes.
    /// </para>
    /// </remarks>
    public IReadOnlyList<SettingsIssue> Check(bool limits = true, IReadOnlyList<Band>? bands = null) =>
        new Checker(this, limits, bands).Check();

    /// <summary>
    /// Walks the settings in their order and reports every value the engine or the mapping would reject, with the limits a
    /// page adds to catch typing errors unless told to leave them out.
    /// </summary>
    private sealed class Checker
    {
        private readonly PlanSettings _plan;
        private readonly bool _limits;
        private readonly IReadOnlyList<Band>? _bands;
        private readonly List<SettingsIssue> _issues = [];
        private readonly HashSet<string> _pots;
        private readonly HashSet<string> _pensions;

        /// <summary>The place of every milestone id, the first one of each, to tell whether a moment may wait for it.</summary>
        private readonly Dictionary<string, int> _milestones = new(StringComparer.Ordinal);

        private readonly HashSet<string> _ids = new(StringComparer.Ordinal);
        private readonly HashSet<string> _accountNames = new(StringComparer.Ordinal);
        private readonly HashSet<string> _homeNames = new(StringComparer.Ordinal);
        private readonly HashSet<string> _milestoneNames = new(StringComparer.Ordinal);
        private int _ownHomes;

        public Checker(PlanSettings plan, bool limits, IReadOnlyList<Band>? bands)
        {
            _plan = plan;
            _limits = limits;
            _bands = bands;
            _pots = [.. plan.Accounts.OfType<PotSetting>().Select(pot => pot.Id)];
            _pensions = [.. plan.Accounts.OfType<PensionAccountSetting>().Select(pension => pension.Id)];
            for (var index = 0; index < plan.Milestones.Count; index++)
            {
                if (plan.Milestones[index].Id is { } id)
                {
                    _milestones.TryAdd(id, index);
                }
            }
        }

        public IReadOnlyList<SettingsIssue> Check()
        {
            CheckBasics();
            CheckCash();
            CheckTaxes();
            CheckCashFlow();
            CheckAccounts();
            CheckHomes();
            CheckMilestones();
            CheckRules();
            CheckPots(nameof(Withdrawals), _plan.Withdrawals);
            return _issues;
        }

        private void CheckBasics()
        {
            Checks.Year(_issues, nameof(StartYear), _plan.StartYear, _limits);
            Checks.Limited(_issues, nameof(Years), _plan.Years, 1, SettingsLimits.MaximumYears, _limits);
            _issues.AddRange(_plan.Inflation.Check(nameof(Inflation), _limits));
            Checks.Defined(_issues, nameof(Currency), _plan.Currency);
            _issues.AddRange(_plan.Scenarios.Check(nameof(Scenarios), _limits, _bands));
        }

        private void CheckCash()
        {
            var cash = _plan.Cash;
            _issues.AddRange(cash.InterestRate.Check($"{nameof(Cash)}.{nameof(CashSetting.InterestRate)}", _limits));
            Checks.AtLeast(_issues, $"{nameof(Cash)}.{nameof(CashSetting.Reserve)}", cash.Reserve, 0m);
            _issues.AddRange(cash.ReserveGrowth.Check($"{nameof(Cash)}.{nameof(CashSetting.ReserveGrowth)}"));
            CheckAssetClass($"{nameof(Cash)}.{nameof(CashSetting.AssetClass)}", cash.AssetClass);
        }

        private void CheckTaxes()
        {
            if (!_plan.Taxed)
            {
                if (_plan.NetIncomeFromTaxation)
                {
                    Add(nameof(NetIncomeFromTaxation), IssueKind.RequiresTaxes);
                }

                return;
            }

            // The household's holdings are taxed together, which needs rules that agree across the asset classes.
            var rules = TaxRulesChecks.Check(_plan.TaxRules, nameof(TaxRules));
            _issues.AddRange(rules.Count > 0 ? rules : TaxRulesChecks.CheckJoint(_plan.TaxRules, nameof(TaxRules)));
            CheckTaxpayer(nameof(You), _plan.You);
            if (_plan.Partner is { } partner)
            {
                CheckTaxpayer(nameof(Partner), partner);
            }
        }

        private void CheckTaxpayer(string field, TaxpayerSetting taxpayer)
        {
            for (var index = 0; index < taxpayer.Incomes.Count; index++)
            {
                _issues.AddRange(taxpayer.Incomes[index].Check(Checks.Item($"{field}.{nameof(TaxpayerSetting.Incomes)}", index), _limits));
            }

            Checks.Year(_issues, $"{field}.{nameof(TaxpayerSetting.StatePensionYear)}", taxpayer.StatePensionYear, _limits);
            Checks.AtLeast(_issues, $"{field}.{nameof(TaxpayerSetting.PensionAccrual)}", taxpayer.PensionAccrual, 0m);
        }

        private void CheckCashFlow()
        {
            for (var index = 0; index < _plan.Incomes.Count; index++)
            {
                CheckItem(Checks.Item(nameof(Incomes), index), _plan.Incomes[index]);
            }

            if (_plan.Rent is { } rent)
            {
                CheckItem(nameof(Rent), rent);
            }

            if (_plan.LivingCosts is { } livingCosts)
            {
                CheckItem(nameof(LivingCosts), livingCosts);
            }

            for (var index = 0; index < _plan.OtherExpenses.Count; index++)
            {
                CheckItem(Checks.Item(nameof(OtherExpenses), index), _plan.OtherExpenses[index]);
            }
        }

        private void CheckItem(string field, CashFlowSetting item)
        {
            CheckRequired($"{field}.{nameof(CashFlowSetting.Name)}", item.Name);
            var amount = $"{field}.{nameof(CashFlowSetting.MonthlyAmount)}";
            var growth = $"{field}.{nameof(CashFlowSetting.Growth)}";
            if (item.RealTarget is { } target)
            {
                // It grows by a share on top of prices, so it needs an amount to grow from, and prices to follow.
                var real = $"{field}.{nameof(CashFlowSetting.RealTarget)}";
                Checks.Above(_issues, amount, item.MonthlyAmount, 0m);
                Checks.Above(_issues, $"{real}.{nameof(RealTargetSetting.MonthlyAmount)}", target.MonthlyAmount, 0m);
                Checks.Limited(_issues, $"{real}.{nameof(RealTargetSetting.Years)}", target.Years, 1, SettingsLimits.MaximumYears, _limits);
                if (!FollowsInflation(item.Growth))
                {
                    Add(growth, IssueKind.MustFollowInflation);
                }
            }
            else
            {
                Checks.AtLeast(_issues, amount, item.MonthlyAmount, 0m);
            }

            _issues.AddRange(item.Growth.Check(growth));
            CheckMoment($"{field}.{nameof(CashFlowSetting.From)}", item.From, _plan.Milestones.Count);
            CheckMoment($"{field}.{nameof(CashFlowSetting.Until)}", item.Until, _plan.Milestones.Count);
        }

        private void CheckAccounts()
        {
            for (var index = 0; index < _plan.Accounts.Count; index++)
            {
                var account = _plan.Accounts[index];
                var field = Checks.Item(nameof(Accounts), index);
                CheckId($"{field}.{nameof(AccountSetting.Id)}", account.Id);
                CheckName($"{field}.{nameof(AccountSetting.Name)}", account.Name, _accountNames);
                switch (account)
                {
                    case PotSetting pot:
                        CheckPot(field, pot);
                        break;
                    case LoanAccountSetting loan:
                        CheckLoan(field, loan);
                        break;
                    case DebtSetting debt:
                        CheckDebt(field, debt);
                        break;
                    case PensionAccountSetting pension:
                        CheckPension(field, pension);
                        break;
                }
            }
        }

        private void CheckPot(string field, PotSetting pot)
        {
            Checks.AtLeast(_issues, $"{field}.{nameof(PotSetting.StartingBalance)}", pot.StartingBalance, 0m);
            _issues.AddRange(pot.Return.Check($"{field}.{nameof(PotSetting.Return)}", _limits));
            CheckAssetClass($"{field}.{nameof(PotSetting.AssetClass)}", pot.AssetClass);
        }

        private void CheckLoan(string field, LoanAccountSetting loan)
        {
            Checks.Above(_issues, $"{field}.{nameof(LoanAccountSetting.Principal)}", loan.Principal, 0m);
            _issues.AddRange(loan.InterestRate.Check($"{field}.{nameof(LoanAccountSetting.InterestRate)}", _limits));
            Checks.Defined(_issues, $"{field}.{nameof(LoanAccountSetting.RepaymentType)}", loan.RepaymentType);
            if (loan.RepaymentType == LoanRepaymentType.FixedPayment)
            {
                // It runs until it is paid off, so it has a payment instead of a term.
                var payment = $"{field}.{nameof(LoanAccountSetting.Payment)}";
                if (loan.Payment is { } value)
                {
                    Checks.Above(_issues, payment, value, 0m);
                }
                else
                {
                    Add(payment, IssueKind.Required);
                }
            }
            else
            {
                var term = $"{field}.{nameof(LoanAccountSetting.TermInMonths)}";
                Checks.Limited(_issues, term, loan.TermInMonths, 1, SettingsLimits.MaximumYears * 12, _limits);
            }

            Checks.Defined(_issues, $"{field}.{nameof(LoanAccountSetting.RateConvention)}", loan.RateConvention);
        }

        private void CheckDebt(string field, DebtSetting debt)
        {
            Checks.Above(_issues, $"{field}.{nameof(DebtSetting.Owed)}", debt.Owed, 0m);
            _issues.AddRange(debt.InterestRate.Check($"{field}.{nameof(DebtSetting.InterestRate)}", _limits));
            Checks.Above(_issues, $"{field}.{nameof(DebtSetting.MonthlyRepayment)}", debt.MonthlyRepayment, 0m);
            _issues.AddRange(debt.RepaymentGrowth.Check($"{field}.{nameof(DebtSetting.RepaymentGrowth)}"));
        }

        private void CheckPension(string field, PensionAccountSetting pension)
        {
            Checks.AtLeast(_issues, $"{field}.{nameof(PensionAccountSetting.StartingBalance)}", pension.StartingBalance, 0m);
            _issues.AddRange(pension.Return.Check($"{field}.{nameof(PensionAccountSetting.Return)}", _limits));
            var accumulation = $"{field}.{nameof(PensionAccountSetting.AccumulationYears)}";
            Checks.Limited(_issues, accumulation, pension.AccumulationYears, 0, SettingsLimits.MaximumYears, _limits);
            var payout = $"{field}.{nameof(PensionAccountSetting.PayoutYears)}";
            Checks.Limited(_issues, payout, pension.PayoutYears, 1, SettingsLimits.MaximumYears, _limits);

            // An untaxed plan has no partners to tell apart, so there it doesn't matter who holds the pension.
            if (pension.HeldByPartner && _plan.Taxed && _plan.Partner is null)
            {
                Add($"{field}.{nameof(PensionAccountSetting.HeldByPartner)}", IssueKind.RequiresPartner);
            }
        }

        private void CheckHomes()
        {
            for (var index = 0; index < _plan.Homes.Count; index++)
            {
                CheckHome(Checks.Item(nameof(Homes), index), _plan.Homes[index], owned: true);
            }
        }

        /// <summary>Checks a home and its mortgages.</summary>
        /// <param name="field">The path of the home.</param>
        /// <param name="home">The home.</param>
        /// <param name="owned">Whether it is owned from the start, rather than bought by a milestone.</param>
        private void CheckHome(string field, HomeSetting home, bool owned)
        {
            CheckName($"{field}.{nameof(HomeSetting.Name)}", home.Name, _homeNames);
            Checks.AtLeast(_issues, $"{field}.{nameof(HomeSetting.Value)}", home.Value, 0m);
            _issues.AddRange(home.ValueGrowth.Check($"{field}.{nameof(HomeSetting.ValueGrowth)}"));
            Checks.AtLeast(_issues, $"{field}.{nameof(HomeSetting.YearlyCostShare)}", home.YearlyCostShare, 0m);
            if (home.IsOwnHome)
            {
                // A home can't be sold yet, so a second own home would be lived in together with the first.
                _ownHomes++;
                if (_ownHomes > 1)
                {
                    Add($"{field}.{nameof(HomeSetting.IsOwnHome)}", IssueKind.TooManyOwnHomes);
                }
            }

            for (var index = 0; index < home.Mortgages.Count; index++)
            {
                CheckMortgage(Checks.Item($"{field}.{nameof(HomeSetting.Mortgages)}", index), home.Mortgages[index], owned);
            }
        }

        private void CheckMortgage(string field, MortgageSetting mortgage, bool owned)
        {
            CheckName($"{field}.{nameof(MortgageSetting.Name)}", mortgage.Name, _accountNames);
            var principal = $"{field}.{nameof(MortgageSetting.Principal)}";
            if (mortgage.Principal is { } value)
            {
                Checks.Above(_issues, principal, value, 0m);
                CheckRoomForParts(field, mortgage, value);
            }
            else if (owned)
            {
                // The mortgage of a home owned from the start is running: it owes what is left.
                Add(principal, IssueKind.Required);
            }

            Checks.Defined(_issues, $"{field}.{nameof(MortgageSetting.RepaymentType)}", mortgage.RepaymentType);
            Checks.Rate(_issues, $"{field}.{nameof(MortgageSetting.InterestRate)}", mortgage.InterestRate, _limits);
            var term = $"{field}.{nameof(MortgageSetting.TermYears)}";
            Checks.Limited(_issues, term, mortgage.TermYears, 1, SettingsLimits.MaximumMortgageYears, _limits);
            if (mortgage.FixedRateMonths is { } fixedRateMonths)
            {
                Checks.AtLeast(_issues, $"{field}.{nameof(MortgageSetting.FixedRateMonths)}", fixedRateMonths, 1);
            }

            if (mortgage.FollowUpRate is { } followUpRate)
            {
                _issues.AddRange(followUpRate.Check($"{field}.{nameof(MortgageSetting.FollowUpRate)}", _limits));
            }

            if (mortgage.InterestDeductionMonths is { } deductionMonths)
            {
                Checks.AtLeast(_issues, $"{field}.{nameof(MortgageSetting.InterestDeductionMonths)}", deductionMonths, 0);
            }

            for (var index = 0; index < mortgage.AdditionalParts.Count; index++)
            {
                mortgage.AdditionalParts[index].Check(_issues, Checks.Item($"{field}.{nameof(MortgageSetting.AdditionalParts)}", index), _limits);
            }

            Checks.Defined(_issues, $"{field}.{nameof(MortgageSetting.RateConvention)}", mortgage.RateConvention);
        }

        /// <summary>A mortgage borrows at least what its additional loan parts take, in money of the first year.</summary>
        private void CheckRoomForParts(string field, MortgageSetting mortgage, decimal borrowed)
        {
            if (mortgage.AdditionalParts.Sum(part => part.Principal) > borrowed)
            {
                Add($"{field}.{nameof(MortgageSetting.AdditionalParts)}", IssueKind.PartsExceedAmount);
            }
        }

        private void CheckMilestones()
        {
            for (var index = 0; index < _plan.Milestones.Count; index++)
            {
                var milestone = _plan.Milestones[index];
                var field = Checks.Item(nameof(Milestones), index);
                CheckId($"{field}.{nameof(MilestoneSetting.Id)}", milestone.Id);
                CheckName($"{field}.{nameof(MilestoneSetting.Name)}", milestone.Name, _milestoneNames);

                // It is checked after the milestones before it, so it can only wait for one of them.
                CheckMoment($"{field}.{nameof(MilestoneSetting.NotBefore)}", milestone.NotBefore, index);
                switch (milestone)
                {
                    case GoalSetting goal:
                        CheckGoal(field, goal);
                        break;
                    case PurchaseSetting purchase:
                        CheckPurchase(field, purchase);
                        break;
                }
            }
        }

        private void CheckGoal(string field, GoalSetting goal)
        {
            var pots = $"{field}.{nameof(GoalSetting.AccountIds)}";
            if (goal.AccountIds.Count == 0)
            {
                Add(pots, IssueKind.Required);
            }

            CheckPots(pots, goal.AccountIds);
            Checks.AtLeast(_issues, $"{field}.{nameof(GoalSetting.Amount)}", goal.Amount, 0m);
            _issues.AddRange(goal.AmountGrowth.Check($"{field}.{nameof(GoalSetting.AmountGrowth)}"));
        }

        private void CheckPurchase(string field, PurchaseSetting purchase)
        {
            var home = purchase.Home;
            var homeField = $"{field}.{nameof(PurchaseSetting.Home)}";
            CheckHome(homeField, home, owned: false);
            var downPayment = $"{field}.{nameof(PurchaseSetting.DownPaymentShare)}";
            Checks.Between(_issues, downPayment, purchase.DownPaymentShare, 0m, 1m);
            Checks.AtLeast(_issues, $"{field}.{nameof(PurchaseSetting.CostsShare)}", purchase.CostsShare, 0m);
            var pots = $"{field}.{nameof(PurchaseSetting.PaidFromIds)}";
            if (purchase.PaidFromIds.Count == 0 && purchase.DownPaymentShare + purchase.CostsShare > 0m)
            {
                Add(pots, IssueKind.Required);
            }

            CheckPots(pots, purchase.PaidFromIds);
            var mortgages = $"{homeField}.{nameof(HomeSetting.Mortgages)}";
            if (home.Mortgages.Count == 0)
            {
                // Without a mortgage, the own funds pay the whole price.
                if (purchase.DownPaymentShare < 1m)
                {
                    Add(downPayment, IssueKind.MustBeAtLeast, 1m);
                }

                return;
            }

            var rest = home.Mortgages.FindIndex(mortgage => mortgage.Principal is null);
            if (rest < 0 || home.Mortgages.FindLastIndex(mortgage => mortgage.Principal is null) != rest)
            {
                Add(mortgages, IssueKind.OneMortgageBorrowsTheRest);
                rest = -1;
            }

            if (purchase.DownPaymentShare is < 0m or > 1m || home.Value < 0m)
            {
                return;
            }

            // In money of the first year, as the principals follow the value of the home.
            var borrowed = home.Value * (1m - purchase.DownPaymentShare);
            var principals = home.Mortgages.Sum(mortgage => mortgage.Principal ?? 0m);
            if (principals > borrowed)
            {
                Add(mortgages, IssueKind.PartsExceedAmount);
            }
            else if (rest >= 0)
            {
                CheckRoomForParts(Checks.Item(mortgages, rest), home.Mortgages[rest], borrowed - principals);
            }
        }

        private void CheckRules()
        {
            for (var index = 0; index < _plan.Rules.Count; index++)
            {
                var rule = _plan.Rules[index];
                var field = Checks.Item(nameof(Rules), index);
                CheckMoment($"{field}.{nameof(RuleSetting.From)}", rule.From, _plan.Milestones.Count);
                CheckMoment($"{field}.{nameof(RuleSetting.Until)}", rule.Until, _plan.Milestones.Count);
                switch (rule)
                {
                    case SaveSetting save:
                        CheckSave(field, save);
                        break;
                    case ContributeSetting contribution:
                        CheckContribution(field, contribution);
                        break;
                }
            }
        }

        private void CheckSave(string field, SaveSetting save)
        {
            CheckReference($"{field}.{nameof(SaveSetting.AccountId)}", save.AccountId, _pots);
            var share = $"{field}.{nameof(SaveSetting.Share)}";
            Checks.Above(_issues, share, save.Share, 0m);
            Checks.AtMost(_issues, share, save.Share, 1m);
            if (save.MonthlyAmount is { } amount)
            {
                Checks.AtLeast(_issues, $"{field}.{nameof(SaveSetting.MonthlyAmount)}", amount, 0m);
            }

            if (save.Target is { } target)
            {
                Checks.AtLeast(_issues, $"{field}.{nameof(SaveSetting.Target)}", target, 0m);
            }

            _issues.AddRange(save.AmountsGrowth.Check($"{field}.{nameof(SaveSetting.AmountsGrowth)}"));

            // Without an amount or a target it wants everything, so the pots would give all they hold.
            var pots = $"{field}.{nameof(SaveSetting.PaidFromIds)}";
            if (save.PaidFromIds.Count > 0 && save.MonthlyAmount is null && save.Target is null)
            {
                Add(pots, IssueKind.RequiresAmountOrTarget);
            }

            CheckPots(pots, save.PaidFromIds, save.AccountId);
        }

        private void CheckContribution(string field, ContributeSetting contribution)
        {
            CheckReference($"{field}.{nameof(ContributeSetting.PensionId)}", contribution.PensionId, _pensions);
            var amount = $"{field}.{nameof(ContributeSetting.YearlyAmount)}";
            if (contribution.YearlyAmount is { } yearlyAmount)
            {
                Checks.AtLeast(_issues, amount, yearlyAmount, 0m);
            }
            else if (!_plan.Taxed)
            {
                // Maxing out pays the room to deduct, which the taxes work out.
                Add(amount, IssueKind.RequiresTaxes);
            }
            else if (_plan.TaxRules?.PensionDeductionLimit is null)
            {
                // Without a limit every contribution is deducted in full, so there's no most to pay.
                Add(amount, IssueKind.RequiresDeductionLimit);
            }

            _issues.AddRange(contribution.AmountGrowth.Check($"{field}.{nameof(ContributeSetting.AmountGrowth)}"));
            CheckPots($"{field}.{nameof(ContributeSetting.PaidFromIds)}", contribution.PaidFromIds);
        }

        /// <summary>Checks a moment; one that waits for a milestone may only wait for one of the first ones.</summary>
        /// <param name="field">The path of the moment.</param>
        /// <param name="moment">The moment.</param>
        /// <param name="milestonesBefore">How many milestones, from the first, it may wait for.</param>
        private void CheckMoment(string field, MomentSetting moment, int milestonesBefore)
        {
            Checks.Defined(_issues, $"{field}.{nameof(MomentSetting.Kind)}", moment.Kind);
            switch (moment.Kind)
            {
                case MomentKind.Month:
                    CheckYear(field, moment.Year);
                    Checks.Between(_issues, $"{field}.{nameof(MomentSetting.Month)}", moment.Month, 1, 12);
                    break;
                case MomentKind.Year:
                    CheckYear(field, moment.Year);
                    break;
                case MomentKind.Milestone:
                    var id = $"{field}.{nameof(MomentSetting.MilestoneId)}";
                    if (string.IsNullOrWhiteSpace(moment.MilestoneId))
                    {
                        Add(id, IssueKind.Required);
                    }
                    else if (!_milestones.TryGetValue(moment.MilestoneId, out var index))
                    {
                        Add(id, IssueKind.UnknownReference);
                    }
                    else if (index >= milestonesBefore)
                    {
                        Add(id, IssueKind.NotEarlier);
                    }

                    break;
            }
        }

        /// <summary>The calendar year of a moment: from the plan's start year, as no month comes before the first.</summary>
        private void CheckYear(string field, int year) =>
            Checks.Limited(_issues, $"{field}.{nameof(MomentSetting.Year)}", year, _plan.StartYear, SettingsLimits.LastYear, _limits);

        /// <summary>An asset class, which only a taxed plan uses.</summary>
        private void CheckAssetClass(string field, AssetClass? assetClass)
        {
            if (_plan.Taxed && assetClass is { } value)
            {
                Checks.Defined(_issues, field, value);
            }
        }

        /// <summary>An id, required and unique among the accounts and milestones.</summary>
        private void CheckId(string field, string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Add(field, IssueKind.Required);
            }
            else if (!_ids.Add(id))
            {
                Add(field, IssueKind.Duplicate);
            }
        }

        /// <summary>A name, required and unique among the names given.</summary>
        private void CheckName(string field, string name, HashSet<string> names)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                Add(field, IssueKind.Required);
            }
            else if (!names.Add(name))
            {
                Add(field, IssueKind.Duplicate);
            }
        }

        private void CheckRequired(string field, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                Add(field, IssueKind.Required);
            }
        }

        /// <summary>An id that must name one of the items given.</summary>
        private void CheckReference(string field, string id, HashSet<string> ids)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Add(field, IssueKind.Required);
            }
            else if (!ids.Contains(id))
            {
                Add(field, IssueKind.UnknownReference);
            }
        }

        /// <summary>A list of pots, each once, and none the pot a rule saves into.</summary>
        /// <param name="field">The path of the list.</param>
        /// <param name="ids">The ids of the pots.</param>
        /// <param name="into">The id of the pot the rule saves into, if any.</param>
        private void CheckPots(string field, List<string> ids, string? into = null)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < ids.Count; index++)
            {
                var item = Checks.Item(field, index);
                var id = ids[index];
                CheckReference(item, id, _pots);
                if (!string.IsNullOrWhiteSpace(id) && id == into)
                {
                    Add(item, IssueKind.PaysFromItself);
                }
                else if (!seen.Add(id))
                {
                    Add(item, IssueKind.Duplicate);
                }
            }
        }

        private void Add(string field, IssueKind kind, decimal? limit = null) => _issues.Add(new SettingsIssue(field, kind, limit));

        /// <summary>Whether a growth follows all of inflation: rising with prices, or a custom growth that comes to the same.</summary>
        private static bool FollowsInflation(GrowthSetting growth) =>
            growth.Kind == GrowthKind.FollowsInflation
            || (growth.Kind == GrowthKind.Custom && growth.AnnualIncrease == 0m && growth.InflationLinkage == 1m);
    }
}
