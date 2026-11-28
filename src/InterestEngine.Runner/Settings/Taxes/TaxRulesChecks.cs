using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// The checks on tax rules as plain values. They report everything <see cref="TaxSystemData.ToTaxSystem"/> and the
/// engines would reject, each as a <see cref="SettingsIssue"/> with the path of the value, such as
/// <c>TaxRules.IncomeTax[0].Brackets[1].From</c>, so a page can show the problem at its field.
/// </summary>
public static class TaxRulesChecks
{
    /// <summary>
    /// Checks every value of the rules: lists and rules that are there, brackets that start at 0 and rise, rates and shares
    /// in their range, amounts that aren't negative, years from 1 that don't end before they start, timelines that don't
    /// overlap, capital taxes with the settings their base uses and no others, the deduction formula and the indexation.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="field">The path of the rules in their settings, such as <c>TaxRules</c>.</param>
    /// <returns>The problems; none when the rules build a valid system.</returns>
    public static IReadOnlyList<SettingsIssue> Check(TaxSystemData? rules, string field) => throw new NotImplementedException();

    /// <summary>
    /// Checks that the rules can tax a household's holdings together, as a plan does: in every year, at most one rule on
    /// holdings per asset class, and the rules of the classes alike apart from their deemed return, as box 3 has one
    /// allowance and one tariff.
    /// </summary>
    /// <param name="rules">The rules, already checked with <see cref="Check"/>.</param>
    /// <param name="field">The path of the rules in their settings, such as <c>TaxRules</c>.</param>
    /// <returns>
    /// The problems, at the later rule of each pair: <see cref="IssueKind.Overlaps"/> for two rules of one class,
    /// <see cref="IssueKind.RulesDisagree"/> for rules of two classes that differ.
    /// </returns>
    public static IReadOnlyList<SettingsIssue> CheckJoint(TaxSystemData rules, string field) => throw new NotImplementedException();
}
