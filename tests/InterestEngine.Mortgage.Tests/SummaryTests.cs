using InterestEngine.Loan;

namespace InterestEngine.Mortgage.Tests;

// A summary of several months of a mortgage: its payments, deductible interest and tax figures are summed, its running
// totals, home value and equity come from the last month, every loan part is summarized as a loan, and its interest rate
// is compounded over the whole span, not per year. The generated runs are taxed under the Dutch rules from 2026.
public class SummaryTests
{
    /// <summary>The magnitude of the figures, for comparing them to 20 significant digits.</summary>
    private const decimal Scale = 1_000_000m;

    private const decimal Borrowed = 250_000m;

    private const int Months = 120;

    private static readonly Dictionary<string, Rule> Rules = new()
    {
        [nameof(MortgagePeriodResult.Payment)] = Rule.Sum,
        [nameof(MortgagePeriodResult.Repayment)] = Rule.Sum,
        [nameof(MortgagePeriodResult.TotalPayments)] = Rule.Last,
        [nameof(MortgagePeriodResult.TotalRepayments)] = Rule.Last,
        [nameof(MortgagePeriodResult.HomeValue)] = Rule.Last,
        [nameof(MortgagePeriodResult.Equity)] = Rule.Last,
        [nameof(MortgagePeriodResult.DeductibleInterest)] = Rule.Sum,
        [nameof(MortgagePeriodResult.ImputedRent)] = Rule.Sum,
        [nameof(MortgagePeriodResult.ExcessImputedRentDeduction)] = Rule.Sum,
        [nameof(MortgagePeriodResult.TaxBenefit)] = Rule.Sum,
        [nameof(MortgagePeriodResult.NetPayment)] = Rule.Sum,
        [nameof(MortgagePeriodResult.TotalTaxBenefit)] = Rule.Last,
        [nameof(MortgagePeriodResult.TotalNetPayments)] = Rule.Last,
    };

    public static TheoryData<MortgageRepaymentType, bool> Runs =>
        Grid.Of(Enum.GetValues<MortgageRepaymentType>(), [false, true]);

