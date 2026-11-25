namespace InterestEngine.Runner.Tests;

// What the plan builder needs to edit a plan safely: what refers to an item, removing it with what can't stay, and new ids.
public class PlanEditingTests
{
    [Fact]
    public void Uses_lists_every_reference_in_the_order_of_the_settings()
    {
        var plan = PlanSettings.Example();

        plan.UsesOf("savings").ShouldBe(["Milestones[0].AccountIds", "Milestones[1].PaidFromIds", "Rules[0].AccountId", "Withdrawals"]);
        plan.UsesOf("investments").ShouldBe(["Rules[1].PaidFromIds", "Rules[2].AccountId", "Withdrawals"]);
        plan.UsesOf("pension").ShouldBe(["Rules[1].PensionId"]);
        plan.UsesOf("goal").ShouldBe(["Milestones[1].NotBefore"]);
        plan.UsesOf("house").ShouldBe(["Rules[0].Until", "Rules[1].From", "Rules[2].From"]);
    }

    [Fact]
    public void Uses_include_the_moments_of_the_cash_flow()
    {
        var plan = PlanSettings.Example();
        plan.Rent!.Until = PlanSamples.At("house");
        plan.OtherExpenses.Add(new CashFlowSetting { Name = "Inrichting", MonthlyAmount = 200m, From = PlanSamples.At("house") });

        plan.UsesOf("house").ShouldBe(["Rent.Until", "OtherExpenses[0].From", "Rules[0].Until", "Rules[1].From", "Rules[2].From"]);
    }

    [Fact]
    public void An_item_nothing_refers_to_has_no_uses()
    {
        var plan = PlanSettings.Example();

        plan.UsesOf("car-loan").ShouldBeEmpty();
        plan.UsesOf("nope").ShouldBeEmpty();
    }

    [Fact]
    public void Removing_a_pot_removes_the_rules_that_save_into_it_and_takes_it_out_of_every_list()
    {
        var plan = PlanSettings.Example();

        plan.Remove("investments").ShouldBeTrue();

        plan.Accounts.Select(account => account.Id).ShouldBe(["savings", "car-loan", "pension"]);
        plan.Rules.Count.ShouldBe(2);
        plan.Rules[0].ShouldBeOfType<SaveSetting>().AccountId.ShouldBe("savings");
        plan.Rules[1].ShouldBeOfType<ContributeSetting>().PaidFromIds.ShouldBeEmpty();
        plan.Withdrawals.ShouldBe(["savings"]);
        plan.UsesOf("investments").ShouldBeEmpty();
    }

    [Fact]
    public void Removing_the_last_pot_of_a_goal_removes_the_goal_and_opens_what_waited_for_it()
    {
        var plan = PlanSettings.Example();

        plan.Remove("savings").ShouldBeTrue();

        plan.Milestones.Select(milestone => milestone.Id).ShouldBe(["house"]);
        var house = plan.Milestones[0].ShouldBeOfType<PurchaseSetting>();
        house.PaidFromIds.ShouldBeEmpty();
        house.NotBefore.Kind.ShouldBe(MomentKind.Start);
        plan.Rules.Select(rule => rule.GetType()).ShouldBe([typeof(ContributeSetting), typeof(SaveSetting)]);
        plan.Withdrawals.ShouldBe(["investments"]);
    }

    [Fact]
    public void A_goal_that_keeps_a_pot_stays()
    {
        var plan = PlanSettings.Example();
        plan.Goal().AccountIds.Add("investments");

        plan.Remove("savings").ShouldBeTrue();

        plan.Goal().AccountIds.ShouldBe(["investments"]);
        plan.House().NotBefore.MilestoneId.ShouldBe("goal");
    }

    [Fact]
    public void Removing_a_milestone_opens_the_moments_that_waited_for_it()
    {
        var plan = PlanSettings.Example();
        plan.Rent!.Until = PlanSamples.At("house");

        plan.Remove("house").ShouldBeTrue();

        plan.Milestones.Select(milestone => milestone.Id).ShouldBe(["goal"]);
        plan.Rent.Until.Kind.ShouldBe(MomentKind.Never);
        plan.SaveIntoSavings().Until.Kind.ShouldBe(MomentKind.Never);
        plan.MaxOut().From.Kind.ShouldBe(MomentKind.Start);
        plan.SaveIntoInvestments().From.Kind.ShouldBe(MomentKind.Start);
        plan.Check().ShouldBeEmpty();
    }

    [Fact]
    public void Removing_a_pension_removes_the_rules_that_pay_into_it()
    {
        var plan = PlanSettings.Example();

        plan.Remove("pension").ShouldBeTrue();

        plan.Rules.Select(rule => rule.ShouldBeOfType<SaveSetting>().AccountId).ShouldBe(["savings", "investments"]);
    }

    [Fact]
    public void A_plan_stays_valid_after_any_removal()
    {
        foreach (var id in new[] { "savings", "investments", "car-loan", "pension", "goal", "house" })
        {
            var plan = PlanSettings.Example();

            plan.Remove(id).ShouldBeTrue();

            plan.Check().Where(issue => issue.Kind is IssueKind.UnknownReference or IssueKind.NotEarlier).ShouldBeEmpty();
        }
    }

    [Fact]
    public void Removing_an_unknown_id_changes_nothing()
    {
        var plan = PlanSettings.Example();
        var before = RunnerJson.Serialize(plan);

        plan.Remove("nope").ShouldBeFalse();

        RunnerJson.Serialize(plan).ShouldBe(before);
    }

    [Fact]
    public void An_id_is_required()
    {
        var plan = PlanSettings.Example();

        Test.Throws<ArgumentNullException>(() => plan.UsesOf(null!));
        Test.Throws<ArgumentNullException>(() => plan.Remove(null!));
    }

    [Fact]
    public void A_new_id_takes_the_lowest_free_number()
    {
        new PlanSettings().NextId("pot").ShouldBe("pot-1");

        var plan = new PlanSettings
        {
            Accounts = [new PotSetting { Id = "pot-1", Name = "A" }, new PotSetting { Id = "pot-3", Name = "B" }],
            Milestones = [new GoalSetting { Id = "pot-2", Name = "Doel", AccountIds = ["pot-1"] }],
        };

        plan.NextId("pot").ShouldBe("pot-4");
        plan.NextId("goal").ShouldBe("goal-1");
    }

    [Fact]
    public void A_new_id_needs_a_prefix() => Test.Throws<ArgumentException>(() => new PlanSettings().NextId(""));
}
