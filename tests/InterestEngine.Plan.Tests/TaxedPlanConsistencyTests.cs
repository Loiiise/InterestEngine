namespace InterestEngine.Plan.Tests;

// Generated runs of a taxed plan with every part, under the Dutch taxes from 2026: a gross salary that comes in net, rent
// until a home is bought, and living costs; taxed cash, savings and investments, and a pension; a savings goal, then the
// purchase of a home with two mortgages; and from the purchase on, contributions to the pension of the most that can be
// deducted. Six years cross the change of box 3 in 2029, and the pension pays out in the last two. A high income buys the
// home within the first year; a low one later.
public class TaxedPlanConsistencyTests
{
    private const int Months = 72;

    /// <summary>The magnitude of the figures, for comparing them to 20 significant digits.</summary>
    private const decimal Scale = 1_000_000m;

    private const decimal StartingAmount = 1_000m;

    private static readonly PotAccount Savings = Plans.Pot("Sparen", 0.015m, 30_000m).Taxed(AssetClass.Savings);
    private static readonly PotAccount Investments = Plans.Pot("Beleggen", 0.06m, 20_000m).Taxed(AssetClass.Investments);
    private static readonly PensionAccount Pension =
        Plans.Pension("Lijfrente", 0.05m, accumulationYears: 4, payoutYears: 2, startingBalance: 2_000m);

    private static readonly MortgageAccount Bank =
        Plans.Mortgage("Bank", repaymentType: MortgageRepaymentType.Annuity, annualInterestRate: 0.042m);

    private static readonly MortgageAccount Family =
        Plans.Mortgage("Familie", 10_000m, MortgageRepaymentType.Linear, 0.02m, termInMonths: 120);

    private static readonly Goal Saved = new() { Name = "Spaardoel", Accounts = [Savings], Amount = 40_000m };

    private static readonly HomePurchase Purchase = new()
    {
        Name = "Huis gekocht",
        Home = new Home { Name = "Huis", Value = 300_000m, YearlyCostShare = 0.01m, Mortgages = [Bank, Family] },
        DownPaymentShare = 0.05m,
        CostsShare = 0.04m,
        PaidFrom = [Savings, Investments],
        NotBefore = Moment.At(Saved),
    };

    private static readonly PotAccount[] Pots = [Savings, Investments];

