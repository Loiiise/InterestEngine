using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;

namespace InterestEngine.Mortgage;

/// <summary>The outcome of one month of a <see cref="MortgageCalculator"/>: all its loan parts together.</summary>
/// <remarks>
/// <para>
/// Every amount a loan part has too is the sum of that amount over the <see cref="Parts"/>, nominal and real alike. The
/// balances are the debt still owed, <see cref="PeriodResult.Interest"/> is the interest charged, and
/// <see cref="PeriodResult.Adjustment"/> is the adjustments passed in minus <see cref="Payment"/>.
/// </para>
/// <para>
/// The income tax of a taxed mortgage is settled in the last month of every tax year, so <see cref="ImputedRent"/>,
/// <see cref="ExcessImputedRentDeduction"/> and <see cref="TaxBenefit"/> are 0 in the other months. Without a taxation
/// every tax figure is 0 and the net payments equal the payments; the <see cref="DeductibleInterest"/> is still reported,
/// so a calculation that settles the income tax itself can use it.
/// </para>
/// <para>
/// <see cref="PeriodResult.InterestRate"/> is the average of the monthly rates of the parts, weighted by the debt each
/// had before interest; once nothing is owed, it is the rate of the main part. Every part shares the inflation, so the
/// inflation and the price index are those of every part. In a summary of several months these monthly rates are
/// compounded over its months: the cost of one euro of debt over the whole span, not per year.
/// </para>
/// </remarks>
public sealed record MortgagePeriodResult : PeriodResult
{
    /// <summary>Creates the result of a month from its figures and the results of its loan parts.</summary>
    /// <param name="figures">The figures of the month.</param>
    /// <param name="parts">The results of the loan parts in the month, the main part first.</param>
    [SetsRequiredMembers]
    public MortgagePeriodResult(PeriodResult figures, MortgagePartResults parts)
        : base(figures)
    {
        Parts = parts;
    }

    /// <summary>The payments at the end of the month (bruto maandlast) of all parts together.</summary>
    public Amount Payment { get; init; }

    /// <summary>The part of <see cref="Payment"/> that pays off debt (aflossing).</summary>
    public Amount Repayment { get; init; }

    /// <summary>The sum of all payments up to and including this month.</summary>
    public Amount TotalPayments { get; init; }

    /// <summary>The sum of all repayments up to and including this month.</summary>
    public Amount TotalRepayments { get; init; }

    /// <summary>The result of every loan part: the main part first, then the additional parts in their order.</summary>
    public MortgagePartResults Parts { get; init; }

    /// <summary>
    /// The value of the home in the month, taxed or not: <see cref="MortgageOptions.HomeValue"/>, raised at the start of
    /// every year after the first by <see cref="MortgageOptions.HomeValueIndexation"/>, so it is the value of the month's
    /// year. 0 without a home value. Deflated at the end of the month.
    /// </summary>
    public Amount HomeValue { get; init; }

    /// <summary>
    /// What the home is worth above the debt (overwaarde): <see cref="HomeValue"/> minus the debt at the end of the month,
    /// below zero when the debt is the larger (onderwaarde). Without a home value it is minus the debt. Deflated at the
    /// end of the month.
    /// </summary>
    public Amount Equity { get; init; }

    /// <summary>
    /// The interest of the month that is deductible: the interest of every part within its interest deduction months
    /// (<see cref="MortgageOptions.InterestDeductionMonths"/>), also when the mortgage is untaxed. What it saves depends on
    /// the own-home rules of its year.
    /// </summary>
    public Amount DeductibleInterest { get; init; }

    /// <summary>
    /// The imputed rent of the tax year (eigenwoningforfait) on the home value of that year, booked in its last month.
    /// Deflated at the end of the month.
    /// </summary>
    public Amount ImputedRent { get; init; }

    /// <summary>
    /// What is deducted in the tax year because the imputed rent exceeds the deductible interest of the year (Wet Hillen),
    /// booked in its last month. Deflated at the end of the month.
    /// </summary>
    public Amount ExcessImputedRentDeduction { get; init; }

    /// <summary>
    /// What the mortgage saves in income tax in the tax year, booked in its last month: the income tax on the own income
    /// alone minus the income tax with the deductible interest and the imputed rent of the year. It is negative when the
    /// imputed rent costs more than the interest saves, as it does once nothing deductible is owed. Deflated at the end of
    /// the month.
    /// </summary>
    public Amount TaxBenefit { get; init; }

    /// <summary>
    /// The payment after the tax benefit (netto maandlast): <see cref="Payment"/> minus <see cref="TaxBenefit"/>. It
    /// differs from the payment only in the last month of a tax year, where it can be negative.
    /// </summary>
    public Amount NetPayment { get; init; }

    /// <summary>The sum of all tax benefits up to and including this month.</summary>
    public Amount TotalTaxBenefit { get; init; }

    /// <summary>The sum of all net payments up to and including this month.</summary>
    public Amount TotalNetPayments { get; init; }

    /// <summary>
    /// Combines this result with the result of the month right after it, as
    /// <see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/> does: the figures of every period
    /// result combine as <see cref="PeriodResult"/> describes, with the rates compounded over both months, not per
    /// year. Of the mortgage's own figures, <see cref="Payment"/>, <see cref="Repayment"/>,
    /// <see cref="DeductibleInterest"/>, <see cref="ImputedRent"/>, <see cref="ExcessImputedRentDeduction"/>,
    /// <see cref="TaxBenefit"/> and <see cref="NetPayment"/> are summed; the running totals, <see cref="HomeValue"/> and
    /// <see cref="Equity"/> are <paramref name="next"/>'s; and the <see cref="Parts"/> are combined part by part, each as
    /// a loan.
    /// </summary>
    /// <param name="next">The result of the month right after the ones this result covers.</param>
    /// <returns>A result that covers the months of both.</returns>
    /// <exception cref="ArgumentException"><paramref name="next"/> has a different number of loan parts.</exception>
    protected override MortgagePeriodResult Combine(PeriodResult next)
    {
        var later = (MortgagePeriodResult)next;
        if (later.Parts.Count != Parts.Count)
        {
            throw new ArgumentException(
                $"The months have {Parts.Count} and {later.Parts.Count} loan parts, so they aren't months of one mortgage.",
                nameof(next));
        }

        var parts = new MortgagePartResults(Parts.Select((part, index) => new[] { part, later.Parts[index] }.Summarize()));
        return new MortgagePeriodResult(base.Combine(next), parts)
        {
            Payment = Payment + later.Payment,
            Repayment = Repayment + later.Repayment,
            TotalPayments = later.TotalPayments,
            TotalRepayments = later.TotalRepayments,
            HomeValue = later.HomeValue,
            Equity = later.Equity,
            DeductibleInterest = DeductibleInterest + later.DeductibleInterest,
            ImputedRent = ImputedRent + later.ImputedRent,
            ExcessImputedRentDeduction = ExcessImputedRentDeduction + later.ExcessImputedRentDeduction,
            TaxBenefit = TaxBenefit + later.TaxBenefit,
            NetPayment = NetPayment + later.NetPayment,
            TotalTaxBenefit = later.TotalTaxBenefit,
            TotalNetPayments = later.TotalNetPayments,
        };
    }
}
