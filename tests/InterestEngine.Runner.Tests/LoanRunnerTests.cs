using InterestEngine.Loan;

namespace InterestEngine.Runner.Tests;

// Calculating the loan page.
public class LoanRunnerTests
{
    [Fact]
    public async Task The_example_loan_is_one_path_equal_to_the_calculators_own()
    {
        var settings = Samples.Loan();

        var report = await LoanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.HasRanges.ShouldBeFalse();
        report.Scenarios.Average.ShouldBe(new LoanCalculator(settings.ToOptions()).CalculatePeriods(15_000m, 60));
    }

    [Fact]
    public async Task The_headline_figures_of_a_fixed_rate_are_the_paths()
    {
        var report = await LoanRunner.RunAsync(Samples.Loan(), cancellationToken: Test.Ct);

        var last = report.Scenarios.Average[^1];
        report.FirstPayment.ShouldBe(report.Scenarios.Average[0].Payment.Nominal);
        report.FirstPayment.ShouldBe(301.48m, 0.01m);
        report.TotalInterest.ShouldBe(Expect.Single(last.TotalInterest));
        report.TotalPaid.ShouldBe(Expect.Single(last.TotalPayments));
        report.PaidOffPeriod.ShouldBe(60);
    }

    [Fact]
    public async Task A_loan_that_isnt_paid_off_in_time_has_no_paid_off_period()
    {
        var settings = new LoanSettings { RepaymentType = LoanRepaymentType.FixedPayment, Payment = 100m, TermInMonths = 24 };

        var report = await LoanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.Average.Count.ShouldBe(24);
        report.PaidOffPeriod.ShouldBeNull();
    }

    [Fact]
    public async Task A_fixed_payment_loan_is_paid_off_when_its_debt_is()
    {
        var settings = new LoanSettings { Amount = 1_000m, RepaymentType = LoanRepaymentType.FixedPayment, Payment = 300m, TermInMonths = 12 };

        var report = await LoanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.PaidOffPeriod.ShouldBe(4);
    }

    [Fact]
    public async Task With_a_range_the_scenarios_and_runs_are_the_librarys()
    {
        var settings = Samples.RangedLoan(runs: 100);

        var report = await LoanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        var options = settings.ToOptions();
        report.Scenarios.Average.ShouldBe(new LoanCalculator(options, new ScenarioRateSelector(Scenario.Average)).CalculatePeriods(15_000m, 24));
        var library = new ScenarioLoanCalculator(options, new SystemRandomSource(settings.Scenarios.Seed), settings.Scenarios.ToRandomOptions())
            .CalculatePeriods(15_000m, 24);
        report.Scenarios.ExampleRun.ShouldBe(library.Select(result => result.RandomRuns[0]));
        var bands = report.Scenarios.Bands(LoanReport.InterestPaid);
        for (var index = 0; index < report.Scenarios.RecordedPeriods.Count; index++)
        {
            bands[index].ShouldBe(Expect.PercentilesOf(library[report.Scenarios.RecordedPeriods[index] - 1].RandomRuns, LoanReport.InterestPaid.Value));
        }

        report.TotalInterest.ShouldBe(report.Scenarios.AtEnd(LoanReport.InterestPaid));
    }

    [Fact]
    public async Task A_yearly_loan_records_every_year()
    {
        var settings = new LoanSettings { Period = Period.Year, TermInMonths = 60 };

        var report = await LoanRunner.RunAsync(settings, cancellationToken: Test.Ct);

        report.Scenarios.RecordedPeriods.ShouldBe(Enumerable.Range(1, 5));
    }

    [Fact]
    public async Task Settings_with_problems_are_not_calculated()
    {
        var settings = new LoanSettings { RepaymentType = LoanRepaymentType.FixedPayment };

        var exception = await Test.ThrowsAsync<InvalidSettingsException>(() => LoanRunner.RunAsync(settings, cancellationToken: Test.Ct));

        exception.Issues.ShouldContain(new SettingsIssue("Payment", IssueKind.Required));
    }
}
