namespace InterestEngine.Runner;

public sealed partial class PlanSettings
{
    /// <summary>
    /// What refers to an account or milestone: the paths of the references, in the order of the settings (the cash flow,
    /// the milestones, the rules, the withdrawals), such as <c>Rules[0].AccountId</c>, <c>Milestones[1].PaidFromIds</c>,
    /// <c>Incomes[0].Until</c> or <c>Withdrawals</c>. A page lists them before it removes the item.
    /// </summary>
    /// <param name="id">The id of an account or a milestone.</param>
    /// <exception cref="ArgumentNullException"><paramref name="id"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<string> UsesOf(string id)
    {
        ArgumentNullException.ThrowIfNull(id);

        // Only moments refer to milestones and only references to accounts, so each list comes in the settings' order.
        return
        [
            .. Moments().Where(moment => WaitsFor(moment.Moment, id)).Select(moment => moment.Field),
            .. References().Where(reference => reference.Ids.Contains(id)).Select(reference => reference.Field),
        ];
    }

    /// <summary>
    /// Removes an account or a milestone, and what can't stay without it: the rules that save into it or pay into it go;
    /// its id leaves every list (a goal's pots, the pots a purchase or a rule takes from, the withdrawals), and a goal left
    /// without pots goes too; a moment that waits for a milestone that goes opens up: a start becomes the plan's start and
    /// an end becomes never.
    /// </summary>
    /// <param name="id">The id of an account or a milestone.</param>
    /// <returns>Whether an account or a milestone had the id.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="id"/> is <see langword="null"/>.</exception>
    public bool Remove(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        var account = Accounts.FindIndex(item => item.Id == id);
        if (account >= 0)
        {
            Accounts.RemoveAt(account);
            RemoveAccountReferences(id);
            return true;
        }

        var milestone = Milestones.FindIndex(item => item.Id == id);
        if (milestone >= 0)
        {
            RemoveMilestone(Milestones[milestone]);
            return true;
        }

        return false;
    }

    /// <summary>A new id for an item: the prefix and the lowest number from 1 that no account or milestone uses, such as <c>pot-2</c>.</summary>
    /// <param name="prefix">What the id starts with, such as <c>pot</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="prefix"/> is empty.</exception>
    public string NextId(string prefix)
    {
        ArgumentException.ThrowIfNullOrEmpty(prefix);
        var used = Accounts.Select(account => account.Id).Concat(Milestones.Select(milestone => milestone.Id)).ToHashSet();
        for (var number = 1; ; number++)
        {
            var id = $"{prefix}-{number}";
            if (!used.Contains(id))
            {
                return id;
            }
        }
    }

    /// <summary>Takes the id of a removed account out of everything that refers to it.</summary>
    private void RemoveAccountReferences(string id)
    {
        Rules.RemoveAll(rule => rule switch
        {
            SaveSetting save => save.AccountId == id,
            ContributeSetting contribution => contribution.PensionId == id,
            _ => false,
        });

        // A goal needs a pot to count, so one that loses its last pot goes too.
        var goals = Milestones.OfType<GoalSetting>().Where(goal => goal.AccountIds.Contains(id)).ToList();
        foreach (var (_, ids) in References())
        {
            ids.RemoveAll(item => item == id);
        }

        foreach (var goal in goals.Where(goal => goal.AccountIds.Count == 0))
        {
            RemoveMilestone(goal);
        }
    }

    /// <summary>Removes a milestone and opens every moment that waits for it.</summary>
    private void RemoveMilestone(MilestoneSetting milestone)
    {
        Milestones.Remove(milestone);
        foreach (var (_, moment, isEnd) in Moments())
        {
            if (WaitsFor(moment, milestone.Id))
            {
                moment.Kind = isEnd ? MomentKind.Never : MomentKind.Start;
                moment.MilestoneId = null;
            }
        }
    }

    /// <summary>
    /// Every moment, with its path and whether it ends something, in the order of the settings: the cash flow, the
    /// milestones, the rules.
    /// </summary>
    private IEnumerable<(string Field, MomentSetting Moment, bool IsEnd)> Moments()
    {
        foreach (var (field, item) in CashFlowItems())
        {
            yield return ($"{field}.{nameof(CashFlowSetting.From)}", item.From, false);
            yield return ($"{field}.{nameof(CashFlowSetting.Until)}", item.Until, true);
        }

        for (var index = 0; index < Milestones.Count; index++)
        {
            var field = Checks.Item(nameof(Milestones), index);
            yield return ($"{field}.{nameof(MilestoneSetting.NotBefore)}", Milestones[index].NotBefore, false);
        }

        for (var index = 0; index < Rules.Count; index++)
        {
            var field = Checks.Item(nameof(Rules), index);
            yield return ($"{field}.{nameof(RuleSetting.From)}", Rules[index].From, false);
            yield return ($"{field}.{nameof(RuleSetting.Until)}", Rules[index].Until, true);
        }
    }

    /// <summary>
    /// Every reference to an account, as a list of ids with its path, in the order of the settings: the milestones' pots,
    /// the rules' accounts and the pots they take from, and the withdrawals. A single reference comes as a list of its
    /// own, so removing an id from it changes nothing.
    /// </summary>
    private IEnumerable<(string Field, List<string> Ids)> References()
    {
        for (var index = 0; index < Milestones.Count; index++)
        {
            var field = Checks.Item(nameof(Milestones), index);
            switch (Milestones[index])
            {
                case GoalSetting goal:
                    yield return ($"{field}.{nameof(GoalSetting.AccountIds)}", goal.AccountIds);
                    break;
                case PurchaseSetting purchase:
                    yield return ($"{field}.{nameof(PurchaseSetting.PaidFromIds)}", purchase.PaidFromIds);
                    break;
            }
        }

        for (var index = 0; index < Rules.Count; index++)
        {
            var field = Checks.Item(nameof(Rules), index);
            switch (Rules[index])
            {
                case SaveSetting save:
                    yield return ($"{field}.{nameof(SaveSetting.AccountId)}", [save.AccountId]);
                    yield return ($"{field}.{nameof(SaveSetting.PaidFromIds)}", save.PaidFromIds);
                    break;
                case ContributeSetting contribution:
                    yield return ($"{field}.{nameof(ContributeSetting.PensionId)}", [contribution.PensionId]);
                    yield return ($"{field}.{nameof(ContributeSetting.PaidFromIds)}", contribution.PaidFromIds);
                    break;
            }
        }

        yield return (nameof(Withdrawals), Withdrawals);
    }

    /// <summary>The cash flow items, with their paths, in the order of the settings.</summary>
    private IEnumerable<(string Field, CashFlowSetting Item)> CashFlowItems()
    {
        for (var index = 0; index < Incomes.Count; index++)
        {
            yield return (Checks.Item(nameof(Incomes), index), Incomes[index]);
        }

        if (Rent is { } rent)
        {
            yield return (nameof(Rent), rent);
        }

        if (LivingCosts is { } livingCosts)
        {
            yield return (nameof(LivingCosts), livingCosts);
        }

        for (var index = 0; index < OtherExpenses.Count; index++)
        {
            yield return (Checks.Item(nameof(OtherExpenses), index), OtherExpenses[index]);
        }
    }

    /// <summary>Whether a moment waits for the milestone with the id.</summary>
    private static bool WaitsFor(MomentSetting moment, string id) =>
        moment.Kind == MomentKind.Milestone && moment.MilestoneId == id;
}
