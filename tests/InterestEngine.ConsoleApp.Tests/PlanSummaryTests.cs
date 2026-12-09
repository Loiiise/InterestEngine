using System.Globalization;

namespace InterestEngine.ConsoleApp.Tests;

// The plan's summary: the plan in words, net worth at the end with its range and in today's money, when each milestone
// comes, the taxes over the years, the files; with random futures how many reach each milestone; and what --verbose
// says was read.
public class PlanSummaryTests : IDisposable
{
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

    private static string Month(int month) =>
        new DateTime(Expected.ThisYear, 1, 1).AddMonths(month - 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    private static string Range(decimal first, decimal second) =>
        $"{Expected.Money(Math.Min(first, second))} to {Expected.Money(Math.Max(first, second))}";

    [Fact]
    public async Task The_example_says_its_plan_net_worth_milestones_taxes_and_files()
    {
        var report = await Report(Example());
        var scenarios = report.Scenarios;

        var result = await _console.RunAsync("plan", "--example");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines[0].ShouldBe("Plan in EUR: 40 years from January 2026. Inflation 0.2% to 4.4%. Taxed: Netherlands 2026.");

        var worth = result.Line("Net worth at the end");
        worth.ShouldContain(Expected.Money(scenarios.Average[^1].ClosingBalance.Nominal));
        worth.ShouldContain(Range(scenarios.Minimum![^1].ClosingBalance.Nominal, scenarios.Maximum![^1].ClosingBalance.Nominal));
        result.Line("in today's money").ShouldContain(Expected.Money(scenarios.Average[^1].ClosingBalance.Real));

        foreach (var milestone in report.Milestones)
        {
            var expected = report.MonthReached(scenarios.Average, milestone.Id)!.Value;
            var low = report.MonthReached(scenarios.Minimum, milestone.Id)!.Value;
            var high = report.MonthReached(scenarios.Maximum, milestone.Id)!.Value;
            var line = result.Line(milestone.Name);
            line.ShouldContain(Month(expected));
            line.ShouldContain($"{Month(Math.Min(low, high))} to {Month(Math.Max(low, high))}");
        }

        result.Line("Taxes over 40 years").ShouldContain(Expected.Money(report.TotalTaxes.Nominal.Median));
        result.Out.ShouldContain("Wrote 10 files");
        Text.Words(result.Out).ShouldEndWith(Text.Disclaimer);
    }

    [Fact]
    public async Task Random_futures_say_how_many_reach_each_milestone_and_when_most_likely()
    {
        var report = await Report(Example(runs: 20));

        var result = await _console.RunAsync("plan", "--example", "--runs", "20", "--no-tables");

        result.OutLines[1].ShouldBe("20 random futures, seed 42.");
        result.Line("Net worth at the end").ShouldContain(Expected.Money(report.FinalNetWorth.Nominal.Median));
        foreach (var outcome in report.Milestones)
        {
            var line = result.Line(outcome.Name);
            var share = Math.Round(outcome.Share * 100m, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
            line.ShouldContain($"in {share}% of the futures");
            line.ShouldContain(Month((int)Math.Round(outcome.Month!.Value.Median, MidpointRounding.AwayFromZero)));
        }
    }

    [Fact]
    public async Task An_untaxed_plan_says_so_and_has_no_taxes_line()
    {
        var result = await _console.RunAsync("plan", "--example", "--tax", "none", "--no-tables");

        result.OutLines[0].ShouldBe("Plan in EUR: 40 years from January 2026. Inflation 0.2% to 4.4%, no taxes.");
        result.Out.ShouldNotContain("Taxes over");
    }

    [Fact]
    public async Task Verbose_says_what_was_read()
    {
        var result = await _console.RunAsync("plan", "--example", "--no-tables", "--verbose");

        result.Error.ShouldContain("The website's example plan with its shared settings: 40 years from 2026, taxed (Netherlands 2026)");
    }

    [Fact]
    public async Task Verbose_names_the_file_it_read()
    {
        _console.Write("my-plan.json", SettingsFile.Examples().Only([SettingsPart.Plan]).ToJson());

        var result = await _console.RunAsync("plan", "my-plan.json", "--no-tables", "--verbose");

        result.Error.ShouldContain("The plan from my-plan.json with the website's shared settings: 40 years from 2026, taxed (Netherlands 2026)");
    }
}
