using System.Globalization;
using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Pension;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>A money column of a table: its label and its amount; a debt column turns over with <c>--negative-debt</c>.</summary>
internal sealed record MoneyColumn<TResult>(string Label, Func<TResult, Amount> Value, bool Debt = false);

/// <summary>A figure in the percentiles file: its column's label, and whether it turns over with <c>--negative-debt</c>.</summary>
internal sealed record PercentileColumn<TResult>(string Label, Figure<TResult> Figure, bool Debt = false)
    where TResult : PeriodResult;

/// <summary>How the CSV writes: the separator, the decimal mark, every digit or not, and the debt below zero or not.</summary>
internal sealed record CsvStyle(char Separator, char DecimalMark, bool Exact, bool NegativeDebt)
{
    /// <summary>The style of the options.</summary>
    public static CsvStyle Of(OutputOptions options) => new(options.Separator, options.DecimalMark, options.Exact, options.NegativeDebt);

    /// <summary>An amount: to cents unless exact.</summary>
    public string Amount(decimal value) => CsvFormat.Number(value, 2, DecimalMark, Exact);

    /// <summary>A rate or the price index: to eight decimals unless exact.</summary>
    public string Rate(decimal value) => CsvFormat.Number(value, 8, DecimalMark, Exact);
}

/// <summary>A row of a table: the period it belongs to, the loan part for the parts file, and the result.</summary>
internal readonly record struct TableRow<TResult>(int Period, int? Part, TResult Result);

/// <summary>
/// The columns of an engine's tables and how they're written. Every table starts with period, year, month (for monthly
/// rows) and currency, then the money every result has, then the engine's own money, then the interest rate. With
/// inflation the inflation rate, the real interest rate and the price index follow, then every money column again in
/// today's money, with <c>_real</c> after its label. A column only comes when the calculation fills it.
/// </summary>
internal static class Tables
{
    /// <summary>The money every result has, which turns over with <c>--negative-debt</c>.</summary>
    public static List<MoneyColumn<TResult>> Common<TResult>()
        where TResult : PeriodResult =>
    [
        new("opening_balance", result => result.OpeningBalance, Debt: true),
        new("adjustment", result => result.Adjustment, Debt: true),
        new("interest", result => result.Interest, Debt: true),
        new("closing_balance", result => result.ClosingBalance, Debt: true),
        new("total_adjustments", result => result.TotalAdjustments, Debt: true),
        new("total_interest", result => result.TotalInterest, Debt: true),
    ];

    /// <summary>Compound interest's columns: the contribution, a withdrawal's shortfall, and the taxes.</summary>
    public static List<MoneyColumn<CompoundInterestPeriodResult>> Savings(CompoundInterestSettings settings)
    {
        var columns = Common<CompoundInterestPeriodResult>();
        columns.Add(new("contribution", result => result.Contribution));
        if (settings.Contribution < 0m)
        {
            columns.Add(new("shortfall", result => result.Shortfall));
            columns.Add(new("planned_contribution", result => result.PlannedContribution));
        }

        if (settings.Taxed)
        {
            columns.Add(new("tax", result => result.Tax));
            columns.Add(new("total_tax", result => result.TotalTax));
            columns.Add(new("deferred_tax", result => result.DeferredTax));
        }

        return columns;
    }

    /// <summary>The loan's columns, also those of each part of a mortgage.</summary>
    public static List<MoneyColumn<LoanPeriodResult>> Loan()
    {
        var columns = Common<LoanPeriodResult>();
        columns.Add(new("payment", result => result.Payment));
        columns.Add(new("repayment", result => result.Repayment));
        columns.Add(new("total_payments", result => result.TotalPayments));
        columns.Add(new("total_repayments", result => result.TotalRepayments));
        return columns;
    }

