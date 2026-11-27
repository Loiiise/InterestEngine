using InterestEngine.Web.Formatting;

namespace InterestEngine.Web.Pages.Plan;

/// <summary>What a plan setting holds, by the last part of its path, so the checks write its limit the right way.</summary>
public static class PlanFields
{
    private static readonly HashSet<string> Percents =
    [
        "Return", "InterestRate", "Inflation", "FollowUpRate", "Share", "DownPaymentShare", "CostsShare", "YearlyCostShare",
        "AnnualIncrease", "InflationLinkage",
    ];

    private static readonly HashSet<string> Years = ["Years", "AccumulationYears", "PayoutYears", "TermYears"];

    private static readonly HashSet<string> CalendarYears = ["StartYear", "Year", "StatePensionYear", "FromYear", "UntilYear"];

    private static readonly HashSet<string> Months = ["TermInMonths", "FixedRateMonths", "InterestDeductionMonths", "Month"];

    private static readonly HashSet<string> Numbers = ["Runs", "Seed", "Correlation", "Persistence"];

    /// <summary>The unit of the setting at the path.</summary>
    public static FieldUnit UnitOf(string path)
    {
        var last = path.Split('.').Last();
        var bracket = last.IndexOf('[', StringComparison.Ordinal);
        if (bracket >= 0)
        {
            last = last[..bracket];
        }

        return Percents.Contains(last) ? FieldUnit.Percent
            : Years.Contains(last) ? FieldUnit.Years
            : CalendarYears.Contains(last) ? FieldUnit.Year
            : Months.Contains(last) ? FieldUnit.Months
            : Numbers.Contains(last) ? FieldUnit.Number
            : FieldUnit.Money;
    }
}
