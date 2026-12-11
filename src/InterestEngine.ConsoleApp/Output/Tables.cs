using System.Globalization;
using InterestEngine.CompoundInterest;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Pension;
using InterestEngine.Plan;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>A money column of a table: its label and its amount; a debt column turns over with <c>--negative-debt</c>.</summary>
internal sealed record MoneyColumn<TResult>(string Label, Func<TResult, Amount> Value, bool Debt = false);

/// <summary>A figure in the percentiles file: its column's label, and whether it turns over with <c>--negative-debt</c>.</summary>
internal sealed record PercentileColumn<TResult>(string Label, Figure<TResult> Figure, bool Debt = false)
    where TResult : PeriodResult;

/// <summary>
/// How the CSV writes: the separator, the decimal mark, every digit or not, the debt below zero or not, and the columns the
/// tables keep (<see langword="null"/> for every column).
/// </summary>
internal sealed record CsvStyle(char Separator, char DecimalMark, bool Exact, bool NegativeDebt, ColumnChoice? Columns = null)
{
    /// <summary>The style of the options.</summary>
    public static CsvStyle Of(OutputOptions options) =>
        new(options.Separator, options.DecimalMark, options.Exact, options.NegativeDebt, options.Columns);

    /// <summary>An amount: to cents unless exact.</summary>
    public string Amount(decimal value) => CsvFormat.Number(value, 2, DecimalMark, Exact);

    /// <summary>A rate or the price index: to eight decimals unless exact.</summary>
    public string Rate(decimal value) => CsvFormat.Number(value, 8, DecimalMark, Exact);
}

/// <summary>A row of a table: the period it belongs to, the loan part for the parts file, and the result.</summary>
internal readonly record struct TableRow<TResult>(int Period, int? Part, TResult Result);

