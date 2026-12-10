using System.Globalization;

namespace InterestEngine.ConsoleApp.Tests.TestSupport;

/// <summary>Checks that a CSV table holds a path of the report, every value rounded once as the CSV writes it.</summary>
internal static class Cells
{
    /// <summary>
    /// The names of a figure's percentile columns, from the lowest percentile to the highest: the low edges from the widest
    /// band in, the median, then the high edges outwards. The standard bands give p10_0, p25_0, median, p75_0, p90_0.
    /// </summary>
    public static IReadOnlyList<string> PercentileNames(IReadOnlyList<Band> bands) =>
        [.. bands.OrderDescending().Select(band => Name(band.Lower)), "median", .. bands.Order().Select(band => Name(band.Upper))];

    /// <summary>A percentile's name: p, its whole part, an _ and its decimals, one at least: p10_0, p2_5, p0_05.</summary>
    public static string Name(decimal percentile) => "p" + percentile.ToString("0.0#", CultureInfo.InvariantCulture).Replace('.', '_');

    /// <summary>The money every result has, by its label.</summary>
    public static Dictionary<string, Func<TResult, Amount>> Common<TResult>()
        where TResult : PeriodResult => new()
        {
            ["opening_balance"] = result => result.OpeningBalance,
            ["adjustment"] = result => result.Adjustment,
            ["interest"] = result => result.Interest,
            ["closing_balance"] = result => result.ClosingBalance,
            ["total_adjustments"] = result => result.TotalAdjustments,
            ["total_interest"] = result => result.TotalInterest,
        };

    /// <summary>The labels of the money every result has, in their order.</summary>
    public static readonly string[] CommonLabels =
        ["opening_balance", "adjustment", "interest", "closing_balance", "total_adjustments", "total_interest"];

    /// <summary>Checks the amounts of every row, and their twins in today's money when <paramref name="real"/>.</summary>
    public static void ShouldHoldAmounts<TResult>(
        this CsvTable table, IReadOnlyList<TResult> path, IReadOnlyDictionary<string, Func<TResult, Amount>> amounts, bool real = false)
    {
        table.Rows.Count.ShouldBe(path.Count);
        for (var row = 0; row < path.Count; row++)
        {
            foreach (var (label, value) in amounts)
            {
                table[row, label].ShouldBe(Expected.Cents(value(path[row]).Nominal), $"{label} in row {row + 1}");
                if (real)
                {
                    table[row, label + "_real"].ShouldBe(Expected.Cents(value(path[row]).Real), $"{label}_real in row {row + 1}");
                }
            }
        }
    }

    /// <summary>Checks the rates of every row: the interest rate, and with inflation its rate, the real rate and the price index.</summary>
    public static void ShouldHoldRates<TResult>(this CsvTable table, IReadOnlyList<TResult> path, bool inflation = false)
        where TResult : PeriodResult
    {
        table.Rows.Count.ShouldBe(path.Count);
        for (var row = 0; row < path.Count; row++)
        {
            table[row, "interest_rate"].ShouldBe(Expected.Rate(path[row].InterestRate), $"interest_rate in row {row + 1}");
            if (inflation)
            {
                table[row, "inflation_rate"].ShouldBe(Expected.Rate(path[row].InflationRate), $"inflation_rate in row {row + 1}");
                table[row, "real_interest_rate"].ShouldBe(Expected.Rate(path[row].RealInterestRate), $"real_interest_rate in row {row + 1}");
                table[row, "price_index"].ShouldBe(Expected.Rate(path[row].PriceIndex), $"price_index in row {row + 1}");
            }
        }
    }

    /// <summary>Checks period, year, month and currency of monthly rows: the month of the calculation, the calendar year and month.</summary>
    public static void ShouldHoldMonths(this CsvTable table, int months, int startYear = Expected.ThisYear)
    {
        table.Rows.Count.ShouldBe(months);
        for (var row = 0; row < months; row++)
        {
            table[row, "period"].ShouldBe(Number(row + 1));
            table[row, "year"].ShouldBe(Number(startYear + (row / 12)));
            table[row, "month"].ShouldBe(Number((row % 12) + 1));
            table[row, "currency"].ShouldBe("EUR");
        }
    }

