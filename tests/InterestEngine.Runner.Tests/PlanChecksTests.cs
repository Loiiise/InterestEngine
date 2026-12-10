using InterestEngine.Loan;
using InterestEngine.Plan;

namespace InterestEngine.Runner.Tests;

// The checks of the plan settings, on changes to the docs' example: every value, the ids, names and references, the
// homes and purchases, the rules, and what needs the taxes or a partner.
public class PlanChecksTests
{
    public static TheoryData<CheckCase<PlanSettings>> Checks =>
    [
        // The basics
        new CheckCase<PlanSettings>("no years", s => s.Years = 0, new("Years", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<PlanSettings>("too many years", s => s.Years = SettingsLimits.MaximumYears + 1, new("Years", IssueKind.MustBeAtMost, SettingsLimits.MaximumYears)),
        new CheckCase<PlanSettings>("a start year too early", s => s.StartYear = SettingsLimits.FirstYear - 1, new("StartYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear)),
        new CheckCase<PlanSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.04m, 0.01m), new("Inflation", IssueKind.MaximumBelowMinimum)),
        new CheckCase<PlanSettings>("no runs", s => s.Scenarios = Samples.Runs(0), new("Scenarios.Runs", IssueKind.TooFewRunsForBands, 100m)),
        new CheckCase<PlanSettings>("a currency that isn't defined", s => s.Currency = (Currency)9, new("Currency", IssueKind.NotDefined)),

        // Cash
        new CheckCase<PlanSettings>("a cash rate at -100 %", s => s.Cash.InterestRate = Samples.Fixed(-1m), new("Cash.InterestRate", IssueKind.MustBeAbove, -1m)),
        new CheckCase<PlanSettings>("a negative reserve", s => s.Cash.Reserve = -1m, new("Cash.Reserve", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("a reserve linked to more than all of inflation", s => s.Cash.ReserveGrowth = new() { Kind = GrowthKind.Custom, InflationLinkage = 2m }, new("Cash.ReserveGrowth.InflationLinkage", IssueKind.MustBeAtMost, 1m)),
        new CheckCase<PlanSettings>("a cash asset class that isn't defined", s => s.Cash.AssetClass = (AssetClass)9, new("Cash.AssetClass", IssueKind.NotDefined)),

        // Taxes
        new CheckCase<PlanSettings>("tax rules that break a rule", s => s.TaxRules.IncomeTax[0].Brackets[1].Rate = 1.5m, new("TaxRules.IncomeTax[0].Brackets[1].Rate", IssueKind.MustBeAtMost, 1m)),
        new CheckCase<PlanSettings>("box 3 rules of two classes that differ in more than their deemed return", s => s.TaxRules.Investments[0].Allowance = 1m, new("TaxRules.Investments[0]", IssueKind.RulesDisagree)),
        new CheckCase<PlanSettings>("two box 3 rules on savings in the same year", s => s.TaxRules.Savings[1].FromYear = 2028, new("TaxRules.Savings[1]", IssueKind.Overlaps)),
        new CheckCase<PlanSettings>("a negative income", s => s.You.Incomes[0].Amount = -1m, new("You.Incomes[0].Amount", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("a negative pension accrual", s => s.You.PensionAccrual = -1m, new("You.PensionAccrual", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("a partner's state pension year too early", s => s.Partner = new() { StatePensionYear = SettingsLimits.FirstYear - 1 }, new("Partner.StatePensionYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear)),
        new CheckCase<PlanSettings>("the net income without taxes", s => s.Taxed = false, new("NetIncomeFromTaxation", IssueKind.RequiresTaxes)),
        new CheckCase<PlanSettings>("maxing out without taxes", s => { s.Taxed = false; s.NetIncomeFromTaxation = false; }, new("Rules[1].YearlyAmount", IssueKind.RequiresTaxes)),
        new CheckCase<PlanSettings>("maxing out under rules without a deduction limit", s => s.TaxRules.PensionDeductionLimit = null, new("Rules[1].YearlyAmount", IssueKind.RequiresDeductionLimit)),
        new CheckCase<PlanSettings>("a partner's pension without a partner", s => s.Pension().HeldByPartner = true, new("Accounts[3].HeldByPartner", IssueKind.RequiresPartner)),

        // The cash flow
        new CheckCase<PlanSettings>("an income without a name", s => s.Incomes = [new() { Name = " ", MonthlyAmount = 100m }], new("Incomes[0].Name", IssueKind.Required)),
        new CheckCase<PlanSettings>("a negative rent", s => s.Rent!.MonthlyAmount = -1m, new("Rent.MonthlyAmount", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("a real target of nothing", s => s.LivingCosts!.RealTarget = new() { MonthlyAmount = 0m, Years = 2 }, new("LivingCosts.RealTarget.MonthlyAmount", IssueKind.MustBeAbove, 0m)),
        new CheckCase<PlanSettings>("a real target in no years", s => s.LivingCosts!.RealTarget = new() { MonthlyAmount = 2_000m, Years = 0 }, new("LivingCosts.RealTarget.Years", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<PlanSettings>("a real target on an amount of nothing", s => { s.LivingCosts!.MonthlyAmount = 0m; s.LivingCosts.RealTarget = new() { MonthlyAmount = 2_000m, Years = 2 }; }, new("LivingCosts.MonthlyAmount", IssueKind.MustBeAbove, 0m)),
        new CheckCase<PlanSettings>("a real target that doesn't rise with prices", s => { s.LivingCosts!.Growth = new() { Kind = GrowthKind.Stays }; s.LivingCosts.RealTarget = new() { MonthlyAmount = 2_000m, Years = 2 }; }, new("LivingCosts.Growth", IssueKind.MustFollowInflation)),
        new CheckCase<PlanSettings>("an expense from before the start", s => s.OtherExpenses = [new() { Name = "Opvang", MonthlyAmount = 10m, From = PlanSamples.InYear(2025) }], new("OtherExpenses[0].From.Year", IssueKind.MustBeAtLeast, 2026m)),
        new CheckCase<PlanSettings>("a month that doesn't exist", s => s.OtherExpenses = [new() { Name = "Opvang", MonthlyAmount = 10m, From = PlanSamples.InMonth(2027, 13) }], new("OtherExpenses[0].From.Month", IssueKind.MustBeAtMost, 12m)),
        new CheckCase<PlanSettings>("a year too late", s => s.OtherExpenses = [new() { Name = "Opvang", MonthlyAmount = 10m, Until = PlanSamples.InYear(SettingsLimits.LastYear + 1) }], new("OtherExpenses[0].Until.Year", IssueKind.MustBeAtMost, SettingsLimits.LastYear)),
        new CheckCase<PlanSettings>("an end that waits for an unknown milestone", s => s.Rent!.Until = PlanSamples.At("nope"), new("Rent.Until.MilestoneId", IssueKind.UnknownReference)),
        new CheckCase<PlanSettings>("a moment that isn't defined", s => s.Rent!.Until = new() { Kind = (MomentKind)9 }, new("Rent.Until.Kind", IssueKind.NotDefined)),

        // Accounts
        new CheckCase<PlanSettings>("an account without an id", s => s.Accounts[2].Id = "", new("Accounts[2].Id", IssueKind.Required)),
        new CheckCase<PlanSettings>("two accounts with one id", s => s.Accounts[2].Id = "savings", new("Accounts[2].Id", IssueKind.Duplicate)),
        new CheckCase<PlanSettings>("a milestone with an account's id", s => s.Accounts[2].Id = "goal", new("Milestones[0].Id", IssueKind.Duplicate)),
        new CheckCase<PlanSettings>("an account without a name", s => s.Accounts[0].Name = "", new("Accounts[0].Name", IssueKind.Required)),
        new CheckCase<PlanSettings>("two accounts with one name", s => s.Accounts[1].Name = "Spaarrekening", new("Accounts[1].Name", IssueKind.Duplicate)),
        new CheckCase<PlanSettings>("a mortgage named like an account", s => s.Accounts[1].Name = "Bank", new("Milestones[1].Home.Mortgages[0].Name", IssueKind.Duplicate)),
        new CheckCase<PlanSettings>("a pot below zero", s => s.Savings().StartingBalance = -1m, new("Accounts[0].StartingBalance", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("a pot's return at -100 %", s => s.Investments().Return = Samples.Between(-1m, 0.10m), new("Accounts[1].Return", IssueKind.MustBeAbove, -1m)),
        new CheckCase<PlanSettings>("a pot's asset class that isn't defined", s => s.Savings().AssetClass = (AssetClass)9, new("Accounts[0].AssetClass", IssueKind.NotDefined)),
        new CheckCase<PlanSettings>("a loan of nothing", s => s.CarLoan().Principal = 0m, new("Accounts[2].Principal", IssueKind.MustBeAbove, 0m)),
        new CheckCase<PlanSettings>("a loan without a term", s => s.CarLoan().TermInMonths = 0, new("Accounts[2].TermInMonths", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<PlanSettings>("a fixed-payment loan without a payment", s => s.CarLoan().RepaymentType = LoanRepaymentType.FixedPayment, new("Accounts[2].Payment", IssueKind.Required)),
        new CheckCase<PlanSettings>("a loan's repayment type that isn't defined", s => s.CarLoan().RepaymentType = (LoanRepaymentType)9, new("Accounts[2].RepaymentType", IssueKind.NotDefined)),
        new CheckCase<PlanSettings>("a debt of nothing", s => s.Accounts.Add(new DebtSetting { Id = "debt", Name = "Schuld", Owed = 0m, MonthlyRepayment = 50m }), new("Accounts[4].Owed", IssueKind.MustBeAbove, 0m)),
        new CheckCase<PlanSettings>("a debt without a repayment", s => s.Accounts.Add(new DebtSetting { Id = "debt", Name = "Schuld", Owed = 1_000m, MonthlyRepayment = 0m }), new("Accounts[4].MonthlyRepayment", IssueKind.MustBeAbove, 0m)),
        new CheckCase<PlanSettings>("a pension below zero", s => s.Pension().StartingBalance = -1m, new("Accounts[3].StartingBalance", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("negative years of saving", s => s.Pension().AccumulationYears = -1, new("Accounts[3].AccumulationYears", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("a pension without payouts", s => s.Pension().PayoutYears = 0, new("Accounts[3].PayoutYears", IssueKind.MustBeAtLeast, 1m)),

        // Homes owned from the start
        new CheckCase<PlanSettings>("a home without a name", s => s.Homes = [new() { Name = "", Value = 200_000m, IsOwnHome = false }], new("Homes[0].Name", IssueKind.Required)),
        new CheckCase<PlanSettings>("a negative home value", s => s.Homes = [new() { Name = "Huisje", Value = -1m, IsOwnHome = false }], new("Homes[0].Value", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("negative running costs", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, YearlyCostShare = -0.01m }], new("Homes[0].YearlyCostShare", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("a mortgage of a home owned from the start without what it owes", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, Mortgages = [new() { Name = "Lening" }] }], new("Homes[0].Mortgages[0].Principal", IssueKind.Required)),
        new CheckCase<PlanSettings>("a mortgage that owes nothing", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, Mortgages = [new() { Name = "Lening", Principal = 0m }] }], new("Homes[0].Mortgages[0].Principal", IssueKind.MustBeAbove, 0m)),
        new CheckCase<PlanSettings>("a mortgage at -100 %", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, Mortgages = [new() { Name = "Lening", Principal = 1_000m, InterestRate = -1m }] }], new("Homes[0].Mortgages[0].InterestRate", IssueKind.MustBeAbove, -1m)),
        new CheckCase<PlanSettings>("a mortgage without a term", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, Mortgages = [new() { Name = "Lening", Principal = 1_000m, TermYears = 0 }] }], new("Homes[0].Mortgages[0].TermYears", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<PlanSettings>("a mortgage that borrows less than its parts", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, Mortgages = [new() { Name = "Lening", Principal = 1_000m, AdditionalParts = [new() { Principal = 2_000m }] }] }], new("Homes[0].Mortgages[0].AdditionalParts", IssueKind.PartsExceedAmount)),
        new CheckCase<PlanSettings>("a follow-up rate at -100 %", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, Mortgages = [new() { Name = "Lening", Principal = 1_000m, FollowUpRate = Samples.Between(-1m, 0.05m) }] }], new("Homes[0].Mortgages[0].FollowUpRate", IssueKind.MustBeAbove, -1m)),
        new CheckCase<PlanSettings>("two own homes", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m }], new("Milestones[1].Home.IsOwnHome", IssueKind.TooManyOwnHomes)),
        new CheckCase<PlanSettings>("two homes with one name", s => s.Homes = [new() { Name = "Huis", Value = 200_000m, IsOwnHome = false }], new("Milestones[1].Home.Name", IssueKind.Duplicate)),

        // Milestones
        new CheckCase<PlanSettings>("a milestone without an id", s => s.Milestones[0].Id = "", new("Milestones[0].Id", IssueKind.Required)),
        new CheckCase<PlanSettings>("a milestone without a name", s => s.Milestones[0].Name = "", new("Milestones[0].Name", IssueKind.Required)),
        new CheckCase<PlanSettings>("two milestones with one name", s => s.Milestones[1].Name = "Spaardoel", new("Milestones[1].Name", IssueKind.Duplicate)),
        new CheckCase<PlanSettings>("a milestone that waits for a later one", s => s.Goal().NotBefore = PlanSamples.At("house"), new("Milestones[0].NotBefore.MilestoneId", IssueKind.NotEarlier)),
        new CheckCase<PlanSettings>("a milestone that waits for itself", s => s.Goal().NotBefore = PlanSamples.At("goal"), new("Milestones[0].NotBefore.MilestoneId", IssueKind.NotEarlier)),
        new CheckCase<PlanSettings>("a goal without pots", s => s.Goal().AccountIds = [], new("Milestones[0].AccountIds", IssueKind.Required)),
        new CheckCase<PlanSettings>("a goal that counts a pension", s => s.Goal().AccountIds = ["pension"], new("Milestones[0].AccountIds[0]", IssueKind.UnknownReference)),
        new CheckCase<PlanSettings>("a goal that counts a pot twice", s => s.Goal().AccountIds = ["savings", "savings"], new("Milestones[0].AccountIds[1]", IssueKind.Duplicate)),
        new CheckCase<PlanSettings>("a negative goal", s => s.Goal().Amount = -1m, new("Milestones[0].Amount", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("a down payment above the price", s => s.House().DownPaymentShare = 1.1m, new("Milestones[1].DownPaymentShare", IssueKind.MustBeAtMost, 1m)),
        new CheckCase<PlanSettings>("negative buying costs", s => s.House().CostsShare = -0.01m, new("Milestones[1].CostsShare", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("own funds without pots to pay them from", s => s.House().PaidFromIds = [], new("Milestones[1].PaidFromIds", IssueKind.Required)),
        new CheckCase<PlanSettings>("a purchase that pays from an unknown pot", s => s.House().PaidFromIds = ["nope"], new("Milestones[1].PaidFromIds[0]", IssueKind.UnknownReference)),
        new CheckCase<PlanSettings>("a purchase without mortgages and less than the whole price down", s => s.House().Home.Mortgages = [], new("Milestones[1].DownPaymentShare", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<PlanSettings>("a purchase whose every mortgage has a principal", s => s.House().Home.Mortgages[0].Principal = 100_000m, new("Milestones[1].Home.Mortgages", IssueKind.OneMortgageBorrowsTheRest)),
        new CheckCase<PlanSettings>("a purchase whose mortgages borrow more than the price leaves", s => s.House().Home.Mortgages[1].Principal = 340_000m, new("Milestones[1].Home.Mortgages", IssueKind.PartsExceedAmount)),
        new CheckCase<PlanSettings>("a purchase mortgage of nothing", s => s.House().Home.Mortgages[1].Principal = 0m, new("Milestones[1].Home.Mortgages[1].Principal", IssueKind.MustBeAbove, 0m)),

        // Rules
        new CheckCase<PlanSettings>("saving into an unknown pot", s => s.SaveIntoSavings().AccountId = "nope", new("Rules[0].AccountId", IssueKind.UnknownReference)),
        new CheckCase<PlanSettings>("saving into a pension", s => s.SaveIntoSavings().AccountId = "pension", new("Rules[0].AccountId", IssueKind.UnknownReference)),
        new CheckCase<PlanSettings>("saving no share", s => s.SaveIntoSavings().Share = 0m, new("Rules[0].Share", IssueKind.MustBeAbove, 0m)),
        new CheckCase<PlanSettings>("saving more than everything", s => s.SaveIntoSavings().Share = 1.5m, new("Rules[0].Share", IssueKind.MustBeAtMost, 1m)),
        new CheckCase<PlanSettings>("saving a negative amount", s => s.SaveIntoSavings().MonthlyAmount = -1m, new("Rules[0].MonthlyAmount", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("saving to a negative target", s => s.SaveIntoSavings().Target = -1m, new("Rules[0].Target", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("saving from pots without an amount or a target", s => s.SaveIntoSavings().PaidFromIds = ["investments"], new("Rules[0].PaidFromIds", IssueKind.RequiresAmountOrTarget)),
        new CheckCase<PlanSettings>("saving from the pot it saves into", s => { s.SaveIntoSavings().MonthlyAmount = 100m; s.SaveIntoSavings().PaidFromIds = ["savings"]; }, new("Rules[0].PaidFromIds[0]", IssueKind.PaysFromItself)),
        new CheckCase<PlanSettings>("a rule that ends at an unknown milestone", s => s.SaveIntoSavings().Until = PlanSamples.At("nope"), new("Rules[0].Until.MilestoneId", IssueKind.UnknownReference)),
        new CheckCase<PlanSettings>("paying into an unknown pension", s => s.MaxOut().PensionId = "nope", new("Rules[1].PensionId", IssueKind.UnknownReference)),
        new CheckCase<PlanSettings>("paying a negative amount into a pension", s => s.MaxOut().YearlyAmount = -1m, new("Rules[1].YearlyAmount", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PlanSettings>("paying into a pension from a pot twice", s => s.MaxOut().PaidFromIds = ["investments", "investments"], new("Rules[1].PaidFromIds[1]", IssueKind.Duplicate)),

        // Withdrawals
        new CheckCase<PlanSettings>("withdrawals from an unknown pot", s => s.Withdrawals = ["savings", "nope"], new("Withdrawals[1]", IssueKind.UnknownReference)),
        new CheckCase<PlanSettings>("withdrawals from a pot twice", s => s.Withdrawals = ["savings", "savings"], new("Withdrawals[1]", IssueKind.Duplicate)),
        new CheckCase<PlanSettings>("withdrawals from a debt", s => { s.Accounts.Add(new DebtSetting { Id = "debt", Name = "Schuld", Owed = 1_000m, MonthlyRepayment = 50m }); s.Withdrawals = ["debt"]; }, new("Withdrawals[0]", IssueKind.UnknownReference)),
    ];

    // Each is a rule of the plan engine, of an account's engine, or of the mapping, so the page must catch it first.
    public static TheoryData<RuleCase<PlanSettings>> EngineRules =>
    [
        new RuleCase<PlanSettings>("a negative reserve", s => s.Cash.Reserve = -1m),
        new RuleCase<PlanSettings>("a cash asset class that isn't defined", s => s.Cash.AssetClass = (AssetClass)9),
        new RuleCase<PlanSettings>("the net income without taxes", s => { s.Taxed = false; s.MaxOut().YearlyAmount = 1_000m; }),
        new RuleCase<PlanSettings>("maxing out without taxes", s => { s.Taxed = false; s.NetIncomeFromTaxation = false; }),
        new RuleCase<PlanSettings>("a partner's pension without a partner", s => s.Pension().HeldByPartner = true),
        new RuleCase<PlanSettings>("an income without a name", s => s.Incomes = [new() { Name = "", MonthlyAmount = 100m }]),
        new RuleCase<PlanSettings>("a negative rent", s => s.Rent!.MonthlyAmount = -1m),
        new RuleCase<PlanSettings>("a real target of nothing", s => s.LivingCosts!.RealTarget = new() { MonthlyAmount = 0m, Years = 2 }),
        new RuleCase<PlanSettings>("a real target that doesn't rise with prices", s => { s.LivingCosts!.Growth = new() { Kind = GrowthKind.Stays }; s.LivingCosts.RealTarget = new() { MonthlyAmount = 2_000m, Years = 2 }; }),
        new RuleCase<PlanSettings>("an expense from before the start", s => s.OtherExpenses = [new() { Name = "Opvang", MonthlyAmount = 10m, From = PlanSamples.InYear(2025) }]),
        new RuleCase<PlanSettings>("an end that waits for an unknown milestone", s => s.Rent!.Until = PlanSamples.At("nope")),
        new RuleCase<PlanSettings>("an account without a name", s => s.Accounts[0].Name = ""),
        new RuleCase<PlanSettings>("two accounts with one name", s => s.Accounts[1].Name = "Spaarrekening"),
        new RuleCase<PlanSettings>("a mortgage named like an account", s => s.Accounts[1].Name = "Bank"),
        new RuleCase<PlanSettings>("a pot's asset class that isn't defined", s => s.Savings().AssetClass = (AssetClass)9),
        new RuleCase<PlanSettings>("a loan of nothing", s => s.CarLoan().Principal = 0m),
        new RuleCase<PlanSettings>("a loan without a term", s => s.CarLoan().TermInMonths = 0),
        new RuleCase<PlanSettings>("a fixed-payment loan without a payment", s => s.CarLoan().RepaymentType = LoanRepaymentType.FixedPayment),
        new RuleCase<PlanSettings>("a debt without a repayment", s => s.Accounts.Add(new DebtSetting { Id = "debt", Name = "Schuld", Owed = 1_000m, MonthlyRepayment = 0m })),
        new RuleCase<PlanSettings>("a pension below zero", s => s.Pension().StartingBalance = -1m),
        new RuleCase<PlanSettings>("negative years of saving", s => s.Pension().AccumulationYears = -1),
        new RuleCase<PlanSettings>("a pension without payouts", s => s.Pension().PayoutYears = 0),
        new RuleCase<PlanSettings>("a negative home value", s => s.Homes = [new() { Name = "Huisje", Value = -1m, IsOwnHome = false }]),
        new RuleCase<PlanSettings>("negative running costs", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, YearlyCostShare = -0.01m }]),
        new RuleCase<PlanSettings>("a mortgage of a home owned from the start without what it owes", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, Mortgages = [new() { Name = "Lening" }] }]),
        new RuleCase<PlanSettings>("a mortgage that owes nothing", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, Mortgages = [new() { Name = "Lening", Principal = 0m }] }]),
        new RuleCase<PlanSettings>("a mortgage that borrows less than its parts", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m, IsOwnHome = false, Mortgages = [new() { Name = "Lening", Principal = 1_000m, AdditionalParts = [new() { Principal = 2_000m }] }] }]),
        new RuleCase<PlanSettings>("two own homes", s => s.Homes = [new() { Name = "Huisje", Value = 200_000m }]),
        new RuleCase<PlanSettings>("two homes with one name", s => s.Homes = [new() { Name = "Huis", Value = 200_000m, IsOwnHome = false }]),
        new RuleCase<PlanSettings>("a milestone without a name", s => s.Milestones[0].Name = ""),
        new RuleCase<PlanSettings>("two milestones with one name", s => s.Milestones[1].Name = "Spaardoel"),
        new RuleCase<PlanSettings>("a milestone that waits for a later one", s => s.Goal().NotBefore = PlanSamples.At("house")),
        new RuleCase<PlanSettings>("a goal without pots", s => s.Goal().AccountIds = []),
        new RuleCase<PlanSettings>("a goal that counts a pension", s => s.Goal().AccountIds = ["pension"]),
        new RuleCase<PlanSettings>("a goal that counts a pot twice", s => s.Goal().AccountIds = ["savings", "savings"]),
        new RuleCase<PlanSettings>("a negative goal", s => s.Goal().Amount = -1m),
        new RuleCase<PlanSettings>("a down payment above the price", s => s.House().DownPaymentShare = 1.1m),
        new RuleCase<PlanSettings>("negative buying costs", s => s.House().CostsShare = -0.01m),
        new RuleCase<PlanSettings>("own funds without pots to pay them from", s => s.House().PaidFromIds = []),
        new RuleCase<PlanSettings>("a purchase without mortgages and less than the whole price down", s => s.House().Home.Mortgages = []),
        new RuleCase<PlanSettings>("a purchase whose every mortgage has a principal", s => s.House().Home.Mortgages[0].Principal = 100_000m),
        new RuleCase<PlanSettings>("a purchase whose mortgages borrow more than the price leaves", s => s.House().Home.Mortgages[1].Principal = 340_000m),
        new RuleCase<PlanSettings>("saving into an unknown pot", s => s.SaveIntoSavings().AccountId = "nope"),
        new RuleCase<PlanSettings>("saving into a pension", s => s.SaveIntoSavings().AccountId = "pension"),
        new RuleCase<PlanSettings>("saving no share", s => s.SaveIntoSavings().Share = 0m),
        new RuleCase<PlanSettings>("saving more than everything", s => s.SaveIntoSavings().Share = 1.5m),
        new RuleCase<PlanSettings>("saving a negative amount", s => s.SaveIntoSavings().MonthlyAmount = -1m),
        new RuleCase<PlanSettings>("saving to a negative target", s => s.SaveIntoSavings().Target = -1m),
        new RuleCase<PlanSettings>("saving from pots without an amount or a target", s => s.SaveIntoSavings().PaidFromIds = ["investments"]),
        new RuleCase<PlanSettings>("saving from the pot it saves into", s => { s.SaveIntoSavings().MonthlyAmount = 100m; s.SaveIntoSavings().PaidFromIds = ["savings"]; }),
        new RuleCase<PlanSettings>("paying into an unknown pension", s => s.MaxOut().PensionId = "nope"),
        new RuleCase<PlanSettings>("paying a negative amount into a pension", s => s.MaxOut().YearlyAmount = -1m),
        new RuleCase<PlanSettings>("paying into a pension from a pot twice", s => s.MaxOut().PaidFromIds = ["investments", "investments"]),
        new RuleCase<PlanSettings>("withdrawals from an unknown pot", s => s.Withdrawals = ["savings", "nope"]),
        new RuleCase<PlanSettings>("withdrawals from a pot twice", s => s.Withdrawals = ["savings", "savings"]),
        new RuleCase<PlanSettings>("tax rules that break a rule", s => s.TaxRules.IncomeTax[0].Brackets[1].Rate = 1.5m),
        new RuleCase<PlanSettings>("box 3 rules of two classes that differ in more than their deemed return", s => s.TaxRules.Investments[0].Allowance = 1m),
        new RuleCase<PlanSettings>("two box 3 rules on savings in the same year", s => s.TaxRules.Savings[1].FromYear = 2028),
    ];

    [Theory]
    [MemberData(nameof(Checks))]
    public void Check_reports_a_setting_that_breaks_a_rule(CheckCase<PlanSettings> check)
    {
        var plan = PlanSettings.Example();
        check.Change(plan);

        plan.Check().ShouldContain(check.Issue);
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_without_the_limits_too(RuleCase<PlanSettings> rule)
    {
        var plan = PlanSamples.Example(years: 1, runs: 100);
        rule.Change(plan);

        plan.Check(limits: false).ShouldNotBeEmpty();
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_by_a_check_first(RuleCase<PlanSettings> rule)
    {
        var plan = PlanSamples.Example(years: 1, runs: 100);
        rule.Change(plan);

        plan.Check().ShouldNotBeEmpty();
        Expect.Rejects(() =>
            new ScenarioPlanCalculator(plan.ToOptions(), plan.Scenarios.ToRandomSource(), plan.Scenarios.ToRandomOptions())
                .CalculatePeriods(plan.StartingCash, 12));
    }

    [Fact]
    public void Values_an_untaxed_plan_ignores_are_not_checked()
    {
        var plan = PlanSamples.Saver();
        plan.TaxRules = new TaxSystemData { IncomeTax = null! };
        plan.Cash.AssetClass = (AssetClass)9;
        plan.Partner = new TaxpayerSetting { StatePensionYear = 0, PensionAccrual = -1m };
        plan.You.Incomes = [new IncomeSetting { Amount = -1m }];

        plan.Check().ShouldBeEmpty();
    }

    [Fact]
    public void A_savings_goal_reached_later_than_another_may_wait_for_it()
    {
        var plan = PlanSettings.Example();
        plan.House().NotBefore = PlanSamples.At("goal");

        plan.Check().ShouldBeEmpty();
    }

    [Fact]
    public void A_debt_is_a_valid_account_with_its_repayment()
    {
        var plan = PlanSettings.Example();
        plan.Accounts.Add(new DebtSetting { Id = "debt", Name = "Familieschuld", Owed = 5_000m, MonthlyRepayment = 100m });

        plan.Check().ShouldBeEmpty();
    }
}
