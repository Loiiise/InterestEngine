using System.Globalization;
using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>Each engine's settings in words and its report's headline values, in the website's words.</summary>
internal static class Texts
{
    /// <summary>"1,000 random futures, seed 42.", with the movement when it isn't the default.</summary>
    public static string Futures(ScenarioSettings scenarios, int runs)
    {
        var movement = scenarios.Movement switch
        {
            MovementKind.Independent => ", each rate moving on its own",
            MovementKind.Custom =>
                $", correlation {scenarios.Correlation.ToString(CultureInfo.InvariantCulture)}, persistence {scenarios.Persistence.ToString(CultureInfo.InvariantCulture)}",
            _ => "",
        };
        return $"{Words.Count(runs)} random {(runs == 1 ? "future" : "futures")}, seed {scenarios.Seed.ToString(CultureInfo.InvariantCulture)}{movement}.";
    }

    /// <summary>"Compound interest in EUR: 10,000.00 at 5% for 30 years, 200.00 a month. No inflation, no taxes."</summary>
    public static IReadOnlyList<string> Savings(CompoundInterestSettings settings, TaxPick? tax)
    {
        var per = settings.Period == Period.Month ? "a month" : "a year";
        var contribution = settings.Contribution switch
        {
            > 0m => $", {Words.Money(settings.Contribution)} {per}{Growth(settings.ContributionGrowth, settings.Inflation)}",
            < 0m => $", taking out {Words.Money(-settings.Contribution)} {per}{Growth(settings.ContributionGrowth, settings.Inflation)}",
            _ => "",
        };
        var taxes = settings.Taxed
            ? $"taxed: {TaxName(tax)}, as {Names.Kebab(settings.AssetClass.ToString()).Replace('-', ' ')}"
            : "no taxes";
        return
        [
            $"Compound interest in {settings.Currency}: {Words.Money(settings.StartingAmount)} at {Words.Rate(settings.Return)} for " +
            $"{Words.Years(settings.Years)}{contribution}. {Inflation(settings.Inflation)}, {taxes}.",
        ];
    }

    /// <summary>"Loan in EUR: 15,000.00 at 7.9% over 5 years, annuity, paid monthly. No inflation."</summary>
    public static IReadOnlyList<string> Loan(LoanSettings settings)
    {
        var start = $"Loan in {settings.Currency}: {Words.Money(settings.Amount)} at {Words.Rate(settings.InterestRate)}";
        if (settings.RepaymentType == LoanRepaymentType.FixedPayment && settings.Payment is { } payment)
        {
            return
            [
                $"{start}, paying {Words.Money(payment)} {(settings.Period == Period.Month ? "a month" : "a year")} until it's paid off, " +
                $"for at most {Words.Duration(settings.TermInMonths)}. {Inflation(settings.Inflation)}.",
            ];
        }

        var repayment = settings.RepaymentType == LoanRepaymentType.InterestOnly ? "interest only" : Names.Kebab(settings.RepaymentType.ToString());
        var paid = settings.Period == Period.Month ? "paid monthly" : "paid yearly";
        return [$"{start} over {Words.Duration(settings.TermInMonths)}, {repayment}, {paid}. {Inflation(settings.Inflation)}."];
    }

    /// <summary>
    /// "Mortgage in EUR: 350,000.00 at 4% for 10 years, then 3% to 6%; annuity over 30 years. Home 400,000.00." and
    /// "Inflation 0.2% to 4.4%. Taxed: Netherlands 2026, income 65,000.00."
    /// </summary>
    public static IReadOnlyList<string> Mortgage(MortgageSettings settings, TaxPick? tax)
    {
        var rate = settings.FixedRateMonths is { } months && months < (long)settings.TermYears * 12 && settings.FollowUpRate is { } followUp
            ? $"at {Words.Percent(settings.InterestRate)} for {Words.Duration(months)}, then {Words.Rate(followUp)}"
            : $"at {Words.Percent(settings.InterestRate)}";
        var repayment = settings.RepaymentType == MortgageRepaymentType.InterestOnly ? "interest only" : Names.Kebab(settings.RepaymentType.ToString());
        var parts = settings.AdditionalParts.Count switch
        {
            0 => "",
            1 => ", and 1 loan part",
            var count => $", and {Words.Count(count)} loan parts",
        };
        var home = settings.HomeValue > 0m ? $" Home {Words.Money(settings.HomeValue)}." : "";
        var second = settings.Taxed
            ? $"{Inflation(settings.Inflation)}. Taxed: {TaxName(tax)}, income {Words.Money(settings.Income.Amount)}."
            : $"{Inflation(settings.Inflation)}, no taxes.";
        return
        [
            $"Mortgage in {settings.Currency}: {Words.Money(settings.Amount)} {rate}; {repayment} over {Words.Years(settings.TermYears)}{parts}.{home}",
            second,
        ];
    }

