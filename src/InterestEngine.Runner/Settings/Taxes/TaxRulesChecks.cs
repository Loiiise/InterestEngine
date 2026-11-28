using InterestEngine.Data.TaxSystems;
using InterestEngine.Tax;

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
    public static IReadOnlyList<SettingsIssue> Check(TaxSystemData? rules, string field)
    {
        var issues = new List<SettingsIssue>();
        if (rules is null)
        {
            issues.Add(new SettingsIssue(field, IssueKind.Required));
            return issues;
        }

        CheckIncomeTaxes(issues, rules.IncomeTax, $"{field}.{nameof(TaxSystemData.IncomeTax)}");
        CheckIncomeTaxes(
            issues,
            rules.IncomeTaxFromStatePensionAge,
            $"{field}.{nameof(TaxSystemData.IncomeTaxFromStatePensionAge)}");
        CheckOwnHome(issues, rules.OwnHome, $"{field}.{nameof(TaxSystemData.OwnHome)}");
        CheckCapitalTaxes(issues, rules.Savings, $"{field}.{nameof(TaxSystemData.Savings)}");
        CheckCapitalTaxes(issues, rules.Investments, $"{field}.{nameof(TaxSystemData.Investments)}");
        CheckCapitalTaxes(issues, rules.RealEstate, $"{field}.{nameof(TaxSystemData.RealEstate)}");
        CheckDebts(issues, rules.Debts, $"{field}.{nameof(TaxSystemData.Debts)}");
        if (rules.PensionDeductionLimit is { } limit)
        {
            CheckFormula(issues, limit, $"{field}.{nameof(TaxSystemData.PensionDeductionLimit)}");
        }

        CheckIndexation(issues, rules.AmountsIndexation, $"{field}.{nameof(TaxSystemData.AmountsIndexation)}");
        return issues;
    }

    /// <summary>
    /// Checks that the rules can tax a household's holdings together, as a plan does. Rules on holdings that differ are
    /// taxes of their own, except in a year with a debt rule: debts count against capital taxed as one, so then there is at
    /// most one rule per asset class, alike apart from the deemed return, as box 3 has one allowance and one tariff. And
    /// as a plan keeps one pool of losses carried forward, two taxes that carry losses forward can't apply in one year.
    /// </summary>
    /// <param name="rules">The rules, already checked with <see cref="Check"/>.</param>
    /// <param name="field">The path of the rules in their settings, such as <c>TaxRules</c>.</param>
    /// <returns>
    /// The problems, at the later rule of each pair: <see cref="IssueKind.Overlaps"/> for two rules of one class,
    /// <see cref="IssueKind.RulesDisagree"/> for rules of two classes that can't be taxed beside each other.
    /// </returns>
    public static IReadOnlyList<SettingsIssue> CheckJoint(TaxSystemData rules, string field)
    {
        ArgumentNullException.ThrowIfNull(rules);

        // The rules on holdings, in the order the plan compares them: by asset class, then in list order. A tax on realized
        // gains stays with each pot.
        var holdings = new List<(AssetClass Class, CapitalTaxData Rule, string Path)>();
        foreach (var (assetClass, list, name) in new[]
                 {
                     (AssetClass.Savings, rules.Savings, nameof(TaxSystemData.Savings)),
                     (AssetClass.Investments, rules.Investments, nameof(TaxSystemData.Investments)),
                     (AssetClass.RealEstate, rules.RealEstate, nameof(TaxSystemData.RealEstate)),
                 })
        {
            for (var index = 0; index < (list?.Count ?? 0); index++)
            {
                if (list![index] is { } rule && rule.Base != CapitalTaxBase.RealizedGain)
                {
                    holdings.Add((assetClass, rule, Checks.Item($"{field}.{name}", index)));
                }
            }
        }

        var issues = new List<SettingsIssue>();
        for (var first = 0; first < holdings.Count; first++)
        {
            for (var second = first + 1; second < holdings.Count; second++)
            {
                var (firstClass, firstRule, _) = holdings[first];
                var (secondClass, secondRule, secondPath) = holdings[second];
                if (!Overlap(firstRule.FromYear, firstRule.UntilYear, secondRule.FromYear, secondRule.UntilYear)
                    || (firstClass != secondClass && AlikeButForTheDeemedReturn(firstRule, secondRule)))
                {
                    continue;
                }

                // Two taxes in the same years: a problem where debts count, or when both carry losses forward.
                var from = Math.Max(firstRule.FromYear ?? int.MinValue, secondRule.FromYear ?? int.MinValue);
                var until = Math.Min(firstRule.UntilYear ?? int.MaxValue, secondRule.UntilYear ?? int.MaxValue);
                var debtsCount = (rules.Debts ?? []).Exists(debts => debts is not null && Overlap(debts.FromYear, debts.UntilYear, from, until));
                var issue = !debtsCount && !(firstRule.CarryForwardLosses && secondRule.CarryForwardLosses)
                    ? null
                    : new SettingsIssue(secondPath, firstClass == secondClass ? IssueKind.Overlaps : IssueKind.RulesDisagree);
                if (issue is not null && !issues.Contains(issue))
                {
                    issues.Add(issue);
                }
            }
        }

        return issues;
    }

    /// <summary>How a list of brackets may have its rates.</summary>
    private enum RateRange
    {
        /// <summary>From 0 to 1, as a tariff.</summary>
        Fraction,

        /// <summary>0 or more, as a deemed return or an imputed rent.</summary>
        NotNegative,

        /// <summary>Anything: positive rates build up and negative ones phase out, as for a credit.</summary>
        Any,
    }

    private static void CheckIncomeTaxes(List<SettingsIssue> issues, List<IncomeTaxData>? rules, string field)
    {
        var timeline = new List<(int Index, int? From, int? Until)>();
        foreach (var (index, rule) in Items(issues, rules, field))
        {
            var path = Checks.Item(field, index);
            if (CheckYears(issues, rule.FromYear, rule.UntilYear, path))
            {
                timeline.Add((index, rule.FromYear, rule.UntilYear));
            }

            CheckBrackets(issues, rule.Brackets, $"{path}.{nameof(IncomeTaxData.Brackets)}", RateRange.Fraction);
            foreach (var (creditIndex, credit) in Items(issues, rule.Credits, $"{path}.{nameof(IncomeTaxData.Credits)}"))
            {
                var creditPath = Checks.Item($"{path}.{nameof(IncomeTaxData.Credits)}", creditIndex);
                Checks.Defined(issues, $"{creditPath}.{nameof(TaxCreditData.Basis)}", credit.Basis);
                Checks.AtLeast(issues, $"{creditPath}.{nameof(TaxCreditData.Amount)}", credit.Amount, 0m);
                CheckBrackets(issues, credit.Brackets, $"{creditPath}.{nameof(TaxCreditData.Brackets)}", RateRange.Any);
            }

            var contributions = $"{path}.{nameof(IncomeTaxData.Contributions)}";
            foreach (var (contributionIndex, contribution) in Items(issues, rule.Contributions, contributions))
            {
                var contributionPath = Checks.Item(contributions, contributionIndex);
                CheckBrackets(
                    issues,
                    contribution.Brackets,
                    $"{contributionPath}.{nameof(SocialContributionData.Brackets)}",
                    RateRange.Fraction);
                Checks.Between(
                    issues,
                    $"{contributionPath}.{nameof(SocialContributionData.DeductibleShare)}",
                    contribution.DeductibleShare,
                    0m,
                    1m);
            }

            var deductions = $"{path}.{nameof(IncomeTaxData.IncomeDeductions)}";
            foreach (var (deductionIndex, deduction) in Items(issues, rule.IncomeDeductions, deductions))
            {
                var deductionPath = Checks.Item(deductions, deductionIndex);
                Checks.AtLeast(issues, $"{deductionPath}.{nameof(IncomeDeductionData.Amount)}", deduction.Amount, 0m);
                CheckBrackets(issues, deduction.Brackets, $"{deductionPath}.{nameof(IncomeDeductionData.Brackets)}", RateRange.Any);
            }
        }

        CheckNoOverlap(issues, timeline, field);
    }

    private static void CheckOwnHome(List<SettingsIssue> issues, List<OwnHomeData>? rules, string field)
    {
        var timeline = new List<(int Index, int? From, int? Until)>();
        foreach (var (index, rule) in Items(issues, rules, field))
        {
            var path = Checks.Item(field, index);
            if (CheckYears(issues, rule.FromYear, rule.UntilYear, path))
            {
                timeline.Add((index, rule.FromYear, rule.UntilYear));
            }

            CheckBrackets(issues, rule.ImputedRent, $"{path}.{nameof(OwnHomeData.ImputedRent)}", RateRange.NotNegative);
            Checks.Between(
                issues,
                $"{path}.{nameof(OwnHomeData.ExcessImputedRentDeduction)}",
                rule.ExcessImputedRentDeduction,
                0m,
                1m);
            if (rule.MaximumDeductionRate is { } maximum)
            {
                Checks.Between(issues, $"{path}.{nameof(OwnHomeData.MaximumDeductionRate)}", maximum, 0m, 1m);
            }
        }

        CheckNoOverlap(issues, timeline, field);
    }

    // Capital taxes may overlap: every rule that applies is charged.
    private static void CheckCapitalTaxes(List<SettingsIssue> issues, List<CapitalTaxData>? rules, string field)
    {
        foreach (var (index, rule) in Items(issues, rules, field))
        {
            var path = Checks.Item(field, index);
            CheckYears(issues, rule.FromYear, rule.UntilYear, path);
            CheckBrackets(issues, rule.Brackets, $"{path}.{nameof(CapitalTaxData.Brackets)}", RateRange.Fraction);
            CheckBrackets(issues, rule.DeemedReturn, $"{path}.{nameof(CapitalTaxData.DeemedReturn)}", RateRange.NotNegative);
            Checks.AtLeast(issues, $"{path}.{nameof(CapitalTaxData.Allowance)}", rule.Allowance, 0m);
            Checks.AtLeast(issues, $"{path}.{nameof(CapitalTaxData.LossThreshold)}", rule.LossThreshold, 0m);
            if (!Enum.IsDefined(rule.Base))
            {
                issues.Add(new SettingsIssue($"{path}.{nameof(CapitalTaxData.Base)}", IssueKind.NotDefined));
                continue;
            }

            var onDeemedReturn = rule.Base == CapitalTaxBase.DeemedReturn;
            if (rule.DeemedReturn is { } deemedReturn && onDeemedReturn != (deemedReturn.Count > 0))
            {
                issues.Add(new SettingsIssue(
                    $"{path}.{nameof(CapitalTaxData.DeemedReturn)}",
                    onDeemedReturn ? IssueKind.Required : IssueKind.NotUsedByBase));
            }

            if (!onDeemedReturn && rule.CounterEvidence)
            {
                issues.Add(new SettingsIssue($"{path}.{nameof(CapitalTaxData.CounterEvidence)}", IssueKind.NotUsedByBase));
            }

            if (rule.Base is CapitalTaxBase.Wealth or CapitalTaxBase.DeemedReturn)
            {
                if (rule.CarryForwardLosses)
                {
                    issues.Add(new SettingsIssue($"{path}.{nameof(CapitalTaxData.CarryForwardLosses)}", IssueKind.NotUsedByBase));
                }

                if (rule.LossThreshold != 0m)
                {
                    issues.Add(new SettingsIssue($"{path}.{nameof(CapitalTaxData.LossThreshold)}", IssueKind.NotUsedByBase));
                }
            }
        }
    }

    private static void CheckDebts(List<SettingsIssue> issues, List<DebtDeductionData>? rules, string field)
    {
        var timeline = new List<(int Index, int? From, int? Until)>();
        foreach (var (index, rule) in Items(issues, rules, field))
        {
            var path = Checks.Item(field, index);
            if (CheckYears(issues, rule.FromYear, rule.UntilYear, path))
            {
                timeline.Add((index, rule.FromYear, rule.UntilYear));
            }

            Checks.AtLeast(issues, $"{path}.{nameof(DebtDeductionData.Threshold)}", rule.Threshold, 0m);
            Checks.AtLeast(issues, $"{path}.{nameof(DebtDeductionData.DeemedReturn)}", rule.DeemedReturn, 0m);
        }

        CheckNoOverlap(issues, timeline, field);
    }

    private static void CheckFormula(List<SettingsIssue> issues, PensionDeductionData formula, string field)
    {
        Checks.Defined(issues, $"{field}.{nameof(PensionDeductionData.Basis)}", formula.Basis);
        Checks.AtLeast(issues, $"{field}.{nameof(PensionDeductionData.Amount)}", formula.Amount, 0m);
        Checks.Between(issues, $"{field}.{nameof(PensionDeductionData.Rate)}", formula.Rate, 0m, 1m);
        if (formula.IncomeCap is { } cap)
        {
            Checks.AtLeast(issues, $"{field}.{nameof(PensionDeductionData.IncomeCap)}", cap, 0m);
        }

        Checks.AtLeast(issues, $"{field}.{nameof(PensionDeductionData.Franchise)}", formula.Franchise, 0m);
        Checks.AtLeast(issues, $"{field}.{nameof(PensionDeductionData.AccrualFactor)}", formula.AccrualFactor, 0m);
        Checks.AtLeast(issues, $"{field}.{nameof(PensionDeductionData.Minimum)}", formula.Minimum, 0m);
        if (formula.Maximum is { } maximum)
        {
            Checks.AtLeast(issues, $"{field}.{nameof(PensionDeductionData.Maximum)}", maximum, formula.Minimum);
        }
    }

    private static void CheckIndexation(List<SettingsIssue> issues, IndexationData? indexation, string field)
    {
        if (indexation is null)
        {
            issues.Add(new SettingsIssue(field, IssueKind.Required));
            return;
        }

        Checks.Above(issues, $"{field}.{nameof(IndexationData.AnnualIncrease)}", indexation.AnnualIncrease, -1m);
        Checks.Between(issues, $"{field}.{nameof(IndexationData.InflationLinkage)}", indexation.InflationLinkage, 0m, 1m);
    }

    /// <summary>
    /// Brackets that are there, start at 0 and rise, with rates in their range. An empty list applies nothing, which is
    /// fine here; a base that needs brackets says so itself.
    /// </summary>
    private static void CheckBrackets(List<SettingsIssue> issues, List<BracketData>? brackets, string field, RateRange range)
    {
        decimal? previous = null;
        foreach (var (index, bracket) in Items(issues, brackets, field))
        {
            var path = Checks.Item(field, index);
            if (index == 0 && bracket.From != 0m)
            {
                issues.Add(new SettingsIssue($"{path}.{nameof(BracketData.From)}", IssueKind.MustStartAtZero));
            }
            else if (previous is { } from && bracket.From <= from)
            {
                issues.Add(new SettingsIssue($"{path}.{nameof(BracketData.From)}", IssueKind.MustRise));
            }

            previous = bracket.From;
            switch (range)
            {
                case RateRange.Fraction:
                    Checks.Between(issues, $"{path}.{nameof(BracketData.Rate)}", bracket.Rate, 0m, 1m);
                    break;
                case RateRange.NotNegative:
                    Checks.AtLeast(issues, $"{path}.{nameof(BracketData.Rate)}", bracket.Rate, 0m);
                    break;
            }
        }
    }

    /// <summary>Years from 1 that don't end before they start; whether they do.</summary>
    private static bool CheckYears(List<SettingsIssue> issues, int? fromYear, int? untilYear, string field)
    {
        var count = issues.Count;
        if (fromYear is { } from)
        {
            Checks.AtLeast(issues, $"{field}.FromYear", from, 1m);
        }

        if (untilYear is { } until)
        {
            Checks.AtLeast(issues, $"{field}.UntilYear", until, 1m);
        }

        if (fromYear > untilYear)
        {
            issues.Add(new SettingsIssue(field, IssueKind.YearsReversed));
        }

        return issues.Count == count;
    }

    /// <summary>No two rules of a timeline in the same year; the later rule of a pair is reported, once.</summary>
    private static void CheckNoOverlap(List<SettingsIssue> issues, List<(int Index, int? From, int? Until)> timeline, string field)
    {
        for (var second = 1; second < timeline.Count; second++)
        {
            for (var first = 0; first < second; first++)
            {
                if (Overlap(timeline[first].From, timeline[first].Until, timeline[second].From, timeline[second].Until))
                {
                    issues.Add(new SettingsIssue(Checks.Item(field, timeline[second].Index), IssueKind.Overlaps));
                    break;
                }
            }
        }
    }

    /// <summary>The items of a list that are there, with their index, after reporting a missing list or item.</summary>
    private static IEnumerable<(int Index, T Item)> Items<T>(List<SettingsIssue> issues, List<T>? items, string field)
        where T : class
    {
        if (items is null)
        {
            issues.Add(new SettingsIssue(field, IssueKind.Required));
            return [];
        }

        var present = new List<(int, T)>();
        for (var index = 0; index < items.Count; index++)
        {
            if (items[index] is { } item)
            {
                present.Add((index, item));
            }
            else
            {
                issues.Add(new SettingsIssue(Checks.Item(field, index), IssueKind.Required));
            }
        }

        return present;
    }

    /// <summary>Whether two ranges of years share a year; a missing year is no limit.</summary>
    private static bool Overlap(int? firstFrom, int? firstUntil, int? secondFrom, int? secondUntil) =>
        (firstFrom ?? int.MinValue) <= (secondUntil ?? int.MaxValue) && (secondFrom ?? int.MinValue) <= (firstUntil ?? int.MaxValue);

    /// <summary>Whether two rules on holdings are alike apart from their years and their deemed return.</summary>
    private static bool AlikeButForTheDeemedReturn(CapitalTaxData first, CapitalTaxData second) =>
        first.Base == second.Base
        && first.Allowance == second.Allowance
        && first.CounterEvidence == second.CounterEvidence
        && first.CarryForwardLosses == second.CarryForwardLosses
        && first.LossThreshold == second.LossThreshold
        && SameBrackets(first.Brackets, second.Brackets);

    private static bool SameBrackets(List<BracketData>? first, List<BracketData>? second) =>
        first is not null
        && second is not null
        && first.Count == second.Count
        && first.Zip(second).All(pair => pair.First?.From == pair.Second?.From && pair.First?.Rate == pair.Second?.Rate);
}