/// <summary>A column of text, written after every other column: the plan's milestones.</summary>
/// <param name="Label">The label on the first line.</param>
/// <param name="Value">The text of a row.</param>
internal sealed record TextColumn<TResult>(string Label, Func<TResult, string> Value);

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
    /// <summary>
    /// The plan's columns: the money every result has (its balance is net worth), income and expenses, the taxes when it's
    /// taxed, the home value with a home, owned or bought, and the cash.
    /// </summary>
    /// <param name="settings">The plan.</param>
    /// <param name="taxed">Whether the run shows taxes; not on rules that tax nothing.</param>
    public static List<MoneyColumn<PlanPeriodResult>> Plan(PlanSettings settings, bool taxed)
    {
        var columns = Common<PlanPeriodResult>();
        columns.Add(new("income", result => result.Income));
        columns.Add(new("expenses", result => result.Expenses));
        if (taxed)
        {
            columns.Add(new("taxes", result => result.Taxes));
        }

        // A home is owned from the start, or bought by a milestone.
        if (settings.Homes.Count > 0 || settings.Milestones.OfType<PurchaseSetting>().Any())
        {
            columns.Add(new("home_value", result => result.HomeValue));
        }

        columns.Add(new("cash_opening_balance", result => result.Cash.OpeningBalance));
        columns.Add(new("cash_adjustment", result => result.Cash.Adjustment));
        columns.Add(new("cash_interest", result => result.Cash.Interest));
        columns.Add(new("cash_closing_balance", result => result.Cash.ClosingBalance));
        return columns;
    }

    /// <summary>The milestones a month of the plan reaches, by their names, split by |.</summary>
    public static TextColumn<PlanPeriodResult> Milestones() =>
        new("milestones", result => string.Join('|', result.Milestones.Select(milestone => milestone.Name)));

    /// <summary>The figures of the plan's percentiles file: net worth.</summary>
    public static List<PercentileColumn<PlanPeriodResult>> PlanPercentiles() => [new("closing_balance", PlanReport.NetWorth)];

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
        CsvStyle style,
        TextColumn<TResult>? text = null)
        where TResult : PeriodResult
    {
        var labels = Labels(money, monthly, parts, inflation, text);
        var lines = new TableLines(writer, labels, style);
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

            if (text is not null)
            {
                fields.Add(text.Value(row.Result));
            }

            lines.Row(fields);
        }

        return lines.Rows;
    }

    /// <summary>The labels of a table of results, in the order <see cref="Write{TResult}"/> writes its columns.</summary>
    public static List<string> Labels<TResult>(
        IReadOnlyList<MoneyColumn<TResult>> money, bool monthly, bool parts, bool inflation, TextColumn<TResult>? text = null)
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

        if (text is not null)
        {
            labels.Add(text.Label);
        }

        return labels;
    }

    /// <summary>The most columns a spreadsheet opens: Excel and LibreOffice stop at column XFD.</summary>
    public const int SpreadsheetColumns = 16_384;

    /// <summary>
    /// The names of a figure's percentiles, from the lowest to the highest: the low edges from the widest band in, the
    /// median, then the high edges outwards. Each has its decimals, one at least, so p2_5 and p25_0 can't be mixed up: the
    /// standard bands give p10_0, p25_0, median, p75_0 and p90_0.
    /// </summary>
    public static IReadOnlyList<string> PercentileNames(IReadOnlyList<Band> bands) =>
        [.. bands.OrderDescending().Select(band => Name(band.Lower)), "median", .. bands.Order().Select(band => Name(band.Upper))];

    /// <summary>
    /// The labels of a percentiles file: the period's, then each figure's percentiles, and with inflation each figure's again
    /// in today's money.
    /// </summary>
    public static List<string> PercentileLabels(IEnumerable<string> figures, bool monthly, bool inflation, IReadOnlyList<Band> bands)
    {
        var percentiles = PercentileNames(bands);
        var names = figures.ToList();
        var labels = new List<string> { "period", "year" };
        if (monthly)
        {
            labels.Add("month");
        }

        labels.Add("currency");
        labels.AddRange(names.SelectMany(figure => percentiles.Select(percentile => $"{figure}_{percentile}")));
        if (inflation)
        {
            labels.AddRange(names.SelectMany(figure => percentiles.Select(percentile => $"{figure}_real_{percentile}")));
        }

        return labels;
    }

    /// <summary>A percentile's values, from the lowest to the highest, in the order of <see cref="PercentileNames"/>.</summary>
    private static IEnumerable<decimal> Lowest(Percentiles percentiles, IReadOnlyList<Band> bands) =>
        [.. bands.OrderDescending().Select(band => percentiles[band].Low), percentiles.Median, .. bands.Order().Select(band => percentiles[band].High)];

    private static string Name(decimal percentile) => "p" + percentile.ToString("0.0#", CultureInfo.InvariantCulture).Replace('.', '_');

    /// <summary>
    /// Writes the percentiles of the random futures: a row per recorded period, with the median and the edges of every
    /// band of each figure, and with inflation the same again in today's money. A debt below zero turns the order over
    /// too: the lowest percentile is the largest debt.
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
        IReadOnlyList<Band> bands,
        CsvStyle style)
        where TResult : PeriodResult
    {
        var labels = PercentileLabels(figures.Select(figure => figure.Label), monthly, inflation, bands);
        var lines = new TableLines(writer, labels, style);
        var values = figures.Select(figure => scenarios.Bands(figure.Figure)).ToArray();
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
                Add(fields, values[figure][row].Nominal, bands, figures[figure].Debt && style.NegativeDebt, style);
            }

            if (inflation)
            {
                for (var figure = 0; figure < figures.Count; figure++)
                {
                    Add(fields, values[figure][row].Real, bands, figures[figure].Debt && style.NegativeDebt, style);
                }
            }

            lines.Row(fields);
        }

        return lines.Rows;
    }

    /// <summary>
    /// Writes the plan's accounts: a row per account per period, in the plan's order, with its name and kind, and with
    /// inflation the same amounts in today's money.
    /// </summary>
    /// <returns>The number of rows written, without the labels.</returns>
    public static int WriteAccounts(
        TextWriter writer, IReadOnlyList<PlanPeriodResult> path, Func<PlanAccount, string> kindOf, bool monthly, bool inflation, int startYear, CsvStyle style)
    {
        var labels = AccountLabels(monthly, inflation);
        var lines = new TableLines(writer, labels, style);
        var fields = new List<string>(labels.Count);
        for (var index = 0; index < path.Count; index++)
        {
            var result = path[index];
            foreach (var account in result.Accounts)
            {
                fields.Clear();
                AddPeriod(fields, index + 1, monthly, startYear);
                fields.Add(account.Account.Name);
                fields.Add(kindOf(account.Account));
                fields.Add(result.Currency.ToString());
                Amount[] amounts = [account.OpeningBalance, account.Deposits, account.Withdrawals, account.Interest, account.ClosingBalance];
                fields.AddRange(amounts.Select(amount => style.Amount(amount.Nominal)));
                if (inflation)
                {
                    fields.AddRange(amounts.Select(amount => style.Amount(amount.Real)));
                }

                lines.Row(fields);
            }
        }

        return lines.Rows;
    }

    /// <summary>The labels of the plan's accounts, in the order <see cref="WriteAccounts"/> writes its columns.</summary>
    public static List<string> AccountLabels(bool monthly, bool inflation)
    {
        string[] money = ["opening_balance", "deposits", "withdrawals", "interest", "closing_balance"];
        var labels = new List<string> { "period", "year" };
        if (monthly)
        {
            labels.Add("month");
        }

        labels.AddRange(["account", "kind", "currency", .. money]);
        if (inflation)
        {
            labels.AddRange(money.Select(label => label + "_real"));
        }

        return labels;
    }

    /// <summary>
    /// Writes the plan's taxes: a row per year, with the income tax, box 3 and with a fiscal partner the partner's income
    /// tax, and with inflation the same in today's money.
    /// </summary>
    /// <param name="writer">Where the table goes.</param>
    /// <param name="years">The plan's path, added up per year.</param>
    /// <param name="partner">Whether the plan has a fiscal partner, whose income tax has columns of its own.</param>
    /// <param name="inflation">Whether to add the amounts in today's money.</param>
    /// <param name="startYear">The calendar year of the first row.</param>
    /// <param name="style">How the fields are written.</param>
    /// <returns>The number of rows written, without the labels.</returns>
    public static int WriteTaxes(
        TextWriter writer, IReadOnlyList<PlanPeriodResult> years, bool partner, bool inflation, int startYear, CsvStyle style)
    {
        var columns = TaxColumns(partner);
        var labels = TaxLabels(partner, inflation);
        var lines = new TableLines(writer, labels, style);
        var fields = new List<string>(labels.Count);
        for (var index = 0; index < years.Count; index++)
        {
            var year = years[index];
            fields.Clear();
            AddPeriod(fields, index + 1, monthly: false, startYear);
            fields.Add(year.Currency.ToString());
            fields.AddRange(columns.Select(column => style.Amount(column.Value(year).Nominal)));
            if (inflation)
            {
                fields.AddRange(columns.Select(column => style.Amount(column.Value(year).Real)));
            }

            lines.Row(fields);
        }

        return lines.Rows;
    }

    /// <summary>The labels of the plan's taxes, in the order <see cref="WriteTaxes"/> writes its columns.</summary>
    public static List<string> TaxLabels(bool partner, bool inflation)
    {
        var columns = TaxColumns(partner);
        var labels = new List<string> { "period", "year", "currency" };
        labels.AddRange(columns.Select(column => column.Label));
        if (inflation)
        {
            labels.AddRange(columns.Select(column => column.Label + "_real"));
        }

        return labels;
    }

    /// <summary>The money columns of the plan's taxes: the income tax, box 3, and with a fiscal partner the partner's income tax.</summary>
    private static List<(string Label, Func<PlanPeriodResult, Amount> Value)> TaxColumns(bool partner)
    {
        var columns = new List<(string Label, Func<PlanPeriodResult, Amount> Value)>();
        columns.AddRange(IncomeTax.Select(column => (column.Label, Of(result => result.IncomeTax, column.Value))));
        columns.AddRange(CapitalTax.Select(column =>
            (column.Label, (Func<PlanPeriodResult, Amount>)(result => result.CapitalTax is { } tax ? column.Value(tax) : default))));
        if (partner)
        {
            columns.AddRange(IncomeTax.Select(column => ("partner_" + column.Label, Of(result => result.PartnerIncomeTax, column.Value))));
        }

        return columns;

        static Func<PlanPeriodResult, Amount> Of(Func<PlanPeriodResult, PlanIncomeTax?> taxOf, Func<PlanIncomeTax, Amount> value) =>
            result => taxOf(result) is { } tax ? value(tax) : default;
    }

    /// <summary>
    /// Writes the plan's milestones: a row each, with the month the expected path reaches it, the months of the minimum
    /// and maximum scenarios, and with random futures the share of them that reach it and when: the median and every
    /// band's edges, over the futures that reach it. A month a path doesn't reach it in is left empty.
    /// </summary>
    /// <returns>The number of rows written, without the labels.</returns>
    public static int WriteMilestones(TextWriter writer, PlanReport report, int startYear, IReadOnlyList<Band> bands, CsvStyle style)
    {
        var scenarios = report.Scenarios;
        var ranges = scenarios is { Minimum: not null, Maximum: not null };
        var futures = scenarios.HasRandomRuns;
        var labels = MilestoneLabels(ranges, futures, bands);
        var lines = new TableLines(writer, labels, style);
        var fields = new List<string>(labels.Count);
        foreach (var outcome in report.Milestones)
        {
            fields.Clear();
            fields.Add(outcome.Id);
            fields.Add(outcome.Name);
            if (report.MonthReached(scenarios.Average, outcome.Id) is { } month)
            {
                AddPeriod(fields, month, monthly: true, startYear);
            }
            else
            {
                fields.AddRange(["", "", ""]);
            }

            if (ranges)
            {
                fields.Add(Optional(report.MonthReached(scenarios.Minimum!, outcome.Id)));
                fields.Add(Optional(report.MonthReached(scenarios.Maximum!, outcome.Id)));
            }

            if (futures)
            {
                fields.Add(style.Rate(outcome.Share));
                if (outcome.Month is { } months)
                {
                    fields.AddRange(Lowest(months, bands).Select(month => Whole((long)Math.Round(month, MidpointRounding.AwayFromZero))));
                }
                else
                {
                    fields.AddRange(Enumerable.Repeat("", 1 + (2 * bands.Count)));
                }
            }

            lines.Row(fields);
        }

        return lines.Rows;

        static string Optional(int? month) => month is { } reached ? Whole(reached) : "";
    }

    /// <summary>
    /// The labels of the plan's milestones, in the order <see cref="WriteMilestones"/> writes its columns: with ranges the
    /// months of the minimum and maximum scenario, and with random futures the share that reaches each and when.
    /// </summary>
    public static List<string> MilestoneLabels(bool ranges, bool futures, IReadOnlyList<Band> bands)
    {
        var labels = new List<string> { "milestone", "name", "period", "year", "month" };
        if (ranges)
        {
            labels.AddRange(["minimum_period", "maximum_period"]);
        }

        if (futures)
        {
            labels.Add("share");
            labels.AddRange(PercentileNames(bands).Select(name => $"period_{name}"));
        }

        return labels;
    }

    /// <summary>The income tax's columns, in their order.</summary>
    private static readonly (string Label, Func<PlanIncomeTax, Amount> Value)[] IncomeTax =
    [
        ("own_income", tax => tax.OwnIncome),
        ("deducted_contributions", tax => tax.DeductedContributions),
        ("taxable_payouts", tax => tax.TaxablePayouts),
        ("imputed_rent", tax => tax.ImputedRent),
        ("deductible_interest", tax => tax.DeductibleInterest),
        ("excess_imputed_rent_deduction", tax => tax.ExcessImputedRentDeduction),
        ("taxable_income", tax => tax.TaxableIncome),
        ("income_tax", tax => tax.Tax),
        ("income_tax_on_own_income", tax => tax.TaxOnOwnIncome),
        ("settlement", tax => tax.Settlement),
    ];

    /// <summary>Box 3's columns, in their order.</summary>
    private static readonly (string Label, Func<PlanCapitalTax, Amount> Value)[] CapitalTax =
    [
        ("capital", tax => tax.Capital),
        ("debts", tax => tax.Debts),
        ("debt_interest", tax => tax.DebtInterest),
        ("capital_return", tax => tax.Return),
        ("taxable_capital", tax => tax.TaxableAmount),
        ("capital_tax", tax => tax.Tax),
        ("losses_carried_forward", tax => tax.LossesCarriedForward),
    ];

    /// <summary>A row's period, its calendar year, and for a monthly row its calendar month.</summary>
    private static void AddPeriod(List<string> fields, int period, bool monthly, int startYear)
    {
        fields.Add(Whole(period));
        fields.Add(Whole(monthly ? startYear + ((period - 1) / 12) : startYear + period - 1));
        if (monthly)
        {
            fields.Add(Whole(((period - 1) % 12) + 1));
        }
    }

    /// <summary>The rows of a path, numbered from 1: a row per result, monthly or yearly as the path is.</summary>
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

    private static void Add(List<string> fields, Percentiles percentiles, IReadOnlyList<Band> bands, bool turnOver, CsvStyle style) =>
        fields.AddRange(Lowest(turnOver ? percentiles.Negated() : percentiles, bands).Select(style.Amount));

    private static decimal Signed(decimal value, bool debt, CsvStyle style) => debt && style.NegativeDebt ? -value : value;

    private static string Whole(long value) => value.ToString(CultureInfo.InvariantCulture);
}

