using System.Globalization;
using InterestEngine.Plan;

namespace InterestEngine.ConsoleApp.Tests;

// The plan's files: the example's ten; the plan's columns, with each cell the report's; its accounts, a row per account per
// month; its taxes, a row per year; its milestones; the percentiles of net worth; an untaxed plan's; --yearly; -o -.
public class PlanOutputTests : IDisposable
{
    private const string File = TestConsole.Prefix + "plan";

    private const string Header =
        "period;year;month;currency;opening_balance;adjustment;interest;closing_balance;total_adjustments;total_interest;" +
        "income;expenses;taxes;home_value;cash_opening_balance;cash_adjustment;cash_interest;cash_closing_balance;" +
        "interest_rate;inflation_rate;real_interest_rate;price_index;" +
        "opening_balance_real;adjustment_real;interest_real;closing_balance_real;total_adjustments_real;total_interest_real;" +
        "income_real;expenses_real;taxes_real;home_value_real;cash_opening_balance_real;cash_adjustment_real;cash_interest_real;" +
        "cash_closing_balance_real;milestones";

    private const string AccountsHeader =
        "period;year;month;account;kind;currency;opening_balance;deposits;withdrawals;interest;closing_balance;" +
        "opening_balance_real;deposits_real;withdrawals_real;interest_real;closing_balance_real";

    private static readonly string[] IncomeTaxLabels =
    [
        "own_income", "deducted_contributions", "taxable_payouts", "imputed_rent", "deductible_interest", "excess_imputed_rent_deduction",
        "taxable_income", "income_tax", "income_tax_on_own_income", "settlement",
    ];

    private static readonly string[] CapitalTaxLabels =
        ["capital", "debts", "debt_interest", "capital_return", "taxable_capital", "capital_tax", "losses_carried_forward"];

    private static readonly string[] ExampleKinds = ["pot", "pot", "loan", "pension", "mortgage", "mortgage"];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    private static PlanSettings Example(int runs = 0)
    {
        var settings = Expected.Example(PlanSettings.Example());
        if (runs > 0)
        {
            settings.Scenarios.IncludeRandomRuns = true;
            settings.Scenarios.Runs = runs;
        }

        return settings;
    }

    private static Task<PlanReport> Report(PlanSettings settings) =>
        PlanRunner.RunAsync(settings, options: new RunnerOptions { CheckLimits = false }, cancellationToken: TestContext.Current.CancellationToken);

    private static Dictionary<string, Func<PlanPeriodResult, Amount>> Amounts(bool taxed = true)
    {
        var amounts = Cells.Common<PlanPeriodResult>();
        amounts["income"] = result => result.Income;
        amounts["expenses"] = result => result.Expenses;
        if (taxed)
        {
            amounts["taxes"] = result => result.Taxes;
        }

        amounts["home_value"] = result => result.HomeValue;
        amounts["cash_opening_balance"] = result => result.Cash.OpeningBalance;
        amounts["cash_adjustment"] = result => result.Cash.Adjustment;
        amounts["cash_interest"] = result => result.Cash.Interest;
        amounts["cash_closing_balance"] = result => result.Cash.ClosingBalance;
        return amounts;
    }

    private static Dictionary<string, Func<PlanIncomeTax, Amount>> IncomeTaxAmounts() => new()
    {
        ["own_income"] = tax => tax.OwnIncome,
        ["deducted_contributions"] = tax => tax.DeductedContributions,
        ["taxable_payouts"] = tax => tax.TaxablePayouts,
        ["imputed_rent"] = tax => tax.ImputedRent,
        ["deductible_interest"] = tax => tax.DeductibleInterest,
        ["excess_imputed_rent_deduction"] = tax => tax.ExcessImputedRentDeduction,
        ["taxable_income"] = tax => tax.TaxableIncome,
        ["income_tax"] = tax => tax.Tax,
        ["income_tax_on_own_income"] = tax => tax.TaxOnOwnIncome,
        ["settlement"] = tax => tax.Settlement,
    };

    private static Dictionary<string, Func<PlanCapitalTax, Amount>> CapitalTaxAmounts() => new()
    {
        ["capital"] = tax => tax.Capital,
        ["debts"] = tax => tax.Debts,
        ["debt_interest"] = tax => tax.DebtInterest,
        ["capital_return"] = tax => tax.Return,
        ["taxable_capital"] = tax => tax.TaxableAmount,
        ["capital_tax"] = tax => tax.Tax,
        ["losses_carried_forward"] = tax => tax.LossesCarriedForward,
    };

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Milestones(PlanPeriodResult result) => string.Join('|', result.Milestones.Select(milestone => milestone.Name));

    [Fact]
    public async Task The_example_writes_its_plan_accounts_and_taxes_per_scenario_and_its_milestones()
    {
        var result = await _console.RunAsync("plan", "--example");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        _console.Files().ShouldBe(
        [
            $"{File}-accounts-maximum.csv",
            $"{File}-accounts-minimum.csv",
            $"{File}-accounts.csv",
            $"{File}-maximum.csv",
            $"{File}-milestones.csv",
            $"{File}-minimum.csv",
            $"{File}-taxes-maximum.csv",
            $"{File}-taxes-minimum.csv",
            $"{File}-taxes.csv",
            $"{File}.csv",
        ]);
    }