    /// <summary>The mortgage's columns: the payments, the home and the taxes.</summary>
    public static List<MoneyColumn<MortgagePeriodResult>> Mortgage(MortgageSettings settings)
    {
        var columns = Common<MortgagePeriodResult>();
        columns.Add(new("payment", result => result.Payment));
        columns.Add(new("repayment", result => result.Repayment));
        columns.Add(new("total_payments", result => result.TotalPayments));
        columns.Add(new("total_repayments", result => result.TotalRepayments));
        columns.Add(new("deductible_interest", result => result.DeductibleInterest));
        if (settings.HomeValue > 0m)
        {
            columns.Add(new("home_value", result => result.HomeValue));
            columns.Add(new("equity", result => result.Equity));
        }

        if (settings.Taxed)
        {
            columns.Add(new("imputed_rent", result => result.ImputedRent));
            columns.Add(new("excess_imputed_rent_deduction", result => result.ExcessImputedRentDeduction));
            columns.Add(new("tax_benefit", result => result.TaxBenefit));
            columns.Add(new("net_payment", result => result.NetPayment));
            columns.Add(new("total_tax_benefit", result => result.TotalTaxBenefit));
            columns.Add(new("total_net_payments", result => result.TotalNetPayments));
        }

        return columns;
    }

    /// <summary>The pension's columns: the contributions and payouts, and when taxed the taxes and the alternative.</summary>
    public static List<MoneyColumn<PensionPeriodResult>> Pension(PensionSettings settings)
    {
        var columns = Common<PensionPeriodResult>();
        columns.Add(new("contribution", result => result.Contribution));
        columns.Add(new("payout", result => result.Payout));
        columns.Add(new("total_contributions", result => result.TotalContributions));
        columns.Add(new("total_payouts", result => result.TotalPayouts));
        if (!settings.Taxed)
        {
            return columns;
        }

        columns.Add(new("deducted_contribution", result => result.DeductedContribution));
        columns.Add(new("tax_refund", result => result.TaxRefund));
        columns.Add(new("net_contribution", result => result.NetContribution));
        columns.Add(new("payout_tax", result => result.PayoutTax));
        columns.Add(new("net_payout", result => result.NetPayout));
        columns.Add(new("total_tax_refunds", result => result.TotalTaxRefunds));
        columns.Add(new("total_payout_tax", result => result.TotalPayoutTax));
        columns.Add(new("total_net_payouts", result => result.TotalNetPayouts));
        columns.Add(new("advantage", result => result.Advantage));
        columns.Add(new("alternative_opening_balance", result => result.Alternative.OpeningBalance));
        columns.Add(new("alternative_adjustment", result => result.Alternative.Adjustment));
        columns.Add(new("alternative_interest", result => result.Alternative.Interest));
        columns.Add(new("alternative_closing_balance", result => result.Alternative.ClosingBalance));
        columns.Add(new("alternative_total_adjustments", result => result.Alternative.TotalAdjustments));
        columns.Add(new("alternative_total_interest", result => result.Alternative.TotalInterest));
        columns.Add(new("alternative_contribution", result => result.Alternative.Contribution));
        columns.Add(new("alternative_payout", result => result.Alternative.Payout));
        columns.Add(new("alternative_total_contributions", result => result.Alternative.TotalContributions));
        columns.Add(new("alternative_total_payouts", result => result.Alternative.TotalPayouts));
        columns.Add(new("alternative_tax", result => result.Alternative.Tax));
        columns.Add(new("alternative_total_tax", result => result.Alternative.TotalTax));
        columns.Add(new("alternative_net_payout", result => result.Alternative.NetPayout));
        columns.Add(new("alternative_total_net_payouts", result => result.Alternative.TotalNetPayouts));
        columns.Add(new("alternative_deferred_tax", result => result.Alternative.DeferredTax));
        return columns;
    }

    /// <summary>The figures of compound interest's percentiles.</summary>
    public static List<PercentileColumn<CompoundInterestPeriodResult>> SavingsPercentiles() =>
    [
        new("closing_balance", CompoundInterestReport.Balance),
        new("total_interest", CompoundInterestReport.Interest),
        new("total_adjustments", CompoundInterestReport.Contributions),
    ];

