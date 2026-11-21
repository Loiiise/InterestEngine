namespace InterestEngine.Plan.Tests;

// The pensions and the contributions to them are checked when the calculator is created. Every test changes one thing in
// a plan that contributes to a pension, partly from savings.
public class PensionValidationTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen", startingBalance: 5_000m);
    private static readonly PensionAccount Pension =
        Plans.Pension("Lijfrente", 0.05m, accumulationYears: 20, payoutYears: 15);

    [Fact]
    public void Accepts_a_pension_and_contributions() => Should.NotThrow(() => new PlanCalculator(Full()));

    [Fact]
    public void Accepts_several_pensions()
    {
        var other = Plans.Pension("Lijfrenteverzekering", 0.04m, accumulationYears: 10, payoutYears: 10);

        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Accounts = [Savings, Pension, other],
            Allocation = [Contribution(), new ContributeToPension { Account = other, YearlyAmount = 1_000m }],
        }));
    }

    [Fact]
    public void Rejects_a_pension_without_options() => RejectPension<ArgumentException>(Pension with { Options = null! });

    [Fact]
    public void Rejects_a_pension_with_a_contribution_of_its_own() =>
        RejectPension<ArgumentException>(Pension with { Options = Pension.Options with { Contribution = 1_000m } });

    [Fact]
    public void Rejects_a_pension_with_a_contribution_increase_of_its_own() =>
        RejectPension<ArgumentException>(Pension with
        {
            Options = Pension.Options with { AnnualContributionIncrease = 0.02m },
        });

    [Fact]
    public void Rejects_a_pension_with_a_contribution_inflation_linkage_of_its_own() =>
        RejectPension<ArgumentException>(Pension with
        {
            Options = Pension.Options with { ContributionInflationLinkage = 1m },
        });

    [Fact]
    public void Rejects_a_pension_with_an_inflation_of_its_own() =>
        RejectPension<ArgumentException>(Pension with
        {
            Options = Pension.Options with { AnnualInflationRate = Rate.Fixed(0.02m) },
        });

    [Fact]
    public void Rejects_a_taxed_pension() =>
        RejectPension<ArgumentException>(Pension with
        {
            Options = Pension.Options with { Taxation = new Taxation { System = new TaxSystem(), StartYear = 2026 } },
        });

    [Fact]
    public void Rejects_a_negative_starting_balance() =>
        RejectPension<ArgumentOutOfRangeException>(Pension with { StartingBalance = -1m });

    [Fact]
    public void Rejects_a_pension_with_fewer_than_one_payout_year() =>
        RejectPension<ArgumentOutOfRangeException>(Pension with { Options = Pension.Options with { PayoutYears = 0 } });

    [Fact]
    public void Rejects_a_pension_named_like_another_account() =>
        RejectPension<ArgumentException>(Pension with { Name = Savings.Name });

    [Fact]
    public void Rejects_contributing_without_a_pension() =>
        Reject<ArgumentException>(Full() with { Allocation = [Contribution() with { Account = null! }] });

    [Fact]
    public void Rejects_contributing_to_a_pension_that_is_not_in_the_plan() =>
        Reject<ArgumentException>(Full() with
        {
            Allocation = [Contribution() with { Account = Plans.Pension("Elders", 0.05m, 10, 10) }],
        });

    [Fact]
    public void Rejects_a_negative_yearly_amount() =>
        Reject<ArgumentOutOfRangeException>(Full() with { Allocation = [Contribution() with { YearlyAmount = -1m }] });

    [Fact]
    public void Rejects_null_pots_to_pay_a_contribution_from() =>
        Reject<ArgumentException>(Full() with { Allocation = [Contribution() with { PaidFrom = null! }] });

    [Fact]
    public void Rejects_a_null_pot_to_pay_a_contribution_from() =>
        Reject<ArgumentException>(Full() with { Allocation = [Contribution() with { PaidFrom = [Savings, null!] }] });

    [Fact]
    public void Rejects_paying_a_contribution_from_a_pot_that_is_not_in_the_plan() =>
        Reject<ArgumentException>(Full() with
        {
            Allocation = [Contribution() with { PaidFrom = [Plans.Pot("Elders")] }],
        });

    [Fact]
    public void Rejects_paying_a_contribution_from_a_pot_twice() =>
        Reject<ArgumentException>(Full() with { Allocation = [Contribution() with { PaidFrom = [Savings, Savings] }] });

    [Fact]
    public void Rejects_a_ranged_return_without_a_rate_selector() =>
        RejectPension<ArgumentException>(Pension with
        {
            Options = Pension.Options with { AnnualInterestRate = Rate.Range(0.02m, 0.08m) },
        });

    [Fact]
    public void Accepts_a_ranged_return_with_a_rate_selector() =>
        Should.NotThrow(() => new PlanCalculator(
            WithPension(Pension with { Options = Pension.Options with { AnnualInterestRate = Rate.Range(0.02m, 0.08m) } }),
            new ScenarioRateSelector(Scenario.Average)));

    /// <summary>A plan that contributes to a pension, partly from savings; it is valid.</summary>
    private static PlanOptions Full() =>
        new() { Accounts = [Savings, Pension], Allocation = [Contribution()] };

    private static ContributeToPension Contribution() =>
        new() { Account = Pension, YearlyAmount = 2_000m, PaidFrom = [Savings] };

    /// <summary>The full plan with its pension replaced, contributions included.</summary>
    private static PlanOptions WithPension(PensionAccount pension) =>
        Full() with
        {
            Accounts = [Savings, pension],
            Allocation = [Contribution() with { Account = pension }],
        };

    private static void RejectPension<TException>(PensionAccount pension)
        where TException : Exception =>
        Reject<TException>(WithPension(pension));

    private static void Reject<TException>(PlanOptions options)
        where TException : Exception =>
        Should.Throw<TException>(() => new PlanCalculator(options));
}