    /// <summary>"Pension in EUR: 5,000.00 a year for 25 years at 5%, then paid out over 20 years." and the taxes.</summary>
    public static IReadOnlyList<string> Pension(PensionSettings settings, TaxPick? tax)
    {
        var start = settings.StartingCapital > 0m ? $", on top of {Words.Money(settings.StartingCapital)}," : "";
        var growth = Growth(settings.ContributionGrowth, settings.Inflation);
        growth = growth.Length > 0 ? growth + "," : "";
        var second = settings.Taxed
            ? $"{Inflation(settings.Inflation)}. Taxed: {TaxName(tax)}, salary {Words.Money(settings.Salary)}."
            : $"{Inflation(settings.Inflation)}, no taxes.";
        return
        [
            $"Pension in {settings.Currency}: {Words.Money(settings.Contribution)} a year{growth} for " +
            $"{Words.Years(settings.AccumulationYears)}{start} " +
            $"at {Words.Rate(settings.Return)}, then paid out over {Words.Years(settings.PayoutYears)}.",
            second,
        ];
    }

    /// <summary>Compound interest's headline values: the final balance, the interest and what went in.</summary>
    public static IReadOnlyList<SummaryRow> Savings(CompoundInterestReport report, CompoundInterestSettings settings)
    {
        var scenarios = report.Scenarios;
        var end = scenarios.Average.Count;
        var rows = new List<SummaryRow> { new("Final balance", Summary.At(scenarios, CompoundInterestReport.Balance, end)) };
        if (!Words.IsNone(settings.Inflation))
        {
            rows.Add(new("in today's money", Summary.At(scenarios, CompoundInterestReport.Balance, end, real: true), Indented: true));
        }

        rows.Add(new("Interest earned", Summary.At(scenarios, CompoundInterestReport.Interest, end)));
        var contributions = Summary.At(scenarios, CompoundInterestReport.Contributions, end);
        if (settings.Contribution != 0m)
        {
            rows.Add(settings.Contribution < 0m ? new("Taken out", contributions.Negated()) : new("Contributions", contributions));
        }
        return rows;
    }

    /// <summary>The loan's headline values: the first payment, the interest, the total paid and when it's paid off.</summary>
    public static IReadOnlyList<SummaryRow> Loan(LoanReport report, LoanSettings settings)
    {
        var scenarios = report.Scenarios;
        var end = scenarios.Average.Count;
        var rows = new List<SummaryRow>
        {
            new("First payment", Summary.FromPaths(scenarios, result => result.Payment.Nominal, 1)),
            new("Total interest", Summary.At(scenarios, LoanReport.InterestPaid, end)),
            new("Total paid", Summary.At(scenarios, LoanReport.Paid, end)),
        };
        if (!Words.IsNone(settings.Inflation))
        {
            rows.Add(new("in today's money", Summary.At(scenarios, LoanReport.Paid, end, real: true), Indented: true));
        }

        if (report.PaidOffPeriod is null)
        {
            rows.Add(new("Debt at the end", Summary.At(scenarios, LoanReport.Debt, end)));
        }

        var monthly = settings.Period == Period.Month;
        rows.Add(new(
            report.PaidOffPeriod is { } period
                ? monthly
                    ? $"Paid off in month {Words.Count(period)}, {Words.Month(settings.StartYear, period)}"
                    : $"Paid off in year {Words.Count(period)}, {((long)settings.StartYear + period - 1).ToString(CultureInfo.InvariantCulture)}"
                : $"Not paid off in the {Words.Duration(settings.TermInMonths)} of the table",
            null));
        return rows;
    }