    /// <summary>The figures of the loan's percentiles.</summary>
    public static List<PercentileColumn<LoanPeriodResult>> LoanPercentiles() =>
    [
        new("closing_balance", LoanReport.Debt, Debt: true),
        new("total_interest", LoanReport.InterestPaid, Debt: true),
        new("total_payments", LoanReport.Paid),
    ];

    /// <summary>The figures of the mortgage's percentiles whose columns are written.</summary>
    public static List<PercentileColumn<MortgagePeriodResult>> MortgagePercentiles(MortgageSettings settings)
    {
        List<PercentileColumn<MortgagePeriodResult>> columns =
        [
            new("payment", MortgageReport.Payment),
            new("closing_balance", MortgageReport.Debt, Debt: true),
        ];
        if (settings.HomeValue > 0m)
        {
            columns.Add(new("home_value", MortgageReport.HomeValue));
            columns.Add(new("equity", MortgageReport.Equity));
        }

        columns.Add(new("total_interest", MortgageReport.InterestPaid, Debt: true));
        if (settings.Taxed)
        {
            columns.Add(new("total_tax_benefit", MortgageReport.TaxBenefits));
        }

        return columns;
    }

    /// <summary>The figures of the pension's percentiles whose columns are written.</summary>
    public static List<PercentileColumn<PensionPeriodResult>> PensionPercentiles(PensionSettings settings) =>
        settings.Taxed
            ?
            [
                new("closing_balance", PensionReport.Pot),
                new("alternative_closing_balance", PensionReport.Alternative),
                new("advantage", PensionReport.Advantage),
                new("total_net_payouts", PensionReport.NetPayouts),
            ]
            : [new("closing_balance", PensionReport.Pot)];

    /// <summary>
    /// Writes a table: its labels, then a row per result. Lines end in '\n' wherever it's written, so a file reads the
    /// same on every system.
    /// </summary>
    /// <returns>The number of rows written, without the labels.</returns>
    public static int Write<TResult>(
        TextWriter writer,
        IEnumerable<TableRow<TResult>> rows,
        IReadOnlyList<MoneyColumn<TResult>> money,
        bool monthly,
        bool parts,
        bool inflation,
        int startYear,
        CsvStyle style)
        where TResult : PeriodResult
    {
        var labels = new List<string> { "period", "year" };
        if (monthly)
        {
            labels.Add("month");
        }

        if (parts)
        {
            labels.Add("part");
        }

        labels.Add("currency");
        labels.AddRange(money.Select(column => column.Label));
        labels.Add("interest_rate");
        if (inflation)
        {
            labels.AddRange(["inflation_rate", "real_interest_rate", "price_index"]);
            labels.AddRange(money.Select(column => column.Label + "_real"));
        }

        Line(writer, labels, style);
        var count = 0;
        var fields = new List<string>(labels.Count);
        foreach (var row in rows)
        {
            fields.Clear();
            fields.Add(Whole(row.Period));
            fields.Add(Whole(monthly ? startYear + ((row.Period - 1) / 12) : startYear + row.Period - 1));
            if (monthly)
            {
                fields.Add(Whole(((row.Period - 1) % 12) + 1));
            }

            if (parts)
            {
                fields.Add(Whole(row.Part ?? 1));
            }

            fields.Add(row.Result.Currency.ToString());
            foreach (var column in money)
            {
                fields.Add(style.Amount(Signed(column.Value(row.Result).Nominal, column.Debt, style)));
            }

            fields.Add(style.Rate(row.Result.InterestRate));
            if (inflation)
            {
                fields.Add(style.Rate(row.Result.InflationRate));
                fields.Add(style.Rate(row.Result.RealInterestRate));
                fields.Add(style.Rate(row.Result.PriceIndex));
                foreach (var column in money)
                {
                    fields.Add(style.Amount(Signed(column.Value(row.Result).Real, column.Debt, style)));
                }
            }

            Line(writer, fields, style);
            count++;
        }

        return count;
    }

