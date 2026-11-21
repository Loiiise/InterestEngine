namespace InterestEngine.Plan.Tests;

// The homes, their mortgages and the purchases are checked when the calculator is created. Every test changes one thing in
// a plan that owns a holiday home with a mortgage and buys a home with two mortgages.
public class HomeValidationTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen", startingBalance: 10_000m);

    public static TheoryData<decimal> NotPositive => [0m, -1m];

    public static TheoryData<decimal> SharesOutOfRange => [-0.1m, 1.1m];

    [Fact]
    public void Accepts_homes_and_a_purchase() => Should.NotThrow(() => new PlanCalculator(Full()));

    [Fact]
    public void Rejects_null_homes() => Reject<ArgumentException>(Full() with { Homes = null! });

    [Fact]
    public void Rejects_a_null_home() => Reject<ArgumentException>(Full() with { Homes = [null!] });

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Rejects_a_home_without_a_name(string? name) =>
        Reject<ArgumentException>(Full() with { Homes = [Owned() with { Name = name! }] });

    [Fact]
    public void Rejects_two_homes_with_the_same_name() =>
        Reject<ArgumentException>(Full() with { Homes = [Owned() with { Name = "Huis" }] });

    [Fact]
    public void Rejects_a_negative_home_value() =>
        Reject<ArgumentOutOfRangeException>(Full() with { Homes = [Owned() with { Value = -1m }] });

    [Fact]
    public void Rejects_a_negative_yearly_cost_share() =>
        Reject<ArgumentOutOfRangeException>(Full() with { Homes = [Owned() with { YearlyCostShare = -0.01m }] });

    [Fact]
    public void Rejects_null_mortgages() =>
        Reject<ArgumentException>(Full() with { Homes = [Owned() with { Mortgages = null! }] });

    [Fact]
    public void Rejects_a_null_mortgage() =>
        Reject<ArgumentException>(Full() with { Homes = [Owned() with { Mortgages = [null!] }] });

    [Fact]
    public void Rejects_a_mortgage_without_options() =>
        RejectOwnedMortgage<ArgumentException>(OwnedMortgage() with { Options = null! });

    [Fact]
    public void Rejects_a_mortgage_with_an_inflation_of_its_own() =>
        RejectOwnedMortgage<ArgumentException>(OwnedMortgage() with
        {
            Options = OwnedMortgage().Options with { AnnualInflationRate = Rate.Fixed(0.02m) },
        });

    [Fact]
    public void Rejects_a_taxed_mortgage() =>
        RejectOwnedMortgage<ArgumentException>(OwnedMortgage() with
        {
            Options = OwnedMortgage().Options with { Taxation = new Taxation { System = new TaxSystem(), StartYear = 2026 } },
        });

    [Fact]
    public void Rejects_a_mortgage_with_a_home_value_of_its_own() =>
        RejectOwnedMortgage<ArgumentException>(OwnedMortgage() with
        {
            Options = OwnedMortgage().Options with { HomeValue = 200_000m },
        });

    [Fact]
    public void Rejects_a_mortgage_with_an_undefined_repayment_type() =>
        RejectOwnedMortgage<ArgumentOutOfRangeException>(OwnedMortgage() with
        {
            Options = OwnedMortgage().Options with { RepaymentType = (MortgageRepaymentType)42 },
        });

    [Fact]
    public void Rejects_a_mortgage_of_a_home_owned_from_the_start_without_a_principal() =>
        RejectOwnedMortgage<ArgumentException>(OwnedMortgage() with { Principal = null });

    [Theory]
    [MemberData(nameof(NotPositive))]
    public void Rejects_a_principal_that_is_not_positive(decimal principal) =>
        RejectOwnedMortgage<ArgumentOutOfRangeException>(OwnedMortgage() with { Principal = principal });

    [Fact]
    public void Rejects_a_mortgage_of_two_homes()
    {
        var shared = OwnedMortgage();

        Reject<ArgumentException>(Full() with
        {
            Homes = [Owned() with { Mortgages = [shared] }, Owned() with { Name = "Garage", Mortgages = [shared] }],
        });
    }

    [Fact]
    public void Rejects_a_mortgage_named_like_another_account() =>
        RejectOwnedMortgage<ArgumentException>(OwnedMortgage() with { Name = Savings.Name });

    [Fact]
    public void Rejects_two_mortgages_with_the_same_name() =>
        RejectOwnedMortgage<ArgumentException>(OwnedMortgage() with { Name = "Bank" });

    [Fact]
    public void Rejects_a_mortgage_among_the_accounts() =>
        Reject<ArgumentException>(Full() with { Accounts = [Savings, Plans.Mortgage("Los", 1_000m)] });

    [Fact]
    public void Rejects_two_own_homes() =>
        Reject<ArgumentException>(Full() with { Homes = [Owned() with { IsOwnHome = true }] });

    [Fact]
    public void Accepts_an_own_home_with_homes_that_are_not_lived_in() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Homes = [Owned(), Owned() with { Name = "Garage", Mortgages = [] }],
        }));

    [Fact]
    public void Rejects_a_home_that_is_owned_and_bought()
    {
        var options = Full();

        Reject<ArgumentException>(options with { Homes = [Purchase().Home] });
    }

    [Fact]
    public void Rejects_a_purchase_without_a_home() => RejectPurchase<ArgumentException>(Purchase() with { Home = null! });

    [Theory]
    [MemberData(nameof(SharesOutOfRange))]
    public void Rejects_a_down_payment_share_that_is_not_from_0_to_1(decimal share) =>
        RejectPurchase<ArgumentOutOfRangeException>(Purchase() with { DownPaymentShare = share });

    [Fact]
    public void Rejects_a_negative_costs_share() =>
        RejectPurchase<ArgumentOutOfRangeException>(Purchase() with { CostsShare = -0.01m });

    [Fact]
    public void Rejects_null_pots_to_pay_a_purchase_from() =>
        RejectPurchase<ArgumentException>(Purchase() with { PaidFrom = null! });

    [Fact]
    public void Rejects_a_null_pot_to_pay_a_purchase_from() =>
        RejectPurchase<ArgumentException>(Purchase() with { PaidFrom = [Savings, null!] });

    [Fact]
    public void Rejects_paying_a_purchase_from_a_pot_that_is_not_in_the_plan() =>
        RejectPurchase<ArgumentException>(Purchase() with { PaidFrom = [Plans.Pot("Elders")] });

    [Fact]
    public void Rejects_paying_a_purchase_from_a_pot_twice() =>
        RejectPurchase<ArgumentException>(Purchase() with { PaidFrom = [Savings, Savings] });

    [Fact]
    public void Rejects_a_purchase_with_own_funds_and_no_pots_to_pay_them_from() =>
        RejectPurchase<ArgumentException>(Purchase() with { PaidFrom = [] });

    [Fact]
    public void Accepts_a_purchase_without_own_funds_or_pots_to_pay_them_from() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Milestones = [Purchase() with { DownPaymentShare = 0m, CostsShare = 0m, PaidFrom = [] }],
        }));

    [Fact]
    public void Rejects_a_purchase_whose_mortgages_all_have_a_principal() =>
        RejectPurchase<ArgumentException>(Purchase() with
        {
            Home = Purchase().Home with { Mortgages = [Plans.Mortgage("Bank", 70_000m), Plans.Mortgage("Familie", 20_000m)] },
        });

    [Fact]
    public void Rejects_a_purchase_with_two_mortgages_without_a_principal() =>
        RejectPurchase<ArgumentException>(Purchase() with
        {
            Home = Purchase().Home with { Mortgages = [Plans.Mortgage("Bank"), Plans.Mortgage("Familie")] },
        });

    [Fact]
    public void Rejects_a_purchase_whose_principals_borrow_more_than_the_price_leaves() =>
        RejectPurchase<ArgumentException>(Purchase() with
        {
            Home = Purchase().Home with { Mortgages = [Plans.Mortgage("Bank"), Plans.Mortgage("Familie", 280_000m)] },
        });

    [Fact]
    public void Rejects_a_purchase_without_mortgages_that_does_not_pay_the_whole_price() =>
        RejectPurchase<ArgumentException>(Purchase() with { Home = Purchase().Home with { Mortgages = [] } });

    [Fact]
    public void Accepts_a_purchase_without_mortgages_that_pays_the_whole_price() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Milestones = [Purchase() with { Home = Purchase().Home with { Mortgages = [] }, DownPaymentShare = 1m }],
        }));

    [Fact]
    public void Rejects_a_ranged_follow_up_rate_without_a_rate_selector() =>
        RejectOwnedMortgage<ArgumentException>(OwnedMortgage() with
        {
            Options = OwnedMortgage().Options with { FollowUpAnnualInterestRate = Rate.Range(0.03m, 0.06m) },
        });

    [Fact]
    public void Accepts_a_ranged_follow_up_rate_with_a_rate_selector() =>
        Should.NotThrow(() => new PlanCalculator(
            WithOwnedMortgage(OwnedMortgage() with
            {
                Options = OwnedMortgage().Options with { FollowUpAnnualInterestRate = Rate.Range(0.03m, 0.06m) },
            }),
            new ScenarioRateSelector(Scenario.Average)));

    /// <summary>A plan that owns a holiday home with a mortgage and buys a home with two mortgages; it is valid.</summary>
    private static PlanOptions Full() =>
        new() { Accounts = [Savings], Homes = [Owned()], Milestones = [Purchase()] };

    private static MortgageAccount OwnedMortgage() => Plans.Mortgage("Vakantiehypotheek", 100_000m);

    private static Home Owned() => Plans.Home("Vakantiehuis", 200_000m, OwnedMortgage()) with { IsOwnHome = false };

    private static HomePurchase Purchase() =>
        new()
        {
            Name = "Huis gekocht",
            Home = Plans.Home("Huis", 300_000m, Plans.Mortgage("Bank"), Plans.Mortgage("Familie", 20_000m)),
            DownPaymentShare = 0.1m,
            CostsShare = 0.05m,
            PaidFrom = [Savings],
        };

    private static PlanOptions WithOwnedMortgage(MortgageAccount mortgage) =>
        Full() with { Homes = [Owned() with { Mortgages = [mortgage] }] };

    private static void RejectOwnedMortgage<TException>(MortgageAccount mortgage)
        where TException : Exception =>
        Reject<TException>(WithOwnedMortgage(mortgage));

    private static void RejectPurchase<TException>(HomePurchase purchase)
        where TException : Exception =>
        Reject<TException>(Full() with { Milestones = [purchase] });

    private static void Reject<TException>(PlanOptions options)
        where TException : Exception =>
        Should.Throw<TException>(() => new PlanCalculator(options));
}
