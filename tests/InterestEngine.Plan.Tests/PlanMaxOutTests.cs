namespace InterestEngine.Plan.Tests;

// A contribution to a pension without an amount contributes the most that can be deducted (max out): the year's deduction
// limit, minus what the contributions before it in the year took of it, from cash above the reserve and then from its
// pots. A limit of 4,000 under a flat 40 % keeps the hand-checked values round.
public class PlanMaxOutTests
{
    private static readonly PensionAccount Pension = Plans.Pension("Lijfrente", 0m, accumulationYears: 5, payoutYears: 5);
    private static readonly PensionAccount Other =
        Plans.Pension("Lijfrenteverzekering", 0m, accumulationYears: 5, payoutYears: 5);

    private static readonly TaxSystem LimitOf4000 = PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = _ => 4_000m };

    [Fact]
    public void A_contribution_contributes_the_most_that_can_be_deducted_unless_it_has_an_amount() =>
        new ContributeToPension { Account = Pension }.YearlyAmount.ShouldBeNull();

    [Fact]
    public void Without_an_amount_a_contribution_takes_the_deduction_limit()
    {
        var results = Calculate(
            Taxed(LimitOf4000) with { Accounts = [Pension], Allocation = [PlanTaxes.MaxOut(Pension)] },
            10_000m,
            12);

        results[0].Accounts[Pension].Deposits.Nominal.ShouldBe(4_000m);
        results[11].IncomeTaxOf().DeductedContributions.Nominal.ShouldBe(4_000m);
        results[11].IncomeTaxOf().Settlement.Nominal.ShouldBe(-1_600m);
    }

    [Fact]
    public void The_limit_follows_its_formula_on_the_own_income()
    {
        var system = PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = context => 0.1m * context.PreviousYearIncome };

        Calculate(Taxed(system) with { Accounts = [Pension], Allocation = [PlanTaxes.MaxOut(Pension)] }, 10_000m, 1)[0]
            .Accounts[Pension].Deposits.Nominal.ShouldBe(5_000m);
    }

    [Fact]
    public void Without_an_amount_it_takes_what_the_contributions_before_it_left()
    {
        var result = Calculate(
            Taxed(LimitOf4000) with
            {
                Accounts = [Pension, Other],
                Allocation = [PlanTaxes.Contribute(Pension, 1_500m), PlanTaxes.MaxOut(Other)],
            },
            10_000m,
            1)[0];

        result.Accounts[Other].Deposits.Nominal.ShouldBe(2_500m);
    }

    [Fact]
    public void A_contribution_with_an_amount_after_one_without_still_contributes_in_full()
    {
        var results = Calculate(
            Taxed(LimitOf4000) with
            {
                Accounts = [Pension, Other],
                Allocation = [PlanTaxes.MaxOut(Pension), PlanTaxes.Contribute(Other, 1_000m)],
            },
            10_000m,
            12);

        results[0].Accounts[Pension].Deposits.Nominal.ShouldBe(4_000m);
        results[0].Accounts[Other].Deposits.Nominal.ShouldBe(1_000m);
        results[11].IncomeTaxOf().DeductedContributions.Nominal.ShouldBe(4_000m);
    }

    [Fact]
    public void A_second_contribution_without_an_amount_finds_the_limit_used() =>
        Calculate(
                Taxed(LimitOf4000) with
                {
                    Accounts = [Pension],
                    Allocation = [PlanTaxes.MaxOut(Pension), PlanTaxes.MaxOut(Pension)],
                },
                10_000m,
                1)[0]
            .Accounts[Pension].Deposits.Nominal.ShouldBe(4_000m);

    [Fact]
    public void Without_an_amount_it_pays_from_cash_above_the_reserve_and_then_from_its_pots()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 10_000m);
        var options = Taxed(LimitOf4000) with
        {
            Cash = new CashOptions { Reserve = 2_000m, ReserveIndexation = Indexation.None },
            Accounts = [savings, Pension],
            Allocation = [PlanTaxes.MaxOut(Pension) with { PaidFrom = [savings] }],
        };

        var result = Calculate(options, 3_000m, 1)[0];

        result.Accounts[Pension].Deposits.Nominal.ShouldBe(4_000m);
        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(3_000m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(2_000m);
    }

    [Fact]
    public void Without_an_amount_it_contributes_in_the_pensions_accumulation_years_only()
    {
        var pension = Plans.Pension("Lijfrente", 0m, accumulationYears: 1, payoutYears: 5);

        var results = Calculate(
            Taxed(LimitOf4000) with { Accounts = [pension], Allocation = [PlanTaxes.MaxOut(pension)] },
            10_000m,
            13);

        results[0].Accounts[pension].Deposits.Nominal.ShouldBe(4_000m);
        results[12].Accounts[pension].Deposits.ShouldBe(default(Amount));
    }

    [Fact]
    public void A_limit_of_0_contributes_nothing()
    {
        var system = PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = _ => -100m };

        Calculate(Taxed(system) with { Accounts = [Pension], Allocation = [PlanTaxes.MaxOut(Pension)] }, 10_000m, 1)[0]
            .Accounts[Pension].Deposits.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_limit_rises_with_the_tax_amounts()
    {
        var options = Taxed(LimitOf4000) with
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Accounts = [Pension],
            Allocation = [PlanTaxes.MaxOut(Pension)],
        };

        Calculate(options, 20_000m, 13)[12]
            .Accounts[Pension].Deposits.Nominal.ShouldBeApproximately(4_000m * Plans.YearOfOnePercentAMonth);
    }

    [Fact]
    public void Without_an_amount_its_indexation_changes_nothing()
    {
        var options = Taxed(LimitOf4000) with
        {
            Accounts = [Pension],
            Allocation = [PlanTaxes.MaxOut(Pension) with { AmountIndexation = new Indexation { AnnualIncrease = 0.5m } }],
        };

        Calculate(options, 20_000m, 13)[12].Accounts[Pension].Deposits.Nominal.ShouldBe(4_000m);
    }

    /// <summary>A plan taxed under a system from 2026, for an own income of 50,000 in every year.</summary>
    private static PlanOptions Taxed(TaxSystem system) => new() { Taxation = PlanTaxes.Of(system) };

    private static IReadOnlyList<PlanPeriodResult> Calculate(PlanOptions options, decimal startingAmount, int months) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