    [Fact]
    public async Task The_plans_table_holds_the_expected_path_with_its_milestones()
    {
        var report = await Report(Example());

        await _console.RunAsync("plan", "--example");

        var table = _console.Table($"{File}.csv");
        string.Join(';', table.Header).ShouldBe(Header);
        table.ShouldHoldMonths(480);
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts(), real: true);
        table.ShouldHoldRates(report.Scenarios.Average, inflation: true);
        table.Column("milestones").ShouldBe([.. report.Scenarios.Average.Select(Milestones)]);
        table.Column("milestones").ShouldContain("Spaardoel|Huis gekocht");
    }

    [Fact]
    public async Task The_minimum_and_maximum_hold_their_scenarios()
    {
        var report = await Report(Example());

        await _console.RunAsync("plan", "--example");

        _console.Table($"{File}-minimum.csv").ShouldHoldAmounts(report.Scenarios.Minimum!, Amounts(), real: true);
        _console.Table($"{File}-maximum.csv").ShouldHoldAmounts(report.Scenarios.Maximum!, Amounts(), real: true);
    }

    [Fact]
    public async Task The_accounts_file_has_a_row_per_account_per_month()
    {
        var report = await Report(Example());
        var path = report.Scenarios.Average;

        await _console.RunAsync("plan", "--example");

        var table = _console.Table($"{File}-accounts.csv");
        string.Join(';', table.Header).ShouldBe(AccountsHeader);
        var accounts = path[0].Accounts.Count;
        accounts.ShouldBe(ExampleKinds.Length);
        table.Rows.Count.ShouldBe(path.Count * accounts);
        for (var month = 0; month < path.Count; month++)
        {
            for (var index = 0; index < accounts; index++)
            {
                var row = (month * accounts) + index;
                var account = path[month].Accounts[index];
                table[row, "period"].ShouldBe(Number(month + 1));
                table[row, "year"].ShouldBe(Number(Expected.ThisYear + (month / 12)));
                table[row, "month"].ShouldBe(Number((month % 12) + 1));
                table[row, "account"].ShouldBe(account.Account.Name);
                table[row, "kind"].ShouldBe(ExampleKinds[index]);
                table[row, "currency"].ShouldBe("EUR");
                foreach (var (label, value) in new (string, Amount)[]
                {
                    ("opening_balance", account.OpeningBalance), ("deposits", account.Deposits), ("withdrawals", account.Withdrawals),
                    ("interest", account.Interest), ("closing_balance", account.ClosingBalance),
                })
                {
                    table[row, label].ShouldBe(Expected.Cents(value.Nominal), $"{label} in row {row + 1}");
                    table[row, label + "_real"].ShouldBe(Expected.Cents(value.Real), $"{label}_real in row {row + 1}");
                }
            }
        }

        table.Column("account").Take(accounts).ShouldBe(["Spaarrekening", "Beleggingen", "Autolening", "Lijfrente", "Bank", "Familielening"]);
    }

    [Fact]
    public async Task The_taxes_file_has_a_row_per_year()
    {
        var report = await Report(Example());
        var years = ScenarioReport<PlanPeriodResult>.Yearly(report.Scenarios.Average, Period.Month);

        await _console.RunAsync("plan", "--example");

        var table = _console.Table($"{File}-taxes.csv");
        List<string> header = ["period", "year", "currency", .. IncomeTaxLabels, .. CapitalTaxLabels];
        header.AddRange([.. IncomeTaxLabels.Concat(CapitalTaxLabels).Select(label => label + "_real")]);
        table.Header.ShouldBe(header);
        table.Rows.Count.ShouldBe(40);
        for (var row = 0; row < years.Count; row++)
        {
            table[row, "period"].ShouldBe(Number(row + 1));
            table[row, "year"].ShouldBe(Number(Expected.ThisYear + row));
            table[row, "currency"].ShouldBe("EUR");
            foreach (var (label, value) in IncomeTaxAmounts())
            {
                table[row, label].ShouldBe(Expected.Cents(value(years[row].IncomeTax!).Nominal), $"{label} in row {row + 1}");
                table[row, label + "_real"].ShouldBe(Expected.Cents(value(years[row].IncomeTax!).Real), $"{label}_real in row {row + 1}");
            }

            foreach (var (label, value) in CapitalTaxAmounts())
            {
                table[row, label].ShouldBe(Expected.Cents(value(years[row].CapitalTax!).Nominal), $"{label} in row {row + 1}");
                table[row, label + "_real"].ShouldBe(Expected.Cents(value(years[row].CapitalTax!).Real), $"{label}_real in row {row + 1}");
            }
        }
    }

    [Fact]
    public async Task The_milestones_file_has_a_row_each_with_the_month_of_every_scenario()
    {
        var report = await Report(Example());

        await _console.RunAsync("plan", "--example");

        var table = _console.Table($"{File}-milestones.csv");
        table.Header.ShouldBe(["milestone", "name", "period", "year", "month", "minimum_period", "maximum_period"]);
        table.Rows.Count.ShouldBe(report.Milestones.Count);
        for (var row = 0; row < report.Milestones.Count; row++)
        {
            var milestone = report.Milestones[row];
            var month = report.MonthReached(report.Scenarios.Average, milestone.Id)!.Value;
            table[row, "milestone"].ShouldBe(milestone.Id);
            table[row, "name"].ShouldBe(milestone.Name);
            table[row, "period"].ShouldBe(Number(month));
            table[row, "year"].ShouldBe(Number(Expected.ThisYear + ((month - 1) / 12)));
            table[row, "month"].ShouldBe(Number(((month - 1) % 12) + 1));
            table[row, "minimum_period"].ShouldBe(Number(report.MonthReached(report.Scenarios.Minimum!, milestone.Id)!.Value));
            table[row, "maximum_period"].ShouldBe(Number(report.MonthReached(report.Scenarios.Maximum!, milestone.Id)!.Value));
        }

        table.Column("milestone").ShouldBe(["goal", "house"]);
    }

    [Fact]
    public async Task An_untaxed_plan_has_no_taxes_column_or_file()
    {
        // The example needs taxes for its net salary and its contribution, so --tax none runs it on rules that tax nothing.
        var settings = Example();
        settings.TaxRules = Expected.RulesThatTaxNothing(settings.TaxRules);
        var report = await Report(settings);

        await _console.RunAsync("plan", "--example", "--tax", "none");

        _console.Files().ShouldNotContain(file => file.Contains("-taxes", StringComparison.Ordinal));
        var table = _console.Table($"{File}.csv");
        table.Header.ShouldNotContain("taxes");
        table.Header.ShouldNotContain("taxes_real");
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts(taxed: false), real: true);
    }

    [Fact]
    public async Task Random_futures_add_the_percentiles_of_net_worth_and_of_the_milestones()
    {
        var report = await Report(Example(runs: 100));

        await _console.RunAsync("plan", "--example", "--runs", "100");

        _console.Table($"{File}-percentiles.csv")
            .ShouldHoldPercentiles(report.Scenarios, monthly: true, real: true, ("closing_balance", PlanReport.NetWorth));

        var milestones = _console.Table($"{File}-milestones.csv");
        milestones.Header.ShouldBe(
        [
            "milestone", "name", "period", "year", "month", "minimum_period", "maximum_period",
            "share", "period_p10_0", "period_p25_0", "period_median", "period_p75_0", "period_p90_0",
        ]);
        for (var row = 0; row < report.Milestones.Count; row++)
        {
            var outcome = report.Milestones[row];
            milestones[row, "share"].ShouldBe(Expected.Rate(outcome.Share));
            var months = outcome.Month!;
            milestones[row, "period_p10_0"].ShouldBe(Number((int)Math.Round(months.P10, MidpointRounding.AwayFromZero)));
            milestones[row, "period_median"].ShouldBe(Number((int)Math.Round(months.Median, MidpointRounding.AwayFromZero)));
            milestones[row, "period_p90_0"].ShouldBe(Number((int)Math.Round(months.P90, MidpointRounding.AwayFromZero)));
        }
    }

    [Fact]
    public async Task Yearly_rows_add_up_each_year_of_the_plan_and_of_its_accounts()
    {
        var report = await Report(Example());
        var years = ScenarioReport<PlanPeriodResult>.Yearly(report.Scenarios.Average, Period.Month);

        await _console.RunAsync("plan", "--example", "--yearly");

        var table = _console.Table($"{File}.csv");
        table.ShouldHoldYears(40);
        table.ShouldHoldAmounts(years, Amounts(), real: true);
        table.Column("milestones").ShouldBe([.. years.Select(Milestones)]);

        var accounts = _console.Table($"{File}-accounts.csv");
        accounts.Header.ShouldNotContain("month");
        accounts.Rows.Count.ShouldBe(40 * ExampleKinds.Length);
        accounts[ExampleKinds.Length, "period"].ShouldBe("2");
        accounts[ExampleKinds.Length, "closing_balance"].ShouldBe(Expected.Cents(years[1].Accounts[0].ClosingBalance.Nominal));
        accounts[ExampleKinds.Length, "deposits"].ShouldBe(Expected.Cents(years[1].Accounts[0].Deposits.Nominal));
    }

    [Fact]
    public async Task The_plans_table_goes_to_standard_output_with_a_dash()
    {
        var result = await _console.RunAsync("plan", "--example", "-o", "-");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines.Count.ShouldBe(481);
        result.OutLines[0].ShouldBe(Header);
        result.Error.ShouldContain("Plan in EUR");
        _console.Files().ShouldBeEmpty();
    }
}
