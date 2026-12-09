using InterestEngine.Data.TaxSystems;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// What <c>--tax none</c> does to a plan that needs taxes. Its net salary worked out from the gross income, or a
/// contribution without an amount, which pays the most that can be deducted (jaarruimte), only work with taxes, so the
/// Runner refuses them in an untaxed plan. Without taxes they still mean something: the net salary is the whole gross
/// income, and the room to deduct is still what the rules give, only without the tax benefit. So such a plan stays taxed,
/// on rules that tax nothing, and the run shows as untaxed.
/// </summary>
internal static class UntaxedPlans
{
    /// <summary>Whether a plan needs taxes: for a net salary worked out from the gross income, or a contribution without an amount.</summary>
    public static bool NeedTaxes(PlanSettings plan) => plan.NetIncomeFromTaxation || MaxingOut(plan).Any();

    /// <summary>
    /// The rules that tax nothing: none of the rules that tax, only the limit on pension deductions (jaarruimte) and how the
    /// amounts follow prices, so a contribution without an amount pays the room it would with taxes.
    /// </summary>
    /// <param name="rules">The plan's own rules, which keep their values.</param>
    public static TaxSystemData RulesThatTaxNothing(TaxSystemData rules)
    {
        var copy = rules.Copy();
        return new TaxSystemData { PensionDeductionLimit = copy.PensionDeductionLimit, AmountsIndexation = copy.AmountsIndexation };
    }

    /// <summary>
    /// What the run says about the rules that tax nothing: what they mean for the net salary and for the contributions
    /// without an amount. A contribution under rules without a limit is left to the Runner's refusal.
    /// </summary>
    /// <param name="plan">The plan, on the rules that tax nothing.</param>
    /// <param name="rulesName">How the texts name the plan's own rules, like Netherlands 2026; <see langword="null"/> without a name.</param>
    /// <returns>The warning; <see langword="null"/> when there's nothing to say.</returns>
    public static string? Warning(PlanSettings plan, string? rulesName)
    {
        var parts = new List<string>();
        if (plan.NetIncomeFromTaxation)
        {
            parts.Add("its net salary is the whole gross income");
        }

        var contributions = MaxingOut(plan).ToList();
        if (contributions.Count > 0 && plan.TaxRules.PensionDeductionLimit is not null)
        {
            var pensions = contributions.Select(contribution => PensionName(plan, contribution.PensionId)).Distinct(StringComparer.Ordinal);
            var one = contributions.Count == 1;
            parts.Add(
                $"the {(one ? "contribution" : "contributions")} to {Names.And(pensions)} still {(one ? "pays" : "pay")} " +
                $"the room to deduct (jaarruimte) that {(rulesName is null ? "the plan's tax rules give" : $"{rulesName} gives")}, without the tax benefit");
        }

        return parts.Count == 0 ? null : $"--tax none: the plan runs on rules that tax nothing, so {string.Join(", and ", parts)}.";
    }

    /// <summary>The contributions without an amount: they pay the most that can be deducted.</summary>
    private static IEnumerable<ContributeSetting> MaxingOut(PlanSettings plan) =>
        plan.Rules.OfType<ContributeSetting>().Where(contribution => contribution.YearlyAmount is null);

    private static string PensionName(PlanSettings plan, string id) =>
        plan.Accounts.OfType<PensionAccountSetting>().FirstOrDefault(pension => pension.Id == id)?.Name ?? id;
}
