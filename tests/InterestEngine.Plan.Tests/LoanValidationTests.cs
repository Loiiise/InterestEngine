using InterestEngine.Loan;

namespace InterestEngine.Plan.Tests;

// The loans are checked when the calculator is created: the plan checks what a loan needs in a plan, and the loan's
// engine checks the rest of its options. Every test changes one thing in a plan with savings and a loan.
public class LoanValidationTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen");
    private static readonly LoanAccount Loan = Plans.Loan("Persoonlijke lening", 12_000m);

    public static TheoryData<LoanRepaymentType> RepaymentTypes => [.. Enum.GetValues<LoanRepaymentType>()];

    public static TheoryData<decimal> ZeroOrLess => [0m, -1m];

    [Fact]
    public void Accepts_a_loan() => Should.NotThrow(() => new PlanCalculator(Full()));

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void Accepts_every_repayment_type(LoanRepaymentType repaymentType) =>
        Should.NotThrow(() => new PlanCalculator(WithLoan(Plans.Loan(
            "Lening",
            12_000m,
            repaymentType,
            payment: repaymentType == LoanRepaymentType.FixedPayment ? 500m : null))));

    [Fact]
    public void Accepts_a_fixed_payment_without_a_term() =>
        Should.NotThrow(() => new PlanCalculator(WithLoan(
            Plans.Loan("Doorlopend krediet", 12_000m, LoanRepaymentType.FixedPayment, termInPeriods: null, payment: 500m))));

    [Fact]
    public void Accepts_several_loans() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Accounts = [Savings, Loan, Plans.Loan("Autolening", 6_000m, LoanRepaymentType.Annuity, termInPeriods: 48)],
        }));

    [Fact]
    public void Rejects_a_loan_without_options() => RejectLoan<ArgumentException>(Loan with { Options = null! });

    [Fact]
    public void Rejects_a_yearly_loan() =>
        RejectLoan<ArgumentException>(Loan with { Options = Loan.Options with { Period = Period.Year } });

    [Fact]
    public void Rejects_a_loan_with_an_inflation_of_its_own() =>
        RejectLoan<ArgumentException>(Loan with
        {
            Options = Loan.Options with { AnnualInflationRate = Rate.Fixed(0.02m) },
        });

    [Theory]
    [MemberData(nameof(ZeroOrLess))]
    public void Rejects_a_principal_that_is_not_positive(decimal principal) =>
        RejectLoan<ArgumentOutOfRangeException>(Loan with { Principal = principal });

    [Fact]
    public void Rejects_a_loan_whose_engine_rejects_its_options() =>
        RejectLoan<ArgumentException>(Loan with { Options = Loan.Options with { TermInPeriods = null } });

    [Fact]
    public void Rejects_a_loan_whose_engine_rejects_its_payment() =>
        RejectLoan<ArgumentOutOfRangeException>(
            Plans.Loan("Doorlopend krediet", 12_000m, LoanRepaymentType.FixedPayment, termInPeriods: null, payment: 0m));

    [Fact]
    public void Rejects_a_loan_without_a_name() => RejectLoan<ArgumentException>(Loan with { Name = "" });

    [Fact]
    public void Rejects_a_loan_named_like_another_account() =>
        RejectLoan<ArgumentException>(Loan with { Name = Savings.Name });

    [Fact]
    public void Rejects_a_ranged_loan_rate_without_a_rate_selector() =>
        RejectLoan<ArgumentException>(Plans.Loan("Doorlopend krediet", 12_000m, Rate.Range(0.06m, 0.12m)));

    [Fact]
    public void Accepts_a_ranged_loan_rate_in_the_scenarios() =>
        Should.NotThrow(() => Plans.Scenarios(WithLoan(Plans.Loan("Doorlopend krediet", 12_000m, Rate.Range(0.06m, 0.12m)))));

    /// <summary>A plan with an income, savings and the loan.</summary>
    private static PlanOptions Full() => new() { CashFlow = Plans.Income(3_000m), Accounts = [Savings, Loan] };

    private static PlanOptions WithLoan(LoanAccount loan) => Full() with { Accounts = [Savings, loan] };

    private static void RejectLoan<TException>(LoanAccount loan)
        where TException : Exception =>
        Should.Throw<TException>(() => new PlanCalculator(WithLoan(loan)));
}
