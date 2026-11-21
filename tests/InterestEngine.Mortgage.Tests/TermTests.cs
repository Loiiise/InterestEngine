namespace InterestEngine.Mortgage.Tests;

// What every repayment type has in common: interest on the debt, the end of the term, and the months after it.
public class TermTests
{
    public static TheoryData<MortgageRepaymentType> RepaymentTypes => [.. Enum.GetValues<MortgageRepaymentType>()];

    public static TheoryData<MortgageRepaymentType, decimal> Repayments => Grid.Of(
        Enum.GetValues<MortgageRepaymentType>(),
        [0m, 0.012m, 0.12m]);

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void The_first_month_charges_interest_on_the_amount_borrowed(MortgageRepaymentType repaymentType)
    {
        var result = Mortgages.Calculator(repaymentType, 0.12m).CalculateFinal(250_000m, 1);

        result.OpeningBalance.ShouldBe(new Amount(250_000m, 250_000m));
        result.InterestRate.ShouldBe(0.01m);
        result.Interest.Nominal.ShouldBe(2_500m);
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void A_term_of_one_month_repays_everything_with_a_month_of_interest(MortgageRepaymentType repaymentType)
    {
        var result = Mortgages.Calculator(repaymentType, 0.12m, termInMonths: 1).CalculateFinal(1_000m, 1);

        result.Payment.Nominal.ShouldBe(1_010m);
        result.Repayment.Nominal.ShouldBe(1_000m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Theory]
    [MemberData(nameof(Repayments))]
    public void Every_repayment_type_repays_the_amount_borrowed_in_its_term(
        MortgageRepaymentType repaymentType,
        decimal annualRate)
    {
        var results = Mortgages.Calculator(repaymentType, annualRate, termInMonths: 120)
            .CalculatePeriods(150_000m, 120);

        results.Take(119).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt > 0m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
        results[^1].TotalRepayments.Nominal.ShouldBeApproximately(150_000m);
        results[^1].TotalPayments.Nominal.ShouldBeApproximately(150_000m + results[^1].TotalInterest.Nominal);
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void Months_after_the_term_owe_and_pay_nothing(MortgageRepaymentType repaymentType)
    {
        var results = Mortgages.Calculator(repaymentType, 0.12m, termInMonths: 12).CalculatePeriods(1_200m, 24);

        foreach (var result in results.Skip(12))
        {
            result.Payment.ShouldBe(new Amount(0m, 0m));
            result.Repayment.ShouldBe(new Amount(0m, 0m));
            result.Interest.ShouldBe(new Amount(0m, 0m));
            result.ClosingBalance.ShouldBe(new Amount(0m, 0m));
        }

        results[^1].TotalPayments.ShouldBe(results[11].TotalPayments);
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void Part_of_the_term_leaves_the_rest_of_the_amount_borrowed_owed(MortgageRepaymentType repaymentType)
    {
        var result = Mortgages.Calculator(repaymentType, 0.12m).CalculateFinal(300_000m, 120);

        result.ClosingBalance.Nominal.ShouldBeGreaterThan(0m);
        (result.TotalRepayments.Nominal + result.ClosingBalance.Nominal).ShouldBeApproximately(300_000m);
    }
}
