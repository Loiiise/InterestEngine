namespace InterestEngine.Loan.Tests;

// A summary of several periods of a loan: its payments and repayments are summed, its running totals come from the last
// period, and its interest rate is compounded over the whole span, so a year of a nominal 12 % loan costs 12.68 %.
public class SummaryTests
{
    /// <summary>The magnitude of the figures, for comparing them to 20 significant digits.</summary>
    private const decimal Scale = 1_000_000m;

    private const decimal Borrowed = 10_000m;

    private static readonly Dictionary<string, Rule> Rules = new()
    {
        [nameof(LoanPeriodResult.Payment)] = Rule.Sum,
        [nameof(LoanPeriodResult.Repayment)] = Rule.Sum,
        [nameof(LoanPeriodResult.TotalPayments)] = Rule.Last,
        [nameof(LoanPeriodResult.TotalRepayments)] = Rule.Last,
    };

    public static TheoryData<LoanRepaymentType, Period> Runs =>
        Grid.Of(Enum.GetValues<LoanRepaymentType>(), Enum.GetValues<Period>());

    [Fact]
    public void Combines_every_figure_by_its_rule()
    {
        var first = new LoanPeriodResult(Summaries.Figures(1));
        var second = new LoanPeriodResult(Summaries.Figures(2));
        Summaries.GiveDistinctAmounts(first, second);

        new[] { first, second }.Summarize().ShouldFollowRules(first, second, Rules);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_summed_figure_is_the_sum_of_its_periods(LoanRepaymentType repaymentType, Period period)
    {
        var results = Loan(repaymentType, period);

        foreach (var (from, to) in Summaries.SpansOf(results.Count))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.Payment.ShouldBeApproximately(span.Summed(result => result.Payment), Scale);
            summary.Repayment.ShouldBeApproximately(span.Summed(result => result.Repayment), Scale);
            summary.Interest.ShouldBeApproximately(span.Summed(result => result.Interest), Scale);
            summary.Adjustment.ShouldBeApproximately(span.Summed(result => result.Adjustment), Scale);
            summary.TotalPayments.ShouldBe(span[^1].TotalPayments);
            summary.TotalRepayments.ShouldBe(span[^1].TotalRepayments);
            summary.OpeningBalance.ShouldBe(span[0].OpeningBalance);
            summary.ClosingBalance.ShouldBe(span[^1].ClosingBalance);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void From_the_first_period_the_payments_add_up_to_the_running_totals(
        LoanRepaymentType repaymentType,
        Period period)
    {
        var results = Loan(repaymentType, period);

        for (var to = 1; to <= results.Count; to++)
        {
            var summary = results.Span(1, to).Summarize();

            summary.Payment.ShouldBeApproximately(results[to - 1].TotalPayments, Scale);
            summary.Repayment.ShouldBeApproximately(results[to - 1].TotalRepayments, Scale);
            summary.Interest.ShouldBeApproximately(results[to - 1].TotalInterest, Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_payment_is_still_the_interest_plus_the_repayment(LoanRepaymentType repaymentType, Period period)
    {
        var results = Loan(repaymentType, period);

        foreach (var (from, to) in Summaries.SpansOf(results.Count))
        {
            var summary = results.Span(from, to).Summarize();

            summary.Payment.Nominal.ShouldBeApproximately(summary.Interest.Nominal + summary.Repayment.Nominal, Scale);
            summary.ClosingBalance.Nominal.ShouldBeApproximately(
                summary.OpeningBalance.Nominal + summary.Adjustment.Nominal + summary.Interest.Nominal,
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Summarizing_the_years_gives_the_summary_of_the_periods(LoanRepaymentType repaymentType, Period period)
    {
        var results = Loan(repaymentType, period);

        results.Chunk(period.PeriodsPerYear()).Select(year => year.Summarize()).Summarize()
            .ShouldMatch(results.Summarize(), Scale);
    }

    [Fact]
    public void Over_its_whole_term_a_loan_repays_what_was_borrowed()
    {
        var term = Loans.Monthly(LoanRepaymentType.Annuity, 0.12m, termInPeriods: 60).CalculatePeriods(Borrowed, 60);

        var summary = term.Summarize();

        summary.Repayment.Nominal.ShouldBeApproximately(Borrowed, Scale);
        summary.ClosingBalance.Nominal.ShouldBe(0m);
        summary.Payment.Nominal.ShouldBeApproximately(Borrowed + term[^1].TotalInterest.Nominal, Scale);
    }

    [Fact]
    public void A_year_of_a_nominal_rate_costs_the_effective_rate()
    {
        // 12 % a year, nominal, is exactly 1 % a month: a year of it compounds to 1.01^12 - 1, about 12.68 %.
        var year = Loans.Monthly(LoanRepaymentType.InterestOnly, 0.12m, termInPeriods: 24).CalculatePeriods(Borrowed, 12)
            .Summarize();

        year.InterestRate.ShouldBe(Loans.OnePercentAMonth);
    }

    [Fact]
    public void Every_scenario_and_run_is_summarized_on_its_own()
    {
        var periods = Loans.Scenarios(Rate.Range(0.02m, 0.08m), Rate.Range(0m, 0.03m), termInPeriods: 10)
            .CalculatePeriods(Borrowed, 10);

        var summary = periods.Summarize();

        summary.Minimum.ShouldBe(periods.Select(period => period.Minimum).Summarize());
        summary.Maximum.ShouldBe(periods.Select(period => period.Maximum).Summarize());
        summary.Average.ShouldBe(periods.Select(period => period.Average).Summarize());
        summary.Random.ShouldBe(periods.Select(period => period.Random).Summarize());
    }

    /// <summary>
    /// Four years of a loan at 8 % a year with 2 % inflation and an extra repayment in the second year: a term of three
    /// years, so the last year pays nothing, or a fixed payment of about a third of the debt a year.
    /// </summary>
    private static IReadOnlyList<LoanPeriodResult> Loan(LoanRepaymentType repaymentType, Period period)
    {
        var periodsPerYear = period.PeriodsPerYear();
        var calculator = Loans.Calculator(
            repaymentType,
            0.08m,
            termInPeriods: repaymentType == LoanRepaymentType.FixedPayment ? null : 3 * periodsPerYear,
            payment: Loans.PaymentFor(repaymentType, 3_500m / periodsPerYear),
            period: period,
            annualInflationRate: 0.02m);

        return calculator.CalculatePeriods(
            Borrowed,
            [
                .. Enumerable.Range(1, 4 * periodsPerYear).Select(number => new PeriodInput
                {
                    AdjustmentAtStart = number == periodsPerYear + 1 ? -1_000m : 0m,
                }),
            ]);
    }
}
