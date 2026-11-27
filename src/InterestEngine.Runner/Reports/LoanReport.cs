using InterestEngine.Loan;

namespace InterestEngine.Runner;

/// <summary>What the loan page shows: the headline figures, and the scenarios and bands behind its chart and table.</summary>
public sealed class LoanReport
{
    /// <summary>What is still owed at the end of a period.</summary>
    public static Figure<LoanPeriodResult> Debt { get; } = new("debt", result => result.ClosingBalance);

    /// <summary>All the interest so far: by the end, the cost of the credit.</summary>
    public static Figure<LoanPeriodResult> InterestPaid { get; } = new("interest", result => result.TotalInterest);

    /// <summary>All the payments so far.</summary>
    public static Figure<LoanPeriodResult> Paid { get; } = new("paid", result => result.TotalPayments);

    /// <summary>Every figure the report records.</summary>
    public static IReadOnlyList<Figure<LoanPeriodResult>> Figures { get; } = [Debt, InterestPaid, Paid];

    /// <summary>A copy of the settings it was calculated from.</summary>
    public LoanSettings Settings { get; internal init; } = null!;

    /// <summary>The settings it was calculated from, as JSON, to tell whether the results are out of date.</summary>
    public string Snapshot { get; internal init; } = "";

    /// <summary>The scenarios, the example run and the bands.</summary>
    public ScenarioReport<LoanPeriodResult> Scenarios { get; internal init; } = null!;

    /// <summary>The payment of the first period, nominal, in the average scenario (the one path with a fixed rate).</summary>
    public decimal FirstPayment => Scenarios.Average[0].Payment.Nominal;

    /// <summary>All the interest by the end: the cost of the credit.</summary>
    public AmountPercentiles TotalInterest => Scenarios.AtEnd(InterestPaid);

    /// <summary>All the payments by the end.</summary>
    public AmountPercentiles TotalPaid => Scenarios.AtEnd(Paid);

    /// <summary>
    /// The first period after which nothing is owed, in the average scenario; <see langword="null"/> when the loan isn't
    /// paid off within the calculation.
    /// </summary>
    public int? PaidOffPeriod => Scenarios.Average.FirstOrDefault(result => result.ClosingBalance.Nominal <= 0m)?.PeriodNumber;
}
