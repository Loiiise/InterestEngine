namespace InterestEngine.Plan.Tests;

// Generated runs of a plan with every part: a salary, rent until a home is bought, and living costs; savings, investments
// and a pension; a savings goal, then the purchase of a home with two mortgages; and contributions to the pension from the
// purchase on. A high income buys the home within the first year; a low one never does and runs into shortfalls.
public class FullPlanConsistencyTests
{
    private const int Months = 60;

    /// <summary>The magnitude of the figures, for comparing them to 20 significant digits.</summary>
    private const decimal Scale = 1_000_000m;

    private static readonly PotAccount Savings = Plans.Pot("Sparen", 0.015m, 5_000m);
    private static readonly PotAccount Investments = Plans.Pot("Beleggen", 0.06m);
    private static readonly PensionAccount Pension =
        Plans.Pension("Lijfrente", 0.05m, accumulationYears: 3, payoutYears: 2, startingBalance: 2_000m);

    private static readonly MortgageAccount Bank =
        Plans.Mortgage("Bank", repaymentType: MortgageRepaymentType.Annuity, annualInterestRate: 0.042m);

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

    public static TheoryData<decimal, decimal> Runs => Grid.Of([4_500m, 2_500m], [0m, 0.02m]);

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(decimal income, decimal inflation)
    {
        var calculator = Calculator(income, inflation);

        calculator.CalculateFinal(1_000m, Months).ShouldBe(calculator.CalculatePeriods(1_000m, Months)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(decimal income, decimal inflation)
    {
        var calculator = Calculator(income, inflation);
        var simulation = calculator.StartSimulation(1_000m);

        for (var month = 0; month < Months; month++)
        {
            simulation.Next();
        }

        simulation.Results.ShouldBe(calculator.CalculatePeriods(1_000m, Months));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_month_follows_from_the_previous_one(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(1_000m, Months);
        var opening = 1_000m + Savings.StartingBalance + Investments.StartingBalance + Pension.StartingBalance;

        PlanPeriodResult? previous = null;
        foreach (var result in results)
        {
            var openingIndex = previous?.PriceIndex ?? 1m;

            result.OpeningBalance.ShouldBe(previous?.ClosingBalance ?? new Amount(opening, opening));
            result.PriceIndex.ShouldBe(openingIndex * (1m + result.InflationRate));
            result.Income.Real.ShouldBe(result.Income.Nominal / openingIndex);
            result.Expenses.Real.ShouldBe(result.Expenses.Nominal / openingIndex);
            result.Adjustment.Nominal.ShouldBeApproximately(result.Income.Nominal - result.Expenses.Nominal, Scale);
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
        foreach (var result in Calculator(income, inflation).CalculatePeriods(1_000m, Months))
        {
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.Cash.ClosingBalance.Nominal
                    + result.Accounts.Sum(account => account.ClosingBalance.Nominal)
                    + result.HomeValue.Nominal,
                Scale);
            result.ClosingBalance.Real.ShouldBeApproximately(
                result.Cash.ClosingBalance.Real
                    + result.Accounts.Sum(account => account.ClosingBalance.Real)
                    + result.HomeValue.Real,
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_account_follows_from_its_previous_month(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(1_000m, Months);

        for (var index = 0; index < results.Count; index++)
        {
            foreach (var account in results[index].Accounts)
            {
                var opening = index > 0 ? results[index - 1].Accounts[account.Account].ClosingBalance : StartOf(account.Account);

                account.OpeningBalance.ShouldBe(opening);
                account.Deposits.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
                account.Withdrawals.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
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
    public void Every_engine_result_matches_its_account(decimal income, decimal inflation)
    {
        foreach (var result in Calculator(income, inflation).CalculatePeriods(1_000m, Months))
        {
            foreach (var account in result.Accounts)
            {
                switch (account.EngineResult)
                {
                    case MortgagePeriodResult mortgage:
                        account.ClosingBalance.Nominal.ShouldBe(-mortgage.ClosingBalance.Nominal);
                        account.Deposits.Nominal.ShouldBe(mortgage.Payment.Nominal);
                        break;
                    case PensionPeriodResult pension:
                        (result.PeriodNumber % 12).ShouldBe(0);
                        account.ClosingBalance.Nominal.ShouldBe(pension.ClosingBalance.Nominal);
                        break;
                    case CompoundInterestPeriodResult pot:
                        account.ClosingBalance.ShouldBe(pot.ClosingBalance);
                        break;
                    case null:
                        (account.Account is MortgageAccount || account.Account is PensionAccount).ShouldBeTrue();
                        break;
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_home_counts_from_its_purchase_on(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(1_000m, Months);
        var bought = Plans.MonthReached(results, Purchase);

        foreach (var result in results)
        {
            if (bought is { } month && result.PeriodNumber >= month)
            {
                result.HomeValue.Nominal.ShouldBeGreaterThan(0m);
                result.Of(Bank).ShouldNotBeNull();
            }
            else
            {
                result.HomeValue.Nominal.ShouldBe(0m);
                result.Of(Bank).ShouldBeNull();
            }
        }

        results.Sum(result => result.Milestones.Count(milestone => milestone == Purchase)).ShouldBeLessThanOrEqualTo(1);
    }

    [Fact]
    public void A_high_income_buys_the_home_and_a_low_one_never_does()
    {
        Plans.MonthReached(Calculator(4_500m, 0m).CalculatePeriods(1_000m, Months), Purchase).ShouldNotBeNull();
        Plans.MonthReached(Calculator(2_500m, 0m).CalculatePeriods(1_000m, Months), Purchase).ShouldBeNull();
    }

    [Fact]
    public void The_calculator_can_be_reused()
    {
        var calculator = Calculator(4_500m, 0.02m);

        calculator.CalculatePeriods(1_000m, Months).ShouldBe(calculator.CalculatePeriods(1_000m, Months));
    }

    /// <summary>What an account adds to net worth at the start of the plan.</summary>
    private static Amount StartOf(PlanAccount account) => account switch
    {
        PotAccount pot => new Amount(pot.StartingBalance, pot.StartingBalance),
        PensionAccount pension => new Amount(pension.StartingBalance, pension.StartingBalance),
        _ => default,
    };

    private static PlanCalculator Calculator(decimal income, decimal inflation) => new(new PlanOptions
    {
        AnnualInflationRate = Rate.Fixed(inflation),
        Cash = new CashOptions { AnnualInterestRate = Rate.Fixed(0.01m), Reserve = 1_000m },
        CashFlow = new CashFlow
        {
            Income = [new CashFlowItem { Name = "Salaris", MonthlyAmount = income }],
            Rent = new CashFlowItem { Name = "Huur", MonthlyAmount = 1_200m },
            LivingCosts = new CashFlowItem { Name = "Levensonderhoud", MonthlyAmount = 1_500m },
        },
        Accounts = [Savings, Investments, Pension],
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
    });
}