    public static TheoryData<decimal, decimal> Runs => Grid.Of([90_000m, 40_000m], [0m, 0.02m]);

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(decimal income, decimal inflation)
    {
        var calculator = Calculator(income, inflation);

        calculator.CalculateFinal(StartingAmount, Months).ShouldBe(calculator.CalculatePeriods(StartingAmount, Months)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(decimal income, decimal inflation)
    {
        var calculator = Calculator(income, inflation);
        var simulation = calculator.StartSimulation(StartingAmount);

        for (var month = 0; month < Months; month++)
        {
            simulation.Next();
        }

        simulation.Results.ShouldBe(calculator.CalculatePeriods(StartingAmount, Months));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_month_follows_from_the_previous_one_after_its_taxes(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);
        var opening = StartingAmount + Savings.StartingBalance + Investments.StartingBalance + Pension.StartingBalance;

        PlanPeriodResult? previous = null;
        foreach (var result in results)
        {
            result.OpeningBalance.ShouldBe(previous?.ClosingBalance ?? new Amount(opening, opening));
            result.Adjustment.Nominal.ShouldBeApproximately(
                result.Income.Nominal - result.Expenses.Nominal - result.Taxes.Nominal,
                Scale);
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal,
                Scale);
            previous = result;
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Net_worth_is_cash_plus_every_account_plus_the_homes(decimal income, decimal inflation)
    {
        foreach (var result in Calculator(income, inflation).CalculatePeriods(StartingAmount, Months))
        {
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.Cash.ClosingBalance.Nominal
                    + result.Accounts.Sum(account => account.ClosingBalance.Nominal)
                    + result.HomeValue.Nominal,
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_account_follows_from_its_previous_month(decimal income, decimal inflation)
    {
        foreach (var result in Calculator(income, inflation).CalculatePeriods(StartingAmount, Months))
        {
            foreach (var account in result.Accounts)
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
    public void Taxes_are_paid_at_the_end_of_a_year_only(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);

        for (var month = 1; month <= Months; month++)
        {
            var result = results[month - 1];
            if (month % 12 != 0)
            {
                result.Taxes.ShouldBe(default(Amount), $"month {month}");
                result.IncomeTax.ShouldBeNull($"month {month}");
                result.CapitalTax.ShouldBeNull($"month {month}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_taxes_of_a_year_are_its_settlement_and_the_taxes_on_capital(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);

        for (var month = 12; month <= Months; month += 12)
        {
            var result = results[month - 1];
            var tax = result.IncomeTaxOf();

            tax.Settlement.Nominal.ShouldBeApproximately(tax.Tax.Nominal - tax.TaxOnOwnIncome.Nominal, Scale);
            result.Taxes.Nominal.ShouldBeApproximately(
                tax.Settlement.Nominal
                    + result.CapitalTax.ShouldNotBeNull().Tax.Nominal
                    + Pots.Sum(pot => result.Of(pot).ShouldNotBeNull().Tax.Nominal),
                Scale);
            result.Taxes.Real.ShouldBeApproximately(result.Taxes.Nominal / result.PriceIndex, Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Under_the_dutch_taxes_box_3_counts_the_pots_and_cash_together_and_no_pot_pays_itself(
        decimal income,
        decimal inflation)
    {
        // Box 3 taxes savings and investments on what they hold, a deemed return and then the actual return, never on
        // realized gains, so the pots' engines pay nothing. The own home and its mortgages aren't part of box 3.
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);

        foreach (var result in results)
        {
            foreach (var pot in Pots)
            {
                result.Of(pot).ShouldNotBeNull().Tax.ShouldBe(default(Amount));
            }
        }

        for (var month = 12; month <= Months; month += 12)
        {
            var before = month > 12 ? results[month - 13] : null;
            var capital = (before?.Cash.ClosingBalance.Nominal ?? StartingAmount)
                + Pots.Sum(pot => before?.Accounts[pot].ClosingBalance.Nominal ?? pot.StartingBalance);
            var yearReturn = results.Skip(month - 12).Take(12).Sum(result =>
                result.Cash.Interest.Nominal + Pots.Sum(pot => result.Accounts[pot].Interest.Nominal));
            var tax = results[month - 1].CapitalTax.ShouldNotBeNull();

            tax.Capital.Nominal.ShouldBeApproximately(capital, Scale);
            tax.Return.Nominal.ShouldBeApproximately(yearReturn, Scale);
            tax.Debts.ShouldBe(default(Amount));
            tax.DebtInterest.ShouldBe(default(Amount));
            tax.Tax.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_net_income_is_a_twelfth_of_the_own_income_after_its_income_tax(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);

        for (var month = 1; month <= Months; month++)
        {
            var tax = results[((month - 1) / 12 * 12) + 11].IncomeTaxOf();
            results[month - 1].Income.Nominal.ShouldBeApproximately(
                (tax.OwnIncome.Nominal - tax.TaxOnOwnIncome.Nominal) / 12m,
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_home_counts_in_the_income_tax_from_the_year_it_is_bought(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);
        var bought = Plans.MonthReached(results, Purchase).ShouldNotBeNull();

        for (var month = 12; month <= Months; month += 12)
        {
            var tax = results[month - 1].IncomeTaxOf();
            var owned = bought <= month;

            (tax.ImputedRent.Nominal > 0m).ShouldBe(owned, $"month {month}");
            (tax.DeductibleInterest.Nominal > 0m).ShouldBe(owned, $"month {month}");
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Contributions_are_deducted_from_the_purchase_on_and_payouts_taxed_in_the_payout_years(
        decimal income,
        decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);
        var bought = Plans.MonthReached(results, Purchase).ShouldNotBeNull();
        var accumulationMonths = 12 * Pension.Options.AccumulationYears;

        for (var month = 12; month <= Months; month += 12)
        {
            var tax = results[month - 1].IncomeTaxOf();
            if (month - 11 < bought || month > accumulationMonths)
            {
                tax.DeductedContributions.ShouldBe(default(Amount), $"month {month}");
            }

            // Every contribution is deducted in full, so all of a payout is taxed.
            (tax.TaxablePayouts.Nominal > 0m).ShouldBe(month > accumulationMonths, $"month {month}");
        }
    }

    [Fact]
    public void Every_scenario_of_a_taxed_plan_follows_from_the_previous_month_after_its_taxes()
    {
        var investments = Plans.Pot("Beleggen", Rate.Range(-0.02m, 0.1m), 80_000m).Taxed(AssetClass.Investments);
        var options = new PlanOptions
        {
            AnnualInflationRate = Rate.Range(0.01m, 0.03m),
            Taxation = new Taxation
            {
                System = TaxSystemPresets.For(Country.Netherlands, 2026),
                StartYear = 2026,
                Income = [new Income { Amount = 60_000m }],
            },
            CashFlow = new CashFlow
            {
                NetIncomeFromTaxation = true,
                LivingCosts = Plans.Item("Levensonderhoud", 2_000m, Indexation.Inflation),
            },
            Accounts = [investments, Pension],
            Allocation =
            [
                new ContributeToPension { Account = Pension, PaidFrom = [investments] },
                new Save { Account = investments },
            ],
            Withdrawals = [investments],
        };

        foreach (var month in Plans.Scenarios(options).CalculatePeriods(StartingAmount, 36))
        {
            foreach (var result in new[] { month.Minimum, month.Maximum, month.Average, month.Random })
            {
                result.Adjustment.Nominal.ShouldBeApproximately(
                    result.Income.Nominal - result.Expenses.Nominal - result.Taxes.Nominal,
                    Scale);
                result.ClosingBalance.Nominal.ShouldBeApproximately(
                    result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal,
                    Scale);
            }
        }
    }

    /// <summary>The plan for a gross income and a fixed inflation.</summary>
    private static PlanOptions Options(decimal income, decimal inflation) => new()
    {
        AnnualInflationRate = Rate.Fixed(inflation),
        Taxation = new Taxation
        {
            System = TaxSystemPresets.For(Country.Netherlands, 2026),
            StartYear = 2026,
            Income = [new Income { Amount = income }],
            PensionAccrual = 500m,
        },
        Cash = new CashOptions { Reserve = 2_000m, AssetClass = AssetClass.Savings },
        CashFlow = new CashFlow
        {
            NetIncomeFromTaxation = true,
            Rent = Plans.Item("Huur", 1_200m, Indexation.Inflation),
            LivingCosts = Plans.Item("Levensonderhoud", 1_000m, Indexation.Inflation),
        },
        Accounts = [Savings, Investments, Pension],
        Milestones = [Saved, Purchase],
        Allocation =
        [
            new Save { Account = Savings, Until = Moment.At(Purchase) },
            new ContributeToPension { Account = Pension, From = Moment.At(Purchase), PaidFrom = [Investments] },
            new Save { Account = Investments, From = Moment.At(Purchase) },
        ],
        Withdrawals = [Savings, Investments],
    };

    private static PlanCalculator Calculator(decimal income, decimal inflation) => new(Options(income, inflation));
}
