using InterestEngine.Loan;

namespace InterestEngine.Plan.Tests;

// A loan with a term pays at the end of every month, like a mortgage, and the plan sets that payment aside before any
// Save. A linear loan of 12,000 over 12 months at 12 % a year (1 % a month) pays 1,120 in its first month: 1,000 off and
// 120 interest.
public class LoanTests
{
    private static readonly LoanAccount Linear = Plans.Loan("Persoonlijke lening", 12_000m);

    public static TheoryData<LoanRepaymentType> RepaymentTypes => [.. Enum.GetValues<LoanRepaymentType>()];

    [Fact]
    public void In_the_plan_a_loan_is_a_debt()
    {
        var account = Run(Options(2_000m))[0].Accounts[Linear];

        account.OpeningBalance.ShouldBe(new Amount(-12_000m, -12_000m));
        account.Deposits.ShouldBe(new Amount(1_120m, 1_120m));
        account.Withdrawals.ShouldBe(default(Amount));
        account.Interest.ShouldBe(new Amount(-120m, -120m));
        account.ClosingBalance.ShouldBe(new Amount(-11_000m, -11_000m));
        account.Tax.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_payment_is_paid_from_cash_at_the_end_of_the_month()
    {
        var result = Run(Options(2_000m) with { Cash = Plans.CashAtOnePercent })[0];

        result.Cash.Interest.Nominal.ShouldBe(20m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(900m);
    }

    [Fact]
    public void The_payment_is_set_aside_before_any_Save()
    {
        var savings = Plans.Pot("Sparen");
        var options = Options(2_000m) with { Accounts = [savings, Linear], Allocation = [new Save { Account = savings }] };

        var result = Run(options)[0];

        result.Accounts[savings].Deposits.Nominal.ShouldBe(880m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_payment_cash_cannot_pay_comes_from_the_withdrawals()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 5_000m);
        var options = Options(0m) with { Accounts = [savings, Linear], Withdrawals = [savings] };

        var result = Run(options)[0];

        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(1_120m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_payment_nothing_covers_takes_cash_below_zero() =>
        Run(Options(0m))[0].Cash.ClosingBalance.Nominal.ShouldBe(-1_120m);

    [Fact]
    public void A_payment_is_no_spending()
    {
        var result = Run(Options(2_000m))[0];

        result.Expenses.Nominal.ShouldBe(0m);
        result.Adjustment.Nominal.ShouldBe(2_000m);
    }

    [Fact]
    public void Net_worth_counts_the_loan_below_zero()
    {
        var result = new PlanCalculator(new PlanOptions { Accounts = [Linear] }).CalculateFinal(15_000m, 1);

        result.OpeningBalance.Nominal.ShouldBe(3_000m);
        result.Interest.Nominal.ShouldBe(-120m);
        result.Adjustment.Nominal.ShouldBe(0m);
        result.ClosingBalance.Nominal.ShouldBe(2_880m);
    }

    [Fact]
    public void The_loan_runs_as_the_loan_calculator_runs_it()
    {
        var options = Options(2_000m) with { AnnualInflationRate = Rate.Fixed(0.02m) };

        var actual = Run(options, months: 14).Select(result => result.Of(Linear).ShouldNotBeNull()).ToList();

        actual.ShouldBe(new LoanCalculator(Linear.Options with { AnnualInflationRate = Rate.Fixed(0.02m) })
            .CalculatePeriods(12_000m, 14));
    }

    [Fact]
    public void A_loan_that_is_paid_off_stays_at_zero()
    {
        var results = Run(Options(2_000m), months: 14);

        results[11].Accounts[Linear].ClosingBalance.Nominal.ShouldBe(0m);
        results[12].Accounts[Linear].Deposits.Nominal.ShouldBe(0m);
        results[13].Accounts[Linear].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_fixed_payment_is_paid_until_the_loan_is_paid_off()
    {
        var revolving = Plans.Loan("Doorlopend krediet", 1_000m, LoanRepaymentType.FixedPayment, 0m, termInPeriods: null, payment: 300m);

        var results = new PlanCalculator(new PlanOptions { CashFlow = Plans.Income(1_000m), Accounts = [revolving] })
            .CalculatePeriods(0m, 5);

        results.Select(result => result.Accounts[revolving].Deposits.Nominal).ShouldBe([300m, 300m, 300m, 100m, 0m]);
        results.Select(result => result.Accounts[revolving].ClosingBalance.Nominal).ShouldBe([-700m, -400m, -100m, 0m, 0m]);
    }

    [Fact]
    public void Every_loan_pays_its_own_payment()
    {
        var car = Plans.Loan("Autolening", 6_000m, LoanRepaymentType.Annuity, 0m, termInPeriods: 6);
        var options = Options(3_000m) with { Accounts = [Linear, car] };

        var result = Run(options)[0];

        result.Accounts[Linear].Deposits.Nominal.ShouldBe(1_120m);
        result.Accounts[car].Deposits.Nominal.ShouldBe(1_000m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(880m);
    }

    [Fact]
    public void The_accounts_list_a_loan_in_its_place_with_the_mortgages_after_them()
    {
        var savings = Plans.Pot("Sparen");
        var investments = Plans.Pot("Beleggen");
        var mortgage = Plans.Mortgage("Hypotheek", 10_000m);
        var options = Options(2_000m) with
        {
            Accounts = [savings, Linear, investments],
            Homes = [Plans.Home("Huis", 20_000m, mortgage)],
        };

        var result = Run(options)[0];

        result.Accounts.Select(account => account.Account).ShouldBe([savings, Linear, investments, mortgage]);
    }

    [Fact]
    public void A_loan_shares_the_inflation_of_the_plan() =>
        Run(Options(2_000m) with { AnnualInflationRate = Plans.InflationOfOnePercent })[0]
            .Of(Linear).ShouldNotBeNull().InflationRate.ShouldBe(0.01m);

    [Fact]
    public void The_rate_is_placed_at_the_position_of_every_scenario()
    {
        // 2.4 % to 7.2 % a year, nominal: 0.2 % to 0.6 % a month.
        var variable = Plans.Loan("Doorlopend krediet", 12_000m, Rate.Range(0.024m, 0.072m));

        var result = Plans.Scenarios(new PlanOptions { Accounts = [variable] }).CalculateFinal(0m, 1);

        result.Minimum.Of(variable).ShouldNotBeNull().InterestRate.ShouldBe(0.002m);
        result.Maximum.Of(variable).ShouldNotBeNull().InterestRate.ShouldBe(0.006m);
        result.Average.Of(variable).ShouldNotBeNull().InterestRate.ShouldBe(0.004m);
        result.Random.Of(variable).ShouldNotBeNull().InterestRate.ShouldBe(0.003m);
    }

    [Fact]
    public void A_loan_is_untaxed()
    {
        var options = Options(2_000m) with { Taxation = PlanTaxes.Of(PlanTaxes.Flat(0.4m)) };

        var result = Run(options, months: 12)[11];

        result.Accounts[Linear].Tax.ShouldBe(default(Amount));
        result.IncomeTaxOf().DeductibleInterest.ShouldBe(default(Amount));
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void Every_month_adds_up(LoanRepaymentType repaymentType)
    {
        var loan = Plans.Loan(
            "Lening",
            12_000m,
            repaymentType,
            termInPeriods: 12,
            payment: repaymentType == LoanRepaymentType.FixedPayment ? 1_500m : null);
        var savings = Plans.Pot("Sparen", 0.02m);
        var options = Options(2_000m) with
        {
            AnnualInflationRate = Rate.Fixed(0.03m),
            Accounts = [savings, loan],
            Allocation = [new Save { Account = savings }],
            Withdrawals = [savings],
        };

        foreach (var result in Run(options, months: 18))
        {
            var account = result.Accounts[loan];
            (account.OpeningBalance.Nominal + account.Deposits.Nominal - account.Withdrawals.Nominal
                    + account.Interest.Nominal - account.Tax.Nominal)
                .ShouldBeApproximately(account.ClosingBalance.Nominal, 12_000m);
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal,
                20_000m);
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.Cash.ClosingBalance.Nominal + result.Accounts.Sum(each => each.ClosingBalance.Nominal),
                20_000m);
            result.Adjustment.Nominal.ShouldBeApproximately(result.Income.Nominal - result.Expenses.Nominal, 20_000m);
        }
    }

    /// <summary>A plan with an income and the linear loan.</summary>
    private static PlanOptions Options(decimal income) => new() { CashFlow = Plans.Income(income), Accounts = [Linear] };

    private static IReadOnlyList<PlanPeriodResult> Run(PlanOptions options, int months = 1) =>
        new PlanCalculator(options).CalculatePeriods(0m, months);
}