/// <summary>
/// The lines of one table as they're written: its labels, then its rows, each with the columns the run's choice keeps
/// (<see cref="CsvStyle.Columns"/>), so every table keeps or drops its columns the same way. A line left without columns
/// writes nothing, not even its line end, so a table without columns is an empty file. Lines end in '\n' wherever they're
/// written, so a file reads the same on every system.
/// </summary>
internal sealed class TableLines
{
    private readonly TextWriter _writer;
    private readonly CsvStyle _style;

    /// <summary>The positions of the columns written, in their order; <see langword="null"/> for every column.</summary>
    private readonly IReadOnlyList<int>? _kept;

    /// <summary>Starts a table: writes its labels.</summary>
    public TableLines(TextWriter writer, IReadOnlyList<string> labels, CsvStyle style)
    {
        _writer = writer;
        _style = style;
        _kept = style.Columns?.Kept(labels);
        Write(labels);
    }

    /// <summary>The rows written so far, without the labels: none when no column is kept.</summary>
    public int Rows { get; private set; }

    /// <summary>Writes a row, its fields in the order of the labels.</summary>
    public void Row(IReadOnlyList<string> fields)
    {
        if (Write(fields))
        {
            Rows++;
        }
    }

    private bool Write(IReadOnlyList<string> fields)
    {
        if (_kept is { Count: 0 })
        {
            return false;
        }

        var count = _kept?.Count ?? fields.Count;
        for (var index = 0; index < count; index++)
        {
            if (index > 0)
            {
                _writer.Write(_style.Separator);
            }

            _writer.Write(CsvFormat.Field(fields[_kept?[index] ?? index], _style.Separator));
        }

        _writer.Write('\n');
        return true;
    }
}