    /// <summary>
    /// Writes the percentiles of the random futures: a row per recorded period, with P10 to P90 of each figure, and with
    /// inflation the same again in today's money. A debt below zero turns the order over too: P10 is the largest debt.
    /// </summary>
    /// <returns>The number of rows written.</returns>
    public static int WritePercentiles<TResult>(
        TextWriter writer,
        ScenarioReport<TResult> scenarios,
        IReadOnlyList<PercentileColumn<TResult>> figures,
        bool monthly,
        bool inflation,
        int startYear,
        string currency,
        CsvStyle style)
        where TResult : PeriodResult
    {
        string[] percentiles = ["p10", "p25", "median", "p75", "p90"];
        var labels = new List<string> { "period", "year" };
        if (monthly)
        {
            labels.Add("month");
        }

        labels.Add("currency");
        labels.AddRange(figures.SelectMany(figure => percentiles.Select(percentile => $"{figure.Label}_{percentile}")));
        if (inflation)
        {
            labels.AddRange(figures.SelectMany(figure => percentiles.Select(percentile => $"{figure.Label}_real_{percentile}")));
        }

        Line(writer, labels, style);
        var bands = figures.Select(figure => scenarios.Bands(figure.Figure)).ToArray();
        var fields = new List<string>(labels.Count);
        for (var row = 0; row < scenarios.RecordedPeriods.Count; row++)
        {
            var period = scenarios.RecordedPeriods[row];
            fields.Clear();
            fields.Add(Whole(period));
            fields.Add(Whole(monthly ? startYear + ((period - 1) / 12) : startYear + period - 1));
            if (monthly)
            {
                fields.Add(Whole(((period - 1) % 12) + 1));
            }

            fields.Add(currency);
            for (var figure = 0; figure < figures.Count; figure++)
            {
                Add(fields, bands[figure][row].Nominal, figures[figure].Debt && style.NegativeDebt, style);
            }

            if (inflation)
            {
                for (var figure = 0; figure < figures.Count; figure++)
                {
                    Add(fields, bands[figure][row].Real, figures[figure].Debt && style.NegativeDebt, style);
                }
            }

            Line(writer, fields, style);
        }

        return scenarios.RecordedPeriods.Count;
    }

    /// <summary>The rows of a path: monthly or yearly as calculated, or added up per year with <c>--yearly</c>.</summary>
    public static IEnumerable<TableRow<TResult>> Rows<TResult>(IReadOnlyList<TResult> path)
        where TResult : PeriodResult =>
        path.Select((result, index) => new TableRow<TResult>(index + 1, null, result));

    /// <summary>The rows of a mortgage's parts: per month, then per part, part 1 being the main part.</summary>
    public static IEnumerable<TableRow<LoanPeriodResult>> PartRows(IReadOnlyList<MortgagePeriodResult> path)
    {
        for (var index = 0; index < path.Count; index++)
        {
            var parts = path[index].Parts;
            for (var part = 0; part < parts.Count; part++)
            {
                yield return new TableRow<LoanPeriodResult>(index + 1, part + 1, parts[part]);
            }
        }
    }

    private static void Add(List<string> fields, Percentiles bands, bool turnOver, CsvStyle style)
    {
        if (turnOver)
        {
            fields.Add(style.Amount(-bands.P90));
            fields.Add(style.Amount(-bands.P75));
            fields.Add(style.Amount(-bands.Median));
            fields.Add(style.Amount(-bands.P25));
            fields.Add(style.Amount(-bands.P10));
        }
        else
        {
            fields.Add(style.Amount(bands.P10));
            fields.Add(style.Amount(bands.P25));
            fields.Add(style.Amount(bands.Median));
            fields.Add(style.Amount(bands.P75));
            fields.Add(style.Amount(bands.P90));
        }
    }

    private static decimal Signed(decimal value, bool debt, CsvStyle style) => debt && style.NegativeDebt ? -value : value;

    private static string Whole(long value) => value.ToString(CultureInfo.InvariantCulture);

    private static void Line(TextWriter writer, IReadOnlyList<string> fields, CsvStyle style)
    {
        for (var index = 0; index < fields.Count; index++)
        {
            if (index > 0)
            {
                writer.Write(style.Separator);
            }

            writer.Write(CsvFormat.Field(fields[index], style.Separator));
        }

        writer.Write('\n');
    }
}
