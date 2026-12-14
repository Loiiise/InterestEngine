namespace InterestEngine.ConsoleApp.Tests;

// --tax none on a plan. A plan whose net salary is worked out from the gross income, or that has a contribution without
// an amount, needs taxes for them: it runs on rules that tax nothing and says what that means for it. Any other plan has
// its taxes switched off. A plan that needs taxes its file switched off, or a limit on pension deductions its rules
// don't have, is refused with what to do.
public class UntaxedPlanTests : IDisposable
{
    private const string Warning = "--tax none: the plan runs on rules that tax nothing, so ";
    private const string NetSalary = "its net salary is the whole gross income";
    private const string Contribution =
        "the contribution to Lijfrente still pays the room to deduct (jaarruimte) that Netherlands 2026 gives, without the tax benefit";

    private const string DeductionLimit =
        "The setting engines.plan[0].rules[1].yearlyAmount in my-plan.json needs tax rules with a limit on pension deductions " +
        "(jaarruimte): a contribution without an amount pays the most that can be deducted. Give it an amount, or name " +
        "rules that have one, like --tax nl.";

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    /// <summary>The website's example plan with the shared settings and its own, changed.</summary>
    private static SettingsFile PlanFile(Action<SettingsFile> change)
    {
        var file = SettingsFiles.WithEngine(EngineKind.Plan);
        change(file);
        return file;
    }

    /// <summary>The file's plan with blank tax rules, which have no limit on pension deductions.</summary>
    private static void BlankRules(SettingsFile file) => file.PickFigures(file.TaxSettings[0].Name, TaxChoice.Blank());

    /// <summary>The example's net salary as an income of its own, which needs no taxes.</summary>
    private static void OwnIncome(PlanSettings plan)
    {
        plan.NetIncomeFromTaxation = false;
        plan.Incomes = [new() { Name = "Salaris", MonthlyAmount = 3_900m }];
    }

    /// <summary>The example's contribution with an amount of its own, which needs no taxes.</summary>
    private static void OwnAmount(PlanSettings plan) => plan.Rules.OfType<ContributeSetting>().Single().YearlyAmount = 3_000m;

    [Fact]
    public void Tax_none_runs_a_plan_that_needs_taxes_on_rules_that_tax_nothing()
    {
        var expected = Expected.Example(PlanSettings.Example());
        expected.TaxRules = Expected.RulesThatTaxNothing(expected.TaxRules);

        _console.SettingsOf("plan", "--example", "--tax", "none").ShouldBeSettings(expected);
    }

    [Fact]
    public async Task Tax_none_says_what_the_rules_that_tax_nothing_mean_for_the_plan()
    {
        var result = await _console.RunAsync("plan", "--example", "--tax", "none", "--no-tables");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldBe([Warning + NetSalary + ", and " + Contribution + "."]);
        result.OutLines[0].ShouldEndWith(", no taxes.");
    }

    [Fact]
    public async Task A_plan_that_needs_taxes_only_for_its_net_salary_hears_only_of_that()
    {
        _console.Write("my-plan.json", PlanFile(file => OwnAmount(file.Engine<PlanSettings>())).ToJson());

        var result = await _console.RunAsync("plan", "my-plan.json", "--tax", "none", "--no-tables");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldBe([Warning + NetSalary + "."]);
    }

    [Fact]
    public async Task A_plan_that_needs_taxes_only_for_a_contribution_hears_only_of_that()
    {
        _console.Write("my-plan.json", PlanFile(file => OwnIncome(file.Engine<PlanSettings>())).ToJson());

        var result = await _console.RunAsync("plan", "my-plan.json", "--tax", "none", "--no-tables");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.ErrorLines.ShouldBe([Warning + Contribution + "."]);
    }

    [Fact]
    public async Task Tax_none_switches_the_taxes_off_a_plan_that_doesnt_need_them()
    {
        var file = PlanFile(file =>
        {
            OwnIncome(file.Engine<PlanSettings>());
            OwnAmount(file.Engine<PlanSettings>());
        });
        _console.Write("my-plan.json", file.ToJson());
        var expected = SettingsFiles.Imported<PlanSettings>(file);
        expected.Taxed = false;

        var plan = _console.SettingsOf("plan", "my-plan.json", "--tax", "none");
        var result = await _console.RunAsync("plan", "my-plan.json", "--tax", "none", "--no-tables");

        plan.ShouldBeSettings(expected);
        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Error.ShouldBeEmpty();
        result.OutLines[0].ShouldEndWith(", no taxes.");
    }

    [Fact]
    public async Task The_settings_file_of_the_run_keeps_the_rules_that_tax_nothing()
    {
        var first = await _console.RunAsync("plan", "--example", "--tax", "none", "--no-tables", "--save-settings");
        var saved = $"{TestConsole.Prefix}plan-settings.json";

        var read = SettingsFile.Read(_console.Read(saved));
        read.Problem.ShouldBeNull();
        read.File.TaxSettings.Single().BasedOn.ShouldBe(TaxChoice.Blank());
        read.File.TaxSettings.Single().Changed.ShouldBeTrue();
        read.File.Engine<PlanSettings>().Taxed.ShouldBeTrue();
        _console.SettingsOf("plan", "--settings", saved).ShouldRunTheSameAs(_console.SettingsOf("plan", "--example", "--tax", "none"));

        var again = await _console.RunAsync("plan", "--settings", saved, "--no-tables");
        again.Line("Net worth at the end").ShouldBe(first.Line("Net worth at the end"));
    }

    [Fact]
    public async Task Verbose_says_the_run_is_untaxed()
    {
        var result = await _console.RunAsync("plan", "--example", "--tax", "none", "--no-tables", "--verbose");

        result.Error.ShouldContain("The website's example plan with its shared settings: 40 years from 2026, untaxed");
    }

    [Fact]
    public async Task A_plan_whose_file_switched_its_taxes_off_hears_what_needs_them()
    {
        _console.Write("my-plan.json", PlanFile(file => file.Engine<PlanSettings>().Taxed = false).ToJson());

        var result = await _console.RunAsync("plan", "my-plan.json", "--no-tables");

        const string needs =
            " in my-plan.json needs taxes, which are off in the plan: name rules with --tax, like --tax nl, or run it on rules " +
            "that tax nothing with --tax none.";
        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.ErrorLines.ShouldBe(
        [
            "The setting engines.plan[0].netIncomeFromTaxation" + needs,
            "The setting engines.plan[0].rules[1].yearlyAmount" + needs,
        ]);
    }

    [Fact]
    public async Task A_contribution_without_an_amount_needs_rules_with_a_deduction_limit()
    {
        _console.Write("my-plan.json", PlanFile(BlankRules).ToJson());

        var result = await _console.RunAsync("plan", "my-plan.json", "--no-tables");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.ErrorLines.ShouldBe([DeductionLimit]);
    }

    [Fact]
    public async Task Tax_none_on_rules_without_a_deduction_limit_leaves_the_contribution_to_the_refusal()
    {
        _console.Write("my-plan.json", PlanFile(BlankRules).ToJson());

        var result = await _console.RunAsync("plan", "my-plan.json", "--tax", "none", "--no-tables");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.ErrorLines.ShouldBe([Warning + NetSalary + ".", DeductionLimit]);
    }

    [Fact]
    public async Task Help_on_the_plans_tax_explains_the_rules_that_tax_nothing()
    {
        var help = await _console.RunAsync("help", "plan", "--tax");

        help.Out.ShouldContain("rules that tax nothing");
        help.Out.ShouldContain("jaarruimte");
    }
}