    [Fact]
    public void Combines_every_figure_by_its_rule()
    {
        var first = new MortgagePeriodResult(Summaries.Figures(1), Parts(new LoanPeriodResult(Summaries.Figures(1))));
        var second = new MortgagePeriodResult(Summaries.Figures(2), Parts(new LoanPeriodResult(Summaries.Figures(2))));
        Summaries.GiveDistinctAmounts(first, second);

        new[] { first, second }.Summarize().ShouldFollowRules(first, second, Rules);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_summed_figure_is_the_sum_of_its_months(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var results = Mortgage(repaymentType, withAdditionalPart);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.Payment.ShouldBeApproximately(span.Summed(result => result.Payment), Scale);
            summary.Repayment.ShouldBeApproximately(span.Summed(result => result.Repayment), Scale);
            summary.DeductibleInterest.ShouldBeApproximately(span.Summed(result => result.DeductibleInterest), Scale);
            summary.ImputedRent.ShouldBeApproximately(span.Summed(result => result.ImputedRent), Scale);
            summary.ExcessImputedRentDeduction.ShouldBeApproximately(
                span.Summed(result => result.ExcessImputedRentDeduction),
                Scale);
            summary.TaxBenefit.ShouldBeApproximately(span.Summed(result => result.TaxBenefit), Scale);
            summary.NetPayment.ShouldBeApproximately(span.Summed(result => result.NetPayment), Scale);
            summary.Interest.ShouldBeApproximately(span.Summed(result => result.Interest), Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Figures_of_a_moment_come_from_the_last_month(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var results = Mortgage(repaymentType, withAdditionalPart);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.OpeningBalance.ShouldBe(span[0].OpeningBalance);
            summary.ClosingBalance.ShouldBe(span[^1].ClosingBalance);
            summary.HomeValue.ShouldBe(span[^1].HomeValue);
            summary.Equity.ShouldBe(span[^1].Equity);
            summary.TotalPayments.ShouldBe(span[^1].TotalPayments);
            summary.TotalRepayments.ShouldBe(span[^1].TotalRepayments);
            summary.TotalTaxBenefit.ShouldBe(span[^1].TotalTaxBenefit);
            summary.TotalNetPayments.ShouldBe(span[^1].TotalNetPayments);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void From_the_first_month_the_money_adds_up_to_the_running_totals(
        MortgageRepaymentType repaymentType,
        bool withAdditionalPart)
    {
        var results = Mortgage(repaymentType, withAdditionalPart);

        foreach (var to in new[] { 1, 11, 12, 13, 60, Months })
        {
            var summary = results.Span(1, to).Summarize();
            var last = results[to - 1];

            summary.Payment.ShouldBeApproximately(last.TotalPayments, Scale);
            summary.Repayment.ShouldBeApproximately(last.TotalRepayments, Scale);
            summary.TaxBenefit.ShouldBeApproximately(last.TotalTaxBenefit, Scale);
            summary.NetPayment.ShouldBeApproximately(last.TotalNetPayments, Scale);
            summary.Interest.ShouldBeApproximately(last.TotalInterest, Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_loan_part_is_summarized_as_a_loan(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var results = Mortgage(repaymentType, withAdditionalPart);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var span = results.Span(from, to);
            var summary = span.Summarize();

            summary.Parts.Count.ShouldBe(withAdditionalPart ? 2 : 1);
            for (var part = 0; part < summary.Parts.Count; part++)
            {
                summary.Parts[part].ShouldBe(span.Select(result => result.Parts[part]).Summarize());
            }
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_payment_is_still_the_payments_of_the_parts(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var results = Mortgage(repaymentType, withAdditionalPart);

        foreach (var (from, to) in Summaries.SpansOf(Months))
        {
            var summary = results.Span(from, to).Summarize();

            summary.Payment.Nominal.ShouldBeApproximately(summary.Parts.Sum(part => part.Payment.Nominal), Scale);
            summary.Interest.Nominal.ShouldBeApproximately(summary.Parts.Sum(part => part.Interest.Nominal), Scale);
            summary.NetPayment.Nominal.ShouldBeApproximately(
                summary.Payment.Nominal - summary.TaxBenefit.Nominal,
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Summarizing_the_years_gives_the_summary_of_the_months(
        MortgageRepaymentType repaymentType,
        bool withAdditionalPart)
    {
        var results = Mortgage(repaymentType, withAdditionalPart);
        var whole = results.Summarize();

        var years = results.Chunk(12).Select(year => year.Summarize()).ToList();
        var summary = years.Summarize();

        years.Count.ShouldBe(Months / 12);
        summary.ShouldMatch(whole, Scale);
        for (var part = 0; part < whole.Parts.Count; part++)
        {
            summary.Parts[part].ShouldMatch(whole.Parts[part], Scale);
        }
    }

    [Fact]
    public void A_year_has_the_tax_figures_of_its_settlement()
    {
        var results = Mortgage(MortgageRepaymentType.Annuity, withAdditionalPart: true);

        var secondYear = results.Span(13, 24).Summarize();

        secondYear.TaxBenefit.ShouldBe(results[23].TaxBenefit);
        secondYear.ImputedRent.ShouldBe(results[23].ImputedRent);
        secondYear.TaxBenefit.Nominal.ShouldNotBe(0m);
    }

    [Fact]
    public void Months_before_a_year_end_have_no_tax_figures()
    {
        var summary = Mortgage(MortgageRepaymentType.Annuity, withAdditionalPart: false).Span(1, 11).Summarize();

        summary.TaxBenefit.ShouldBe(default(Amount));
        summary.ImputedRent.ShouldBe(default(Amount));
        summary.DeductibleInterest.Nominal.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public void A_year_of_a_nominal_rate_costs_the_effective_rate()
    {
        // 12 % a year, nominal, is exactly 1 % a month on every part.
        var year = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, 0.12m).CalculatePeriods(Borrowed, 12).Summarize();

        year.InterestRate.ShouldBe(Mortgages.OnePercentAMonth);
    }

    [Fact]
    public void Rejects_months_of_mortgages_with_different_parts()
    {
        var onePart = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.04m).CalculatePeriods(Borrowed, 2);
        var twoParts = Mortgages.Calculator(
                MortgageRepaymentType.Annuity,
                0.04m,
                additionalParts: [Mortgages.Part(50_000m, MortgageRepaymentType.InterestOnly, 0.05m)])
            .CalculatePeriods(Borrowed, 2);

        Should.Throw<ArgumentException>(() => new[] { onePart[0], twoParts[1] }.Summarize());
    }

    [Fact]
    public void Every_scenario_and_run_is_summarized_on_its_own()
    {
        var options = Options(MortgageRepaymentType.Annuity, withAdditionalPart: true) with
        {
            FollowUpAnnualInterestRate = Rate.Range(0.02m, 0.06m),
            AnnualInflationRate = Rate.Range(0m, 0.04m),
        };
        var periods = Mortgages.Scenarios(options, 0.1m, 0.9m, 0.4m).CalculatePeriods(Borrowed, 36);

        var summary = periods.Summarize();

        summary.Minimum.ShouldBe(periods.Select(period => period.Minimum).Summarize());
        summary.Maximum.ShouldBe(periods.Select(period => period.Maximum).Summarize());
        summary.Average.ShouldBe(periods.Select(period => period.Average).Summarize());
        summary.Random.ShouldBe(periods.Select(period => period.Random).Summarize());
    }

    private static MortgagePartResults Parts(params LoanPeriodResult[] parts) => new(parts);

    private static IReadOnlyList<MortgagePeriodResult> Mortgage(MortgageRepaymentType repaymentType, bool withAdditionalPart) =>
        new MortgageCalculator(Options(repaymentType, withAdditionalPart)).CalculatePeriods(Borrowed, Months);

    /// <summary>
    /// A mortgage at 4.5 % fixed for two years, then 6 %, over eight years, with 2 % inflation, on a home worth €350,000
    /// that follows inflation, taxed under the Dutch rules of 2026, from that year, for an owner who earns €60,000.
    /// The additional part is interest-only over five years and deductible.
    /// </summary>
    private static MortgageOptions Options(MortgageRepaymentType repaymentType, bool withAdditionalPart) =>
        Mortgages.Options(
            repaymentType,
            0.045m,
            termInMonths: 96,
            fixedRatePeriodInMonths: 24,
            followUpAnnualInterestRate: 0.06m,
            annualInflationRate: 0.02m,
            additionalParts: withAdditionalPart
                ? [Mortgages.Part(50_000m, MortgageRepaymentType.InterestOnly, 0.05m, termInMonths: 60) with { InterestDeductionMonths = 360 }]
                : null) with
        {
            HomeValue = 350_000m,
            Taxation = new Taxation
            {
                System = TaxSystemPresets.For(Country.Netherlands, 2026),
                StartYear = 2026,
                Income = [new Income { Amount = 60_000m }],
            },
        };
}
