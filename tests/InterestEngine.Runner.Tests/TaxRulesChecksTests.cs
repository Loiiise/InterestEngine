namespace InterestEngine.Runner.Tests;

// The checks on tax rules as plain values. Every issue they report is something ToTaxSystem rejects too, so a page catches
// it first, at the field it belongs to. The joint checks catch what a plan's household box 3 rejects.
public class TaxRulesChecksTests
{
    public static TheoryData<RulesCase> Faults =>
    [
        // Lists, rules and brackets that are missing.
        new RulesCase("no list of savings rules", r => r.Savings = null!, new("TaxRules.Savings", IssueKind.Required)),
        new RulesCase("a missing own-home rule", r => r.OwnHome[0] = null!, new("TaxRules.OwnHome[0]", IssueKind.Required)),
        new RulesCase("no brackets of an income tax", r => r.IncomeTax[0].Brackets = null!, new("TaxRules.IncomeTax[0].Brackets", IssueKind.Required)),
        new RulesCase("a missing bracket", r => r.IncomeTax[0].Brackets[1] = null!, new("TaxRules.IncomeTax[0].Brackets[1]", IssueKind.Required)),
        new RulesCase("no credits list", r => r.IncomeTax[0].Credits = null!, new("TaxRules.IncomeTax[0].Credits", IssueKind.Required)),
        new RulesCase("no indexation", r => r.AmountsIndexation = null!, new("TaxRules.AmountsIndexation", IssueKind.Required)),

        // Brackets.
        new RulesCase("a first bracket above 0", r => r.IncomeTax[0].Brackets[0].From = 100m, new("TaxRules.IncomeTax[0].Brackets[0].From", IssueKind.MustStartAtZero)),
        new RulesCase("a bracket that doesn't rise", r => r.IncomeTax[0].Brackets[2].From = 38_883m, new("TaxRules.IncomeTax[0].Brackets[2].From", IssueKind.MustRise)),
        new RulesCase("an income tax rate above 1", r => r.IncomeTax[0].Brackets[1].Rate = 1.5m, new("TaxRules.IncomeTax[0].Brackets[1].Rate", IssueKind.MustBeAtMost, 1m)),
        new RulesCase("a negative income tax rate", r => r.IncomeTaxFromStatePensionAge[0].Brackets[0].Rate = -0.1m, new("TaxRules.IncomeTaxFromStatePensionAge[0].Brackets[0].Rate", IssueKind.MustBeAtLeast, 0m)),

        // Income tax rules.
        new RulesCase("a first year before 1", r => r.IncomeTax[0].FromYear = 0, new("TaxRules.IncomeTax[0].FromYear", IssueKind.MustBeAtLeast, 1m)),
        new RulesCase("a last year before 1", r => r.IncomeTax[0].UntilYear = 0, new("TaxRules.IncomeTax[0].UntilYear", IssueKind.MustBeAtLeast, 1m)),
        new RulesCase("income tax rules that overlap", r => r.IncomeTax.Add(new IncomeTaxData { FromYear = 2030, Brackets = [new BracketData { Rate = 0.3m }] }), new("TaxRules.IncomeTax[1]", IssueKind.Overlaps)),
        new RulesCase("a negative credit", r => r.IncomeTax[0].Credits[0].Amount = -1m, new("TaxRules.IncomeTax[0].Credits[0].Amount", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a credit basis that isn't defined", r => r.IncomeTax[0].Credits[0].Basis = (TaxCreditBasis)9, new("TaxRules.IncomeTax[0].Credits[0].Basis", IssueKind.NotDefined)),
        new RulesCase("a contribution rate above 1", r => r.IncomeTax[0].Contributions.Add(Contribution(rate: 1.5m)), new("TaxRules.IncomeTax[0].Contributions[0].Brackets[0].Rate", IssueKind.MustBeAtMost, 1m)),
        new RulesCase("a deductible share above 1", r => r.IncomeTax[0].Contributions.Add(Contribution(share: 1.5m)), new("TaxRules.IncomeTax[0].Contributions[0].DeductibleShare", IssueKind.MustBeAtMost, 1m)),
        new RulesCase("a negative deductible share", r => r.IncomeTax[0].Contributions.Add(Contribution(share: -0.5m)), new("TaxRules.IncomeTax[0].Contributions[0].DeductibleShare", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a negative income deduction", r => r.IncomeTax[0].IncomeDeductions.Add(new IncomeDeductionData { Amount = -1m }), new("TaxRules.IncomeTax[0].IncomeDeductions[0].Amount", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("an income deduction without brackets", r => r.IncomeTax[0].IncomeDeductions.Add(new IncomeDeductionData { Brackets = null! }), new("TaxRules.IncomeTax[0].IncomeDeductions[0].Brackets", IssueKind.Required)),

        // The own home.
        new RulesCase("own-home rules that overlap", r => r.OwnHome[1].FromYear = 2026, new("TaxRules.OwnHome[1]", IssueKind.Overlaps)),
        new RulesCase("own-home years that end before they start", r => r.OwnHome[1].FromYear = 2030, new("TaxRules.OwnHome[1]", IssueKind.YearsReversed)),
        new RulesCase("a negative imputed rent", r => r.OwnHome[0].ImputedRent[0].Rate = -0.01m, new("TaxRules.OwnHome[0].ImputedRent[0].Rate", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a Hillen share above 1", r => r.OwnHome[0].ExcessImputedRentDeduction = 1.5m, new("TaxRules.OwnHome[0].ExcessImputedRentDeduction", IssueKind.MustBeAtMost, 1m)),
        new RulesCase("a maximum deduction rate above 1", r => r.OwnHome[0].MaximumDeductionRate = 1.5m, new("TaxRules.OwnHome[0].MaximumDeductionRate", IssueKind.MustBeAtMost, 1m)),

        // Taxes on capital.
        new RulesCase("a base that isn't defined", r => r.Savings[0].Base = (CapitalTaxBase)9, new("TaxRules.Savings[0].Base", IssueKind.NotDefined)),
        new RulesCase("a negative allowance", r => r.Savings[0].Allowance = -1m, new("TaxRules.Savings[0].Allowance", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a capital tax rate above 1", r => r.Investments[1].Brackets[1].Rate = 1.5m, new("TaxRules.Investments[1].Brackets[1].Rate", IssueKind.MustBeAtMost, 1m)),
        new RulesCase("a negative deemed return", r => r.Savings[0].DeemedReturn[0].Rate = -0.01m, new("TaxRules.Savings[0].DeemedReturn[0].Rate", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a deemed return base without a deemed return", r => r.Savings[0].DeemedReturn.Clear(), new("TaxRules.Savings[0].DeemedReturn", IssueKind.Required)),
        new RulesCase("a deemed return on another base", r => r.Savings[1].DeemedReturn.Add(new BracketData { Rate = 0.01m }), new("TaxRules.Savings[1].DeemedReturn", IssueKind.NotUsedByBase)),
        new RulesCase("counter-evidence on another base", r => r.Savings[1].CounterEvidence = true, new("TaxRules.Savings[1].CounterEvidence", IssueKind.NotUsedByBase)),
        new RulesCase("losses carried forward on a deemed return", r => r.Savings[0].CarryForwardLosses = true, new("TaxRules.Savings[0].CarryForwardLosses", IssueKind.NotUsedByBase)),
        new RulesCase("a loss threshold on a deemed return", r => r.Savings[0].LossThreshold = 100m, new("TaxRules.Savings[0].LossThreshold", IssueKind.NotUsedByBase)),
        new RulesCase("a negative loss threshold", r => r.Savings[1].LossThreshold = -1m, new("TaxRules.Savings[1].LossThreshold", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("capital tax years that end before they start", r => r.RealEstate[0].FromYear = 2030, new("TaxRules.RealEstate[0]", IssueKind.YearsReversed)),

        // Debts.
        new RulesCase("debt rules that overlap", r => r.Debts[1].FromYear = 2028, new("TaxRules.Debts[1]", IssueKind.Overlaps)),
        new RulesCase("a negative debt threshold", r => r.Debts[0].Threshold = -1m, new("TaxRules.Debts[0].Threshold", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a negative deemed return on debts", r => r.Debts[0].DeemedReturn = -0.01m, new("TaxRules.Debts[0].DeemedReturn", IssueKind.MustBeAtLeast, 0m)),

        // The deduction formula.
        new RulesCase("a deduction rate above 1", r => r.PensionDeductionLimit!.Rate = 1.5m, new("TaxRules.PensionDeductionLimit.Rate", IssueKind.MustBeAtMost, 1m)),
        new RulesCase("a negative deduction rate", r => r.PensionDeductionLimit!.Rate = -0.1m, new("TaxRules.PensionDeductionLimit.Rate", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a negative fixed deduction", r => r.PensionDeductionLimit!.Amount = -1m, new("TaxRules.PensionDeductionLimit.Amount", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a negative income cap", r => r.PensionDeductionLimit!.IncomeCap = -1m, new("TaxRules.PensionDeductionLimit.IncomeCap", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a negative franchise", r => r.PensionDeductionLimit!.Franchise = -1m, new("TaxRules.PensionDeductionLimit.Franchise", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a negative accrual factor", r => r.PensionDeductionLimit!.AccrualFactor = -1m, new("TaxRules.PensionDeductionLimit.AccrualFactor", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a negative minimum", r => r.PensionDeductionLimit!.Minimum = -1m, new("TaxRules.PensionDeductionLimit.Minimum", IssueKind.MustBeAtLeast, 0m)),
        new RulesCase("a maximum below the minimum", r => { r.PensionDeductionLimit!.Minimum = 1_000m; r.PensionDeductionLimit.Maximum = 500m; }, new("TaxRules.PensionDeductionLimit.Maximum", IssueKind.MustBeAtLeast, 1_000m)),
        new RulesCase("a basis that isn't defined", r => r.PensionDeductionLimit!.Basis = (PensionDeductionBasis)9, new("TaxRules.PensionDeductionLimit.Basis", IssueKind.NotDefined)),

        // How the amounts grow.
        new RulesCase("an annual increase of -100 %", r => r.AmountsIndexation.AnnualIncrease = -1m, new("TaxRules.AmountsIndexation.AnnualIncrease", IssueKind.MustBeAbove, -1m)),
        new RulesCase("a linkage above 1", r => r.AmountsIndexation.InflationLinkage = 1.5m, new("TaxRules.AmountsIndexation.InflationLinkage", IssueKind.MustBeAtMost, 1m)),
        new RulesCase("a negative linkage", r => r.AmountsIndexation.InflationLinkage = -0.5m, new("TaxRules.AmountsIndexation.InflationLinkage", IssueKind.MustBeAtLeast, 0m)),
    ];

    public static TheoryData<int> DutchYears => [2025, 2026];

    public static TheoryData<Country, int> EveryPreset
    {
        get
        {
            var data = new TheoryData<Country, int>();
            foreach (var country in TaxSystemPresets.Countries)
            {
                foreach (var year in TaxSystemPresets.Years(country))
                {
                    data.Add(country, year);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(DutchYears))]
    public void The_dutch_rules_have_no_issues(int year) =>
        TaxRulesChecks.Check(Dutch(year), "TaxRules").ShouldBeEmpty();

    // Every country's figures, as the Settings page shows them: nothing to fix, and a plan can tax a household under them.
    [Theory]
    [MemberData(nameof(EveryPreset))]
    public void Every_preset_has_no_issues(Country country, int year) =>
        TaxRulesChecks.Check(TaxSystemPresets.Version(country, year).Rules, "TaxRules").ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(EveryPreset))]
    public void Every_preset_can_tax_a_household_together(Country country, int year) =>
        TaxRulesChecks.CheckJoint(TaxSystemPresets.Version(country, year).Rules, "TaxRules").ShouldBeEmpty();

    [Fact]
    public void Blank_rules_have_no_issues() => TaxRulesChecks.Check(new TaxSystemData(), "TaxRules").ShouldBeEmpty();

    [Fact]
    public void Rules_that_are_missing_are_reported() =>
        TaxRulesChecks.Check(null, "TaxRules").ShouldBe([new SettingsIssue("TaxRules", IssueKind.Required)]);

    [Theory]
    [MemberData(nameof(Faults))]
    public void Check_reports_a_value_that_breaks_a_rule(RulesCase fault)
    {
        var rules = Dutch(2026);
        fault.Change(rules);

        TaxRulesChecks.Check(rules, "TaxRules").ShouldContain(fault.Issue);
    }

    [Theory]
    [MemberData(nameof(Faults))]
    public void Every_value_it_reports_is_one_the_rules_cant_be_built_with(RulesCase fault)
    {
        var rules = Dutch(2026);
        fault.Change(rules);

        Expect.Rejects(() => rules.ToTaxSystem());
    }

    [Fact]
    public void The_path_follows_the_field_it_is_given()
    {
        var rules = Dutch(2026);
        rules.Savings[0].Allowance = -1m;

        TaxRulesChecks.Check(rules, "Rules").ShouldContain(new SettingsIssue("Rules.Savings[0].Allowance", IssueKind.MustBeAtLeast, 0m));
    }

    [Fact]
    public void A_missing_formula_is_fine() =>
        TaxRulesChecks.Check(new TaxSystemData { PensionDeductionLimit = null }, "TaxRules").ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(DutchYears))]
    public void The_dutch_rules_can_tax_a_household_together(int year) =>
        TaxRulesChecks.CheckJoint(Dutch(year), "TaxRules").ShouldBeEmpty();

    // Debts count against capital taxed as one, as box 3 does, so where a debt rule applies the rules of the classes may
    // differ in their deemed return alone. The Dutch rules have one in every year.
    [Fact]
    public void Where_debts_count_rules_on_holdings_of_two_classes_may_differ_only_in_their_deemed_return()
    {
        var rules = Dutch(2026);
        rules.Investments[0].Allowance = 1m;

        var issues = TaxRulesChecks.CheckJoint(rules, "TaxRules");

        issues.ShouldContain(new SettingsIssue("TaxRules.Investments[0]", IssueKind.RulesDisagree));
        issues.ShouldContain(new SettingsIssue("TaxRules.RealEstate[0]", IssueKind.RulesDisagree));
    }

    [Fact]
    public void Where_debts_count_two_rules_on_holdings_of_one_class_may_not_apply_in_the_same_year()
    {
        var rules = Dutch(2026);
        rules.Savings[1].FromYear = 2028;

        TaxRulesChecks.CheckJoint(rules, "TaxRules").ShouldContain(new SettingsIssue("TaxRules.Savings[1]", IssueKind.Overlaps));
    }

    // Without debts, rules that differ are taxes of their own, each on the holdings of its classes, and a class may have
    // more than one.
    [Fact]
    public void Without_debts_rules_on_holdings_may_differ_across_the_classes_and_share_a_class()
    {
        var rules = Dutch(2026);
        rules.Debts.Clear();
        rules.Investments[0].Allowance = 1m;
        rules.Savings[1].FromYear = 2028;

        TaxRulesChecks.CheckJoint(rules, "TaxRules").ShouldBeEmpty();
    }

    // A plan keeps one pool of losses carried forward, so two taxes that carry losses forward may not apply in the same
    // year: from 2029 the actual return on savings and on investments, which differ in their loss threshold.
    [Fact]
    public void Two_taxes_that_carry_losses_forward_may_not_apply_in_the_same_year()
    {
        var rules = Dutch(2026);
        rules.Debts.Clear();
        rules.Investments[1].LossThreshold = 0m;

        TaxRulesChecks.CheckJoint(rules, "TaxRules").ShouldBe([new SettingsIssue("TaxRules.Investments[1]", IssueKind.RulesDisagree)]);
    }

    [Fact]
    public void Rules_on_realized_gains_stay_with_each_pot_and_dont_count()
    {
        var rules = Dutch(2026);
        rules.RealEstate[1].Allowance = 99m;

        TaxRulesChecks.CheckJoint(rules, "TaxRules").ShouldBeEmpty();
    }

    [Fact]
    public void Rules_in_years_apart_dont_meet()
    {
        var rules = Dutch(2026);
        rules.Investments[1].Allowance = 99m;
        rules.Investments[1].FromYear = 2040;
        rules.Savings[1].UntilYear = 2039;
        rules.RealEstate.RemoveAt(1);

        TaxRulesChecks.CheckJoint(rules, "TaxRules").ShouldBeEmpty();
    }

    /// <summary>The Dutch rules of a year, as values of their own.</summary>
    private static TaxSystemData Dutch(int year) => TaxSystemPresets.Version(Country.Netherlands, year).Rules;

    private static SocialContributionData Contribution(decimal rate = 0.1m, decimal share = 0m) =>
        new() { Brackets = [new BracketData { Rate = rate }], DeductibleShare = share };

    /// <summary>A change to valid rules, and the issue it must give.</summary>
    public sealed record RulesCase(string Name, Action<TaxSystemData> Change, SettingsIssue Issue)
    {
        public override string ToString() => Name;
    }
}
