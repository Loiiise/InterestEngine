namespace InterestEngine.Plan.Tests;

// Generated runs of a plan with every part: a salary that grows to a real target, rent, living costs and childcare; cash
// with a reserve; savings, investments and a loan; a repayment and two savings rules; and the savings and investments to
// refill cash. A low income runs into shortfalls and, once the pots are empty, takes cash below zero.
public class ConsistencyTests
{
    private const int Months = 48;

    private static readonly PotAccount Savings = Plans.Pot("Sparen", 0.015m, 1_000m);
    private static readonly PotAccount Investments = Plans.Pot("Beleggen", 0.06m, 3_000m);
    private static readonly PotAccount Loan = Plans.Pot("Autolening", 0.08m, -6_000m);

    public static TheoryData<decimal, decimal, decimal> Runs => Grid.Of([0m, 5_000m], [3_500m, 1_500m], [0m, 0.025m]);

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(decimal amount, decimal income, decimal inflation)
    {
        var calculator = Calculator(income, inflation);

        calculator.CalculateFinal(amount, Months).ShouldBe(calculator.CalculatePeriods(amount, Months)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(decimal amount, decimal income, decimal inflation)
    {
        var calculator = Calculator(income, inflation);
        var simulation = calculator.StartSimulation(amount);

        for (var month = 0; month < Months; month++)
        {
            simulation.Next();
        }

        simulation.PeriodsCompleted.ShouldBe(Months);
        simulation.Results.ShouldBe(calculator.CalculatePeriods(amount, Months));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_month_follows_from_the_previous_one(decimal amount, decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(amount, Months);
        var opening = amount + Savings.StartingBalance + Investments.StartingBalance + Loan.StartingBalance;

        PlanPeriodResult? previous = null;
        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            var openingIndex = previous?.PriceIndex ?? 1m;

            result.PeriodNumber.ShouldBe(index + 1);
            result.OpeningBalance.ShouldBe(previous?.ClosingBalance ?? new Amount(opening, opening));
            result.PriceIndex.ShouldBe(openingIndex * (1m + result.InflationRate));
            result.RealInterestRate.ShouldBe((1m + result.InterestRate) / (1m + result.InflationRate) - 1m);
            result.Income.Real.ShouldBe(result.Income.Nominal / openingIndex);
            result.Expenses.Real.ShouldBe(result.Expenses.Nominal / openingIndex);
            result.Adjustment.Nominal.ShouldBeApproximately(
                result.Income.Nominal - result.Expenses.Nominal,
                result.Income.Nominal);
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal,
                Math.Abs(result.OpeningBalance.Nominal) + result.Income.Nominal);
            result.TotalAdjustments.Nominal.ShouldBeApproximately(
                (previous?.TotalAdjustments.Nominal ?? 0m) + result.Adjustment.Nominal,
                result.Income.Nominal * Months);
            result.TotalInterest.Nominal.ShouldBeApproximately(
                (previous?.TotalInterest.Nominal ?? 0m) + result.Interest.Nominal,
                Math.Abs(result.OpeningBalance.Nominal) + 10_000m);
            previous = result;
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Net_worth_is_cash_plus_every_account(decimal amount, decimal income, decimal inflation)
    {
        foreach (var result in Calculator(income, inflation).CalculatePeriods(amount, Months))
        {
            var scale = Math.Abs(result.Cash.ClosingBalance.Nominal) + 20_000m;

            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.Cash.ClosingBalance.Nominal + result.Accounts.Sum(account => account.ClosingBalance.Nominal),
                scale);
            result.ClosingBalance.Real.ShouldBeApproximately(
                result.Cash.ClosingBalance.Real + result.Accounts.Sum(account => account.ClosingBalance.Real),
                scale);
            result.Interest.Nominal.ShouldBeApproximately(
                result.Cash.Interest.Nominal + result.Accounts.Sum(account => account.Interest.Nominal),
                scale);
            result.Adjustment.Nominal.ShouldBeApproximately(
                result.Cash.Adjustment.Nominal
                    + result.Accounts.Sum(account => account.Deposits.Nominal - account.Withdrawals.Nominal),
                scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_account_result_matches_its_pot(decimal amount, decimal income, decimal inflation)
    {
        foreach (var account in Calculator(income, inflation).CalculatePeriods(amount, Months)
                     .SelectMany(result => result.Accounts))
        {
            var pot = account.EngineResult.ShouldBeOfType<CompoundInterestPeriodResult>();

            account.OpeningBalance.ShouldBe(pot.OpeningBalance);
            account.Interest.ShouldBe(pot.Interest);
            account.ClosingBalance.ShouldBe(pot.ClosingBalance);
            (account.Deposits.Nominal - account.Withdrawals.Nominal).ShouldBe(pot.Adjustment.Nominal);
            account.Deposits.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            account.Withdrawals.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_plan_never_takes_a_pot_below_zero_or_repays_a_loan_beyond_it(
        decimal amount,
        decimal income,
        decimal inflation)
    {
        foreach (var result in Calculator(income, inflation).CalculatePeriods(amount, Months))
        {
            result.Accounts[Savings].ClosingBalance.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.Accounts[Investments].ClosingBalance.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.Accounts[Loan].ClosingBalance.Nominal.ShouldBeLessThanOrEqualTo(0m);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Cash_goes_below_zero_only_once_the_withdrawals_are_empty(decimal amount, decimal income, decimal inflation)
    {
        foreach (var result in Calculator(income, inflation).CalculatePeriods(amount, Months)
                     .Where(result => result.Cash.ClosingBalance.Nominal < 0m))
        {
            result.Accounts[Savings].ClosingBalance.Nominal.ShouldBe(0m);
            result.Accounts[Investments].ClosingBalance.Nominal.ShouldBe(0m);
        }
    }

    [Fact]
    public void The_calculator_can_be_reused()
    {
        var calculator = Calculator(3_500m, 0.025m);

        calculator.CalculatePeriods(5_000m, 24).ShouldBe(calculator.CalculatePeriods(5_000m, 24));
    }

    [Fact]
    public void Simulations_of_the_same_calculator_are_independent()
    {
        var calculator = Calculator(3_500m, 0.025m);
        var first = calculator.StartSimulation(5_000m);
        var second = calculator.StartSimulation(5_000m);

        first.Next();
        first.Adjust(10_000m);
        first.Next();
        var result = second.Next();

        result.ShouldBe(calculator.CalculateFinal(5_000m, 1));
        second.PeriodsCompleted.ShouldBe(1);
    }

    [Fact]
    public void Empty_inputs_calculate_as_many_months_as_a_count()
    {
        var calculator = Calculator(3_500m, 0.025m);
        PeriodInput[] inputs = [.. Enumerable.Range(0, 24).Select(_ => new PeriodInput())];

        calculator.CalculatePeriods(5_000m, inputs).ShouldBe(calculator.CalculatePeriods(5_000m, 24));
    }

    [Fact]
    public void Rejects_fewer_than_one_month() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Calculator(3_500m, 0m).CalculatePeriods(0m, 0));

    [Fact]
    public void Rejects_no_inputs() =>
        Should.Throw<ArgumentException>(() => Calculator(3_500m, 0m).CalculatePeriods(0m, Array.Empty<PeriodInput>()));

    private static PlanCalculator Calculator(decimal income, decimal inflation) => new(new PlanOptions
    {
        AnnualInflationRate = Rate.Fixed(inflation),
        Cash = new CashOptions { AnnualInterestRate = Rate.Fixed(0.01m), Reserve = 2_000m },
        CashFlow = new CashFlow
        {
            Income =
            [
                new CashFlowItem
                {
                    Name = "Salaris",
                    MonthlyAmount = income,
                    RealTarget = new RealTarget { MonthlyAmount = income * 1.3m, Years = 2 },
                },
            ],
            Rent = new CashFlowItem { Name = "Huur", MonthlyAmount = 900m, Until = Moment.Year(3) },
            LivingCosts = new CashFlowItem { Name = "Levensonderhoud", MonthlyAmount = 1_100m },
            OtherExpenses =
            [
                new CashFlowItem
                {
                    Name = "Kinderopvang",
                    MonthlyAmount = 400m,
                    From = Moment.Month(7),
                    Until = Moment.Month(30),
                },
            ],
        },
        Accounts = [Savings, Investments, Loan],
        Allocation =
        [
            new Repay { Account = Loan, MonthlyAmount = 250m },
            new Save { Account = Savings, Target = 6_000m },
            new Save { Account = Investments, Share = 0.8m, MonthlyAmount = 1_000m },
        ],
        Withdrawals = [Savings, Investments],
    });
}