    /// <summary>Checks period, year and currency of yearly rows, which have no month.</summary>
    public static void ShouldHoldYears(this CsvTable table, int years, int startYear = Expected.ThisYear)
    {
        table.Header.ShouldNotContain("month");
        table.Rows.Count.ShouldBe(years);
        for (var row = 0; row < years; row++)
        {
            table[row, "period"].ShouldBe(Number(row + 1));
            table[row, "year"].ShouldBe(Number(startYear + row));
            table[row, "currency"].ShouldBe("EUR");
        }
    }

    /// <summary>
    /// Checks a percentiles file: a row per recorded period, with period, year (and month for a monthly engine), then
    /// P10 to P90 of each figure under its column's label, and with inflation the same again in today's money.
    /// </summary>
    public static void ShouldHoldPercentiles<TResult>(
        this CsvTable table, ScenarioReport<TResult> scenarios, bool monthly, bool real, params (string Label, Figure<TResult> Figure)[] figures)
        where TResult : PeriodResult =>
        table.ShouldHoldPercentiles(scenarios, monthly, real, Band.Standard, figures);

    /// <summary>
    /// Checks a percentiles file with the bands asked for: the median and each band's edges of every figure, from the
    /// lowest percentile to the highest, and with inflation the same again in today's money.
    /// </summary>
    public static void ShouldHoldPercentiles<TResult>(
        this CsvTable table,
        ScenarioReport<TResult> scenarios,
        bool monthly,
        bool real,
        IReadOnlyList<Band> bands,
        params (string Label, Figure<TResult> Figure)[] figures)
        where TResult : PeriodResult
    {
        var names = PercentileNames(bands);
        List<string> header = ["period", "year", .. monthly ? new[] { "month" } : [], "currency"];
        header.AddRange(figures.SelectMany(figure => names.Select(name => $"{figure.Label}_{name}")));
        if (real)
        {
            header.AddRange(figures.SelectMany(figure => names.Select(name => $"{figure.Label}_real_{name}")));
        }

        table.Header.ShouldBe(header);
        var recorded = scenarios.RecordedPeriods;
        table.Rows.Count.ShouldBe(recorded.Count);
        for (var row = 0; row < recorded.Count; row++)
        {
            var period = recorded[row];
            table[row, "period"].ShouldBe(Number(period));
            table[row, "year"].ShouldBe(Number(Expected.ThisYear + (monthly ? (period - 1) / 12 : period - 1)));
            if (monthly)
            {
                table[row, "month"].ShouldBe(Number(((period - 1) % 12) + 1));
            }

            foreach (var (label, figure) in figures)
            {
                var percentiles = scenarios.Bands(figure)[row];
                ShouldHold(table, row, label, percentiles.Nominal, bands);
                if (real)
                {
                    ShouldHold(table, row, label + "_real", percentiles.Real, bands);
                }
            }
        }
    }

    /// <summary>Checks P10 to P90 of one figure in a row.</summary>
    public static void ShouldHold(CsvTable table, int row, string label, Percentiles percentiles)
    {
        table[row, label + "_p10_0"].ShouldBe(Expected.Cents(percentiles.P10), $"{label}_p10_0 in row {row + 1}");
        table[row, label + "_p25_0"].ShouldBe(Expected.Cents(percentiles.P25), $"{label}_p25_0 in row {row + 1}");
        table[row, label + "_median"].ShouldBe(Expected.Cents(percentiles.Median), $"{label}_median in row {row + 1}");
        table[row, label + "_p75_0"].ShouldBe(Expected.Cents(percentiles.P75), $"{label}_p75_0 in row {row + 1}");
        table[row, label + "_p90_0"].ShouldBe(Expected.Cents(percentiles.P90), $"{label}_p90_0 in row {row + 1}");
    }

    /// <summary>Checks the median and every band's edges of one figure in a row.</summary>
    public static void ShouldHold(CsvTable table, int row, string label, Percentiles percentiles, IReadOnlyList<Band> bands)
    {
        table[row, label + "_median"].ShouldBe(Expected.Cents(percentiles.Median), $"{label}_median in row {row + 1}");
        foreach (var band in bands)
        {
            var low = $"{label}_{Name(band.Lower)}";
            var high = $"{label}_{Name(band.Upper)}";
            table[row, low].ShouldBe(Expected.Cents(percentiles[band].Low), $"{low} in row {row + 1}");
            table[row, high].ShouldBe(Expected.Cents(percentiles[band].High), $"{high} in row {row + 1}");
        }
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
