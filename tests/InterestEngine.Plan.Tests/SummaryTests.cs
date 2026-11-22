using System.Reflection;

namespace InterestEngine.Plan.Tests;

// A summary of several months of a plan: income, expenses and taxes are summed, the home value comes from the last month,
// cash and every account are summarized on their own, the milestones and income taxes of the months covered are kept,
// and the return on net worth is compounded over the whole span, not per year.
//
// The generated runs are taxed under a flat system with own-home rules and a wealth tax: a salary, rent until a home is
// bought, and living costs; savings, investments, a car loan and a pension; a savings goal, then the purchase of a home
// with two mortgages; and contributions to the pension from the purchase on. A high income buys the home within the first
// year; a low one never does.
public class SummaryTests
{
    private const int Months = 60;

    /// <summary>The magnitude of the figures, for comparing them to 20 significant digits.</summary>
    private const decimal Scale = 1_000_000m;

    private static readonly PotAccount Savings = Plans.Pot("Sparen", 0.015m, 5_000m).Taxed(AssetClass.Savings);
    private static readonly PotAccount Investments = Plans.Pot("Beleggen", 0.06m).Taxed(AssetClass.Investments);
    private static readonly LoanAccount CarLoan = Plans.Loan("Auto", 6_000m, termInPeriods: 24);
    private static readonly PensionAccount Pension =
        Plans.Pension("Lijfrente", 0.05m, accumulationYears: 3, payoutYears: 2, startingBalance: 2_000m);

    private static readonly MortgageAccount Bank =
        Plans.Mortgage("Bank", repaymentType: MortgageRepaymentType.Annuity, annualInterestRate: 0.042m).Deductible();

    private static readonly MortgageAccount Family =
        Plans.Mortgage("Familie", 10_000m, MortgageRepaymentType.Linear, 0.02m, termInMonths: 120);

    private static readonly Goal Saved = new() { Name = "Spaardoel", Accounts = [Savings], Amount = 20_000m };

    private static readonly HomePurchase Purchase = new()
    {
        Name = "Huis gekocht",
        Home = new Home { Name = "Huis", Value = 150_000m, YearlyCostShare = 0.01m, Mortgages = [Bank, Family] },
        DownPaymentShare = 0.05m,
        CostsShare = 0.04m,
        PaidFrom = [Savings, Investments],
        NotBefore = Moment.At(Saved),
    };

    private static readonly Dictionary<string, Rule> Rules = new()
    {
        [nameof(PlanPeriodResult.Income)] = Rule.Sum,
        [nameof(PlanPeriodResult.Expenses)] = Rule.Sum,
        [nameof(PlanPeriodResult.HomeValue)] = Rule.Last,
        [nameof(PlanPeriodResult.Taxes)] = Rule.Sum,
    };

    public static TheoryData<decimal, decimal> Runs => Grid.Of([4_500m, 2_500m], [0m, 0.02m]);

