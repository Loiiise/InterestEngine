using InterestEngine.Mortgage;

namespace InterestEngine.Runner;

/// <summary>What the mortgage page shows: the headline figures, and the scenarios and bands behind its charts and table.</summary>
public sealed class MortgageReport
{
    /// <summary>The month's payment before taxes (<i>bruto maandlast</i>).</summary>
    public static Figure<MortgagePeriodResult> Payment { get; } = new("payment", result => result.Payment);

    /// <summary>What is still owed at the end of a month.</summary>
    public static Figure<MortgagePeriodResult> Debt { get; } = new("debt", result => result.ClosingBalance);

    /// <summary>What the home is worth.</summary>
    public static Figure<MortgagePeriodResult> HomeValue { get; } = new("home", result => result.HomeValue);

    /// <summary>The home's value minus the debt (<i>overwaarde</i>).</summary>
    public static Figure<MortgagePeriodResult> Equity { get; } = new("equity", result => result.Equity);

    /// <summary>All the interest so far.</summary>
    public static Figure<MortgagePeriodResult> InterestPaid { get; } = new("interest", result => result.TotalInterest);

    /// <summary>All the tax benefit so far.</summary>
    public static Figure<MortgagePeriodResult> TaxBenefits { get; } = new("benefit", result => result.TotalTaxBenefit);

    /// <summary>Every figure the report records.</summary>
    public static IReadOnlyList<Figure<MortgagePeriodResult>> Figures { get; } =
        [Payment, Debt, HomeValue, Equity, InterestPaid, TaxBenefits];

    /// <summary>A copy of the settings it was calculated from.</summary>
    public MortgageSettings Settings { get; internal init; } = null!;

    /// <summary>The settings it was calculated from, as JSON, to tell whether the results are out of date.</summary>
    public string Snapshot { get; internal init; } = "";

    /// <summary>The scenarios, the example run and the bands.</summary>
    public ScenarioReport<MortgagePeriodResult> Scenarios { get; internal init; } = null!;

    /// <summary>The first month's payment, nominal, in the average scenario.</summary>
    public decimal FirstPayment => Scenarios.Average[0].Payment.Nominal;

    /// <summary>
    /// The monthly cost in the first year after taxes, nominal, in the average scenario: the first twelve payments minus
    /// the year's tax benefit, divided by 12.
    /// </summary>
    public decimal FirstYearNetMonthlyPayment
    {
        get
        {
            var firstYear = Scenarios.Average.Take(12).ToArray();
            return (firstYear.Sum(month => month.Payment.Nominal) - firstYear.Sum(month => month.TaxBenefit.Nominal)) / 12m;
        }
    }

    /// <summary>
    /// The monthly payment once the main part's fixed-rate period has ended: the payment bands at the first recorded month
    /// after it. <see langword="null"/> when the rate is fixed for the whole term, or the period outlasts the calculation.
    /// </summary>
    public AmountPercentiles? PaymentAfterFixedPeriod
    {
        get
        {
            if (Settings.FixedRateMonths is not { } fixedRateMonths)
            {
                return null;
            }

            var bands = Scenarios.Bands(Payment);
            for (var index = 0; index < Scenarios.RecordedPeriods.Count; index++)
            {
                if (Scenarios.RecordedPeriods[index] > fixedRateMonths)
                {
                    return bands[index];
                }
            }

            return null;
        }
    }

    /// <summary>All the interest paid by the end.</summary>
    public AmountPercentiles TotalInterest => Scenarios.AtEnd(InterestPaid);

    /// <summary>All the tax benefit by the end.</summary>
    public AmountPercentiles TotalTaxBenefit => Scenarios.AtEnd(TaxBenefits);

    /// <summary>The equity at the end.</summary>
    public AmountPercentiles FinalEquity => Scenarios.AtEnd(Equity);
}