    /// <summary>The mortgage's headline values, those of the website's page.</summary>
    public static IReadOnlyList<SummaryRow> Mortgage(MortgageReport report, MortgageSettings settings)
    {
        var scenarios = report.Scenarios;
        var end = scenarios.Average.Count;
        var rows = new List<SummaryRow> { new("First payment", Summary.FromPaths(scenarios, result => result.Payment.Nominal, 1)) };
        if (settings.Taxed)
        {
            rows.Add(new("First year, net a month", new SingleValue(report.FirstYearNetMonthlyPayment)));
        }

        if (settings.FixedRateMonths is { } months && months < (long)settings.TermYears * 12)
        {
            var after = scenarios.RecordedPeriods.FirstOrDefault(period => period > months);
            if (after > 0)
            {
                rows.Add(new("Payment after the fixed period", Summary.At(scenarios, MortgageReport.Payment, after)));
            }
        }

        rows.Add(new("Total interest", Summary.At(scenarios, MortgageReport.InterestPaid, end)));
        if (settings.Taxed)
        {
            rows.Add(new("Total tax benefit", Summary.At(scenarios, MortgageReport.TaxBenefits, end)));
        }

        if (settings.HomeValue > 0m)
        {
            rows.Add(new("Equity at the end", Summary.At(scenarios, MortgageReport.Equity, end)));
            if (!Words.IsNone(settings.Inflation))
            {
                rows.Add(new("in today's money", Summary.At(scenarios, MortgageReport.Equity, end, real: true), Indented: true));
            }
        }

        return rows;
    }

    /// <summary>The pension's headline values, those of the website's page.</summary>
    public static IReadOnlyList<SummaryRow> Pension(PensionReport report, PensionSettings settings)
    {
        var scenarios = report.Scenarios;
        var end = scenarios.Average.Count;
        var rows = new List<SummaryRow>();
        if (settings.AccumulationYears == 0)
        {
            rows.Add(new("Pot at retirement", new SingleValue(settings.StartingCapital)));
        }
        else
        {
            rows.Add(new("Pot at retirement", Summary.At(scenarios, PensionReport.Pot, settings.AccumulationYears)));
            if (!Words.IsNone(settings.Inflation))
            {
                rows.Add(new("in today's money", Summary.At(scenarios, PensionReport.Pot, settings.AccumulationYears, real: true), Indented: true));
            }
        }

        rows.Add(new("Payout a year", new SingleValue(report.FirstPayout)));
        if (settings.Taxed)
        {
            rows.Add(new("Payout a year, after tax", new SingleValue(report.FirstNetPayout)));
            var advantage = Summary.At(scenarios, PensionReport.Advantage, end);
            rows.Add(advantage.Main >= 0m
                ? new("Better off than investing yourself", advantage)
                : new("Worse off than investing yourself", advantage.Negated()));
            rows.Add(new("Tax back while saving", new SingleValue(report.TotalTaxRefunds)));
        }

        return rows;
    }

    /// <summary>
    /// How a contribution grows, when it does: ", growing with inflation", ", growing 2% a year",
    /// ", growing 1% a year plus 50% of inflation". Following inflation means nothing without inflation.
    /// </summary>
    private static string Growth(GrowthSetting growth, RateSetting inflation)
    {
        var withInflation = !Words.IsNone(inflation);
        var yearly = growth.AnnualIncrease switch
        {
            > 0m => $"growing {Words.Percent(growth.AnnualIncrease)} a year",
            < 0m => $"shrinking {Words.Percent(-growth.AnnualIncrease)} a year",
            _ => "",
        };
        var linked = withInflation && growth.InflationLinkage > 0m ? $"{Words.Percent(growth.InflationLinkage)} of inflation" : "";
        return growth.Kind switch
        {
            GrowthKind.FollowsInflation when withInflation => ", growing with inflation",
            GrowthKind.Custom when yearly.Length > 0 && linked.Length > 0 => $", {yearly} plus {linked}",
            GrowthKind.Custom when yearly.Length > 0 => $", {yearly}",
            GrowthKind.Custom when linked.Length > 0 => $", growing with {linked}",
            _ => "",
        };
    }

    /// <summary>"No inflation", or "Inflation 2%", "Inflation 1% to 3%".</summary>
    private static string Inflation(RateSetting inflation) => Words.IsNone(inflation) ? "No inflation" : $"Inflation {Words.Rate(inflation)}";

    private static string TaxName(TaxPick? tax) => tax?.Name ?? "rules of the settings";
}