    [Fact]
    public void Combines_every_figure_by_its_rule()
    {
        var first = new PlanPeriodResult(Summaries.Figures(1), Cash(1), new PlanAccountResults([]));
        var second = new PlanPeriodResult(Summaries.Figures(2), Cash(2), new PlanAccountResults([]));
        Summaries.GiveDistinctAmounts(first, second);

        new[] { first, second }.Summarize().ShouldFollowRules(first, second, Rules);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Income_expenses_and_taxes_are_summed_and_the_home_value_is_the_last(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.Income.ShouldBeApproximately(span.Summed(result => result.Income), Scale);
            summary.Expenses.ShouldBeApproximately(span.Summed(result => result.Expenses), Scale);
            summary.Taxes.ShouldBeApproximately(span.Summed(result => result.Taxes), Scale);
            summary.Adjustment.ShouldBeApproximately(span.Summed(result => result.Adjustment), Scale);
            summary.Interest.ShouldBeApproximately(span.Summed(result => result.Interest), Scale);
            summary.HomeValue.ShouldBe(span[^1].HomeValue);
            summary.OpeningBalance.ShouldBe(span[0].OpeningBalance);
            summary.ClosingBalance.ShouldBe(span[^1].ClosingBalance);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Net_worth_still_follows_from_the_money_that_came_in_and_the_return(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var summary = results.Span(from, to).Summarize();

            summary.Adjustment.Nominal.ShouldBeApproximately(
                summary.Income.Nominal - summary.Expenses.Nominal - summary.Taxes.Nominal,
                Scale);
            summary.ClosingBalance.Nominal.ShouldBeApproximately(
                summary.OpeningBalance.Nominal + summary.Adjustment.Nominal + summary.Interest.Nominal,
                Scale);
            summary.ClosingBalance.Nominal.ShouldBeApproximately(
                summary.Cash.ClosingBalance.Nominal
                    + summary.Accounts.Sum(account => account.ClosingBalance.Nominal)
                    + summary.HomeValue.Nominal,
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Cash_is_summarized_as_a_pot(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var span = results.Span(from, to);

            span.Summarize().Cash.ShouldBe(span.Select(result => result.Cash).Summarize());
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_account_is_summarized_on_its_own(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.Accounts.Select(account => account.Account).ShouldBe(span[0].Accounts.Select(account => account.Account));
            foreach (var account in summary.Accounts)
            {
                var months = span.Select(result => result.Accounts[account.Account]).ToList();

                account.OpeningBalance.ShouldBe(months[0].OpeningBalance);
                account.ClosingBalance.ShouldBe(months[^1].ClosingBalance);
                account.Deposits.ShouldBeApproximately(months.Summed(month => month.Deposits), Scale);
                account.Withdrawals.ShouldBeApproximately(months.Summed(month => month.Withdrawals), Scale);
                account.Interest.ShouldBeApproximately(months.Summed(month => month.Interest), Scale);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_account_still_follows_from_its_opening_balance(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            foreach (var account in results.Span(from, to).Summarize().Accounts)
            {
                account.ClosingBalance.Nominal.ShouldBeApproximately(
                    account.OpeningBalance.Nominal
                        + account.Deposits.Nominal
                        - account.Withdrawals.Nominal
                        + account.Interest.Nominal,
                    Scale);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void An_engine_result_is_the_summary_of_those_the_account_reported(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months).Append((7, 18)).Append((1, 11)))
        {
            var span = results.Span(from, to);

            foreach (var account in span.Summarize().Accounts)
            {
                var reported = span
                    .Select(result => result.Accounts[account.Account].EngineResult)
                    .OfType<PeriodResult>()
                    .ToList();

                if (reported.Count == 0)
                {
                    account.EngineResult.ShouldBeNull();
                }
                else
                {
                    account.EngineResult.ShouldBe(reported.Summarize());
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Of_works_on_a_summary(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.Of(Savings).ShouldBe(span.Select(result => result.Of(Savings)!).Summarize());
            summary.Of(Investments).ShouldBe(span.Select(result => result.Of(Investments)!).Summarize());
            summary.Of(CarLoan).ShouldBe(span.Select(result => result.Of(CarLoan)!).Summarize());
        }
    }

    [Fact]
    public void A_pension_is_summarized_over_the_years_that_end_in_the_span()
    {
        var results = Plan(4_500m, 0.02m);

        results.Span(1, 11).Summarize().Of(Pension).ShouldBeNull();
        results.Span(7, 18).Summarize().Of(Pension).ShouldBe(results[11].Of(Pension));
        results.Span(1, 36).Summarize().Of(Pension)
            .ShouldBe(new[] { results[11], results[23], results[35] }.Select(result => result.Of(Pension)!).Summarize());
    }

    [Fact]
    public void A_mortgage_is_summarized_from_its_purchase()
    {
        var results = Plan(4_500m, 0.02m);
        var bought = Plans.MonthReached(results, Purchase).ShouldNotBeNull();

        var whole = results.Summarize();

        whole.Of(Bank).ShouldBe(results.Skip(bought - 1).Select(result => result.Of(Bank)!).Summarize());
        whole.Of(Family).ShouldBe(results.Skip(bought - 1).Select(result => result.Of(Family)!).Summarize());
        whole.Of(Bank)!.PeriodNumber.ShouldBe(Months - bought + 1);
        if (bought > 1)
        {
            results.Span(1, bought - 1).Summarize().Of(Bank).ShouldBeNull();
        }
    }

    [Fact]
    public void A_mortgage_that_never_starts_has_no_summary() =>
        Plan(2_500m, 0m).Summarize().Of(Bank).ShouldBeNull();

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_milestones_are_those_reached_in_the_span_in_order(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var span = results.Span(from, to);

            span.Summarize().Milestones.ShouldBe(new ReachedMilestones(span.SelectMany(result => result.Milestones)));
        }
    }

    [Fact]
    public void A_whole_plan_reaches_the_goal_before_the_purchase() =>
        Plan(4_500m, 0m).Summarize().Milestones.ShouldBe(new ReachedMilestones([Saved, Purchase]));

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_income_tax_is_summed_over_the_years_that_end_in_the_span(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months).Append((7, 18)).Append((1, 12)).Append((13, 36)))
        {
            var span = results.Span(from, to);

            IncomeTaxShouldBeSumOf(span.Summarize().IncomeTax, span.Select(result => result.IncomeTax));
        }
    }

    [Fact]
    public void Months_without_a_year_end_have_no_income_tax()
    {
        var results = Plan(4_500m, 0.02m);

        results.Span(1, 11).Summarize().IncomeTax.ShouldBeNull();
        results.Span(13, 23).Summarize().IncomeTax.ShouldBeNull();
        results.Span(1, 12).Summarize().IncomeTax.ShouldBe(results[11].IncomeTax);
    }

    [Fact]
    public void An_untaxed_plan_has_no_income_tax_in_a_summary() =>
        new PlanCalculator(Options(4_500m, 0m) with { Taxation = null, Allocation = [new Save { Account = Savings }] })
            .CalculatePeriods(1_000m, 24)
            .Summarize()
            .IncomeTax.ShouldBeNull();

    [Fact]
    public void The_partners_income_tax_is_summed_too()
    {
        var options = Options(4_500m, 0m) with { FiscalPartner = PlanTaxes.Of(System(), income: 20_000m) };
        var results = new PlanCalculator(options).CalculatePeriods(1_000m, 36);

        var whole = results.Summarize();

        IncomeTaxShouldBeSumOf(whole.PartnerIncomeTax, results.Select(result => result.PartnerIncomeTax));
        IncomeTaxShouldBeSumOf(whole.IncomeTax, results.Select(result => result.IncomeTax));
        results.Span(1, 11).Summarize().PartnerIncomeTax.ShouldBeNull();
        whole.PartnerIncomeTax.ShouldNotBeNull().OwnIncome.Nominal.ShouldBeGreaterThan(0m);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_capital_tax_combines_over_the_years_that_end_in_the_span(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);

        foreach (var (from, to) in Summaries.SpansOf(Months).Append((7, 18)).Append((1, 12)).Append((13, 36)))
        {
            var span = results.Span(from, to);

            CapitalTaxShouldCombine(span.Summarize().CapitalTax, span.Select(result => result.CapitalTax));
        }
    }

    [Fact]
    public void Months_without_a_year_end_have_no_capital_tax()
    {
        var results = Plan(4_500m, 0.02m);

        results.Span(1, 11).Summarize().CapitalTax.ShouldBeNull();
        results.Span(13, 23).Summarize().CapitalTax.ShouldBeNull();
        results.Span(1, 12).Summarize().CapitalTax.ShouldBe(results[11].CapitalTax);
        results.Summarize().CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBeGreaterThan(0m);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Summarizing_the_years_gives_the_summary_of_the_months(decimal income, decimal inflation)
    {
        var results = Plan(income, inflation);
        var whole = results.Summarize();

        var years = results.Chunk(12).Select(year => year.Summarize()).ToList();
        var summary = years.Summarize();

        years.Count.ShouldBe(Months / 12);
        summary.ShouldMatch(whole, Scale);
        summary.Cash.ShouldMatch(whole.Cash, Scale);
        summary.Milestones.ShouldBe(whole.Milestones);
        summary.Of(Savings)!.ShouldMatch(whole.Of(Savings)!, Scale);
        summary.Of(CarLoan)!.ShouldMatch(whole.Of(CarLoan)!, Scale);
        summary.Of(Pension)!.ShouldMatch(whole.Of(Pension)!, Scale);
        for (var index = 0; index < whole.Accounts.Count; index++)
        {
            summary.Accounts[index].Account.ShouldBe(whole.Accounts[index].Account);
            summary.Accounts[index].ClosingBalance.ShouldBe(whole.Accounts[index].ClosingBalance);
            summary.Accounts[index].Deposits.ShouldBeApproximately(whole.Accounts[index].Deposits, Scale);
            summary.Accounts[index].Withdrawals.ShouldBeApproximately(whole.Accounts[index].Withdrawals, Scale);
        }

        IncomeTaxShouldBeSumOf(summary.IncomeTax, years.Select(year => year.IncomeTax));
        CapitalTaxShouldCombine(summary.CapitalTax, years.Select(year => year.CapitalTax));
    }

    [Fact]
    public void A_year_of_cash_at_1_percent_a_month_returns_the_year()
    {
        var year = new PlanCalculator(new PlanOptions { Cash = Plans.CashAtOnePercent })
            .CalculatePeriods(10_000m, 12)
            .Summarize();

        year.InterestRate.ShouldBeApproximately(Plans.OnePercentAMonth);
        year.Interest.Nominal.ShouldBeApproximately(10_000m * Plans.OnePercentAMonth);
    }

    [Fact]
    public void A_month_without_a_positive_net_worth_counts_as_no_growth()
    {
        // Cash below zero is charged interest, but a return on a debt has no rate, so every month's rate is 0.
        var year = new PlanCalculator(new PlanOptions { Cash = Plans.CashAtOnePercent })
            .CalculatePeriods(-1_000m, 12)
            .Summarize();

        year.InterestRate.ShouldBe(0m);
        year.Interest.Nominal.ShouldBeLessThan(0m);
    }

    [Fact]
    public void Rejects_months_of_plans_with_other_accounts()
    {
        var withSavings = new PlanCalculator(new PlanOptions { Accounts = [Plans.Pot("Sparen")] }).CalculatePeriods(0m, 2);
        var withInvestments =
            new PlanCalculator(new PlanOptions { Accounts = [Plans.Pot("Beleggen")] }).CalculatePeriods(0m, 2);

        Should.Throw<ArgumentException>(() => new[] { withSavings[0], withInvestments[1] }.Summarize());
    }

    [Fact]
    public void Every_scenario_and_run_is_summarized_on_its_own()
    {
        var options = Options(4_500m, 0m) with
        {
            AnnualInflationRate = Rate.Range(0m, 0.03m),
            Accounts =
            [
                Savings,
                Plans.Pot("Beleggen", Rate.Range(-0.02m, 0.1m)).Taxed(AssetClass.Investments),
                CarLoan,
                Pension,
            ],
            Allocation = [new Save { Account = Savings }],
            Milestones = [],
            Withdrawals = [Savings],
        };
        var periods = Plans.Scenarios(options, 0.2m, 0.8m, 0.5m).CalculatePeriods(1_000m, 24);

        var summary = periods.Summarize();

        summary.Minimum.ShouldBe(periods.Select(period => period.Minimum).Summarize());
        summary.Maximum.ShouldBe(periods.Select(period => period.Maximum).Summarize());
        summary.Average.ShouldBe(periods.Select(period => period.Average).Summarize());
        summary.Random.ShouldBe(periods.Select(period => period.Random).Summarize());
    }

    /// <summary>
    /// Checks that every figure of a summary's income tax is the sum of that figure over the years reported, and that a
    /// summary without any has none.
    /// </summary>
    private static void IncomeTaxShouldBeSumOf(PlanIncomeTax? summary, IEnumerable<PlanIncomeTax?> months)
    {
        var years = months.OfType<PlanIncomeTax>().ToList();
        if (years.Count == 0)
        {
            summary.ShouldBeNull();
            return;
        }

        summary.ShouldNotBeNull();
        foreach (var figure in typeof(PlanIncomeTax).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(property => property.PropertyType == typeof(Amount)))
        {
            ((Amount)figure.GetValue(summary)!).ShouldBeApproximately(
                years.Summed(year => (Amount)figure.GetValue(year)!),
                Scale,
                figure.Name);
        }
    }

    /// <summary>
    /// Checks that a summary's capital tax has the capital and debts of the first year reported, the losses carried
    /// forward of the last, and the sum of every other figure, and that a summary without any has none.
    /// </summary>
    private static void CapitalTaxShouldCombine(PlanCapitalTax? summary, IEnumerable<PlanCapitalTax?> months)
    {
        var years = months.OfType<PlanCapitalTax>().ToList();
        if (years.Count == 0)
        {
            summary.ShouldBeNull();
            return;
        }

        summary.ShouldNotBeNull();
        summary.Capital.ShouldBe(years[0].Capital);
        summary.Debts.ShouldBe(years[0].Debts);
        summary.LossesCarriedForward.ShouldBe(years[^1].LossesCarriedForward);
        summary.DebtInterest.ShouldBeApproximately(years.Summed(year => year.DebtInterest), Scale);
        summary.Return.ShouldBeApproximately(years.Summed(year => year.Return), Scale);
        summary.TaxableAmount.ShouldBeApproximately(years.Summed(year => year.TaxableAmount), Scale);
        summary.Tax.ShouldBeApproximately(years.Summed(year => year.Tax), Scale);
    }

    /// <summary>The result of cash in a period, with recognisable figures.</summary>
    private static CompoundInterestPeriodResult Cash(int periodNumber) => new(Summaries.Figures(periodNumber));

    /// <summary>
    /// An income tax of 40 % with an imputed rent of 0.35 % in every year, and a wealth tax of 1 % on the household's
    /// savings and investments together above €1,000.
    /// </summary>
    private static TaxSystem System() => PlanTaxes.WithOwnHome(0.4m, imputedRent: 0.0035m) with
    {
        Savings = [PlanTaxes.Wealth(0.01m, allowance: 1_000m)],
        Investments = [PlanTaxes.Wealth(0.01m, allowance: 1_000m)],
    };

    private static IReadOnlyList<PlanPeriodResult> Plan(decimal income, decimal inflation) =>
        new PlanCalculator(Options(income, inflation)).CalculatePeriods(1_000m, Months);

    private static PlanOptions Options(decimal income, decimal inflation) => new()
    {
        AnnualInflationRate = Rate.Fixed(inflation),
        Taxation = PlanTaxes.Of(System(), income: 54_000m),
        Cash = new CashOptions { AnnualInterestRate = Rate.Fixed(0.01m), Reserve = 1_000m },
        CashFlow = new CashFlow
        {
            Income = [new CashFlowItem { Name = "Salaris", MonthlyAmount = income }],
            Rent = new CashFlowItem { Name = "Huur", MonthlyAmount = 1_200m },
            LivingCosts = new CashFlowItem { Name = "Levensonderhoud", MonthlyAmount = 1_500m },
        },
        Accounts = [Savings, Investments, CarLoan, Pension],
        Milestones = [Saved, Purchase],
        Allocation =
        [
            new ContributeToPension
            {
                Account = Pension,
                YearlyAmount = 1_500m,
                From = Moment.At(Purchase),
                PaidFrom = [Savings],
            },
            new Save { Account = Savings, Target = 25_000m },
            new Save { Account = Investments },
        ],
        Withdrawals = [Savings, Investments],
    };
}
