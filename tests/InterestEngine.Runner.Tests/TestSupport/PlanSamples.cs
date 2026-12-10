namespace InterestEngine.Runner.Tests.TestSupport;

/// <summary>Plans the tests calculate and check: short, and with 100 runs, the fewest the standard bands allow.</summary>
internal static class PlanSamples
{
    /// <summary>The docs' example, shortened, with 100 runs.</summary>
    public static PlanSettings Example(int years = 2, int runs = 100)
    {
        var plan = PlanSettings.Example();
        plan.Years = years;
        plan.Scenarios = Samples.Runs(runs);
        return plan;
    }

    /// <summary>
    /// An untaxed household that saves €2,000 a month into one pot and reaches a goal of €20,000 within a year. With
    /// <paramref name="ranged"/> the pot's return and inflation are ranges; otherwise everything is fixed.
    /// </summary>
    public static PlanSettings Saver(int years = 2, int runs = 100, bool ranged = true) => new()
    {
        Years = years,
        StartingCash = 1_000m,
        Inflation = ranged ? Samples.Between(0.01m, 0.03m) : Samples.Fixed(0.02m),
        Scenarios = Samples.Runs(runs),
        Taxed = false,
        Incomes = [new CashFlowSetting { Name = "Salaris", MonthlyAmount = 3_000m }],
        LivingCosts = new CashFlowSetting { Name = "Levensonderhoud", MonthlyAmount = 1_000m },
        Accounts =
        [
            new PotSetting
            {
                Id = "savings",
                Name = "Spaarrekening",
                Return = ranged ? Samples.Between(0.01m, 0.03m) : Samples.Fixed(0.02m),
                AssetClass = null,
            },
        ],
        Milestones = [new GoalSetting { Id = "goal", Name = "Spaardoel", AccountIds = ["savings"], Amount = 20_000m }],
        Rules = [new SaveSetting { AccountId = "savings" }],
        Withdrawals = ["savings"],
    };

    public static MomentSetting Start() => new() { Kind = MomentKind.Start };

    public static MomentSetting Never() => new() { Kind = MomentKind.Never };

    public static MomentSetting InYear(int year) => new() { Kind = MomentKind.Year, Year = year };

    public static MomentSetting InMonth(int year, int month) => new() { Kind = MomentKind.Month, Year = year, Month = month };

    public static MomentSetting At(string milestoneId) => new() { Kind = MomentKind.Milestone, MilestoneId = milestoneId };

    // The items of the docs' example, by their place in it.
    public static PotSetting Savings(this PlanSettings plan) => (PotSetting)plan.Accounts[0];

    public static PotSetting Investments(this PlanSettings plan) => (PotSetting)plan.Accounts[1];

    public static LoanAccountSetting CarLoan(this PlanSettings plan) => (LoanAccountSetting)plan.Accounts[2];

    public static PensionAccountSetting Pension(this PlanSettings plan) => (PensionAccountSetting)plan.Accounts[3];

    public static GoalSetting Goal(this PlanSettings plan) => (GoalSetting)plan.Milestones[0];

    public static PurchaseSetting House(this PlanSettings plan) => (PurchaseSetting)plan.Milestones[1];

    public static SaveSetting SaveIntoSavings(this PlanSettings plan) => (SaveSetting)plan.Rules[0];

    public static ContributeSetting MaxOut(this PlanSettings plan) => (ContributeSetting)plan.Rules[1];

    public static SaveSetting SaveIntoInvestments(this PlanSettings plan) => (SaveSetting)plan.Rules[2];
}
