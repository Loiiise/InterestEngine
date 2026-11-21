namespace InterestEngine.Plan.Tests;

// The taxes on capital of a taxed plan. Every pot with an asset class pays the taxes of its class the way a pot calculated
// on its own does: those on what it holds from the pot at the end of every year, and those on the gains its withdrawals
// realized from cash. Cash with an asset class pays the taxes on what it holds, and a home that isn't the own home pays the
// taxes on real estate from cash. A tax of 1 % on wealth keeps the hand-checked values round.
public class PlanCapitalTaxTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen", startingBalance: 100_000m).Taxed(AssetClass.Savings);
    private static readonly TaxSystem OnSavings = new() { Savings = [PlanTaxes.Wealth(0.01m)] };
    private static readonly TaxSystem OnRealEstate = new() { RealEstate = [PlanTaxes.Wealth(0.01m)] };

    [Fact]
    public void A_pot_with_an_asset_class_pays_the_taxes_of_its_class_at_the_end_of_every_year()
    {
        var results = Calculate(Taxed(OnSavings) with { Accounts = [Savings] }, 1_000m, 24);

        results.Take(11).ShouldAllBe(result => result.Taxes == default(Amount));
        results[11].Accounts[Savings].Tax.Nominal.ShouldBe(1_000m);
        results[11].Accounts[Savings].ClosingBalance.Nominal.ShouldBe(99_000m);
        results[11].Taxes.Nominal.ShouldBe(1_000m);
        results[23].Accounts[Savings].Tax.Nominal.ShouldBe(990m);
        results[23].Accounts[Savings].ClosingBalance.Nominal.ShouldBe(98_010m);
    }

    [Fact]
    public void A_pot_pays_its_tax_itself_and_its_engine_reports_it()
    {
        var result = Calculate(Taxed(OnSavings) with { Accounts = [Savings] }, 1_000m, 12)[11];

        result.Of(Savings).ShouldNotBeNull().Tax.Nominal.ShouldBe(1_000m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void A_taxed_pot_grows_as_a_pot_calculated_on_its_own_under_the_same_taxation()
    {
        var pot = Plans.Pot("Beleggen", 0.05m, 50_000m).Taxed(AssetClass.Investments);
        var taxation = PlanTaxes.Of(new TaxSystem { Investments = [PlanTaxes.ActualReturn(0.3m)] });
        var inflation = Rate.Fixed(0.02m);

        var expected = new CompoundInterestCalculator(pot.Options with { Taxation = taxation, AnnualInflationRate = inflation })
            .CalculatePeriods(50_000m, 36);
        var actual = Calculate(new PlanOptions { AnnualInflationRate = inflation, Taxation = taxation, Accounts = [pot] }, 0m, 36)
            .Select(result => result.Of(pot).ShouldNotBeNull())
            .ToList();

        actual.Select(result => result.ClosingBalance).ShouldBe(expected.Select(result => result.ClosingBalance));
        actual.Select(result => result.Interest).ShouldBe(expected.Select(result => result.Interest));
        actual.Select(result => result.Adjustment).ShouldBe(expected.Select(result => result.Adjustment));
        actual.Select(result => result.Tax).ShouldBe(expected.Select(result => result.Tax));
        actual.Select(result => result.TaxPosition).ShouldBe(expected.Select(result => result.TaxPosition));
    }

    [Fact]
    public void A_pot_without_an_asset_class_is_untaxed()
    {
        var loan = Plans.Pot("Autolening", startingBalance: -10_000m);
        var untaxed = Plans.Pot("Spaarrekening", startingBalance: 100_000m);

        var result = Calculate(Taxed(OnSavings) with { Accounts = [loan, untaxed] }, 0m, 12)[11];

        result.Accounts[loan].Tax.ShouldBe(default(Amount));
        result.Accounts[untaxed].Tax.ShouldBe(default(Amount));
        result.Of(untaxed).ShouldNotBeNull().Tax.ShouldBe(default(Amount));
        result.Taxes.ShouldBe(default(Amount));
    }

    [Fact]
    public void An_untaxed_plan_taxes_no_pot()
    {
        var results = Calculate(new PlanOptions { Accounts = [Savings] }, 0m, 12);

        results[11].Accounts[Savings].ClosingBalance.Nominal.ShouldBe(100_000m);
        results.ShouldAllBe(result => result.Taxes == default(Amount));
    }

    [Fact]
    public void The_money_the_plan_moves_into_a_pot_is_not_its_return()
    {
        var investments = Plans.Pot("Beleggen").Taxed(AssetClass.Investments);
        var system = new TaxSystem { Investments = [PlanTaxes.ActualReturn(0.3m)] };

        var result = Calculate(
            Taxed(system) with
            {
                CashFlow = Plans.Income(1_000m),
                Accounts = [investments],
                Allocation = [new Save { Account = investments }],
            },
            0m,
            12)[11];

        result.Accounts[investments].ClosingBalance.Nominal.ShouldBe(12_000m);
        result.Accounts[investments].Tax.ShouldBe(default(Amount));
    }

    [Fact]
    public void A_tax_on_the_gains_a_pots_withdrawals_realized_is_paid_from_cash()
    {
        var investments = Plans.Pot("Beleggen", Plans.OnePercentAMonth, 10_000m).Taxed(AssetClass.Investments);
        var options = Taxed(new TaxSystem { Investments = [PlanTaxes.RealizedGain(0.3m)] }) with
        {
            CashFlow = new CashFlow
            {
                OtherExpenses = [Plans.Item("Verbouwing", 10_100m, from: Moment.Month(2), until: Moment.Month(3))],
            },
            Accounts = [investments],
            Withdrawals = [investments],
        };

        var result = Calculate(options, 0m, 12)[11];

        // The withdrawal in month 2 takes all of the 10,100 the pot holds, which cost 10,000.
        result.Of(investments).ShouldNotBeNull().Tax.Nominal.ShouldBe(30m);
        result.Accounts[investments].Tax.ShouldBe(default(Amount));
        result.Taxes.Nominal.ShouldBe(30m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(-30m);
    }

    [Fact]
    public void Cash_with_an_asset_class_pays_the_taxes_on_what_it_holds()
    {
        var result = Calculate(
            Taxed(OnSavings) with { Cash = new CashOptions { AssetClass = AssetClass.Savings } },
            100_000m,
            12)[11];

        result.Cash.Tax.Nominal.ShouldBe(1_000m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(99_000m);
        result.Taxes.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void Cash_pays_no_tax_on_realized_gains()
    {
        var options = Taxed(new TaxSystem { Savings = [PlanTaxes.RealizedGain(0.3m)] }) with
        {
            Cash = Plans.CashAtOnePercent with { AssetClass = AssetClass.Savings },
            CashFlow = new CashFlow
            {
                OtherExpenses = [Plans.Item("Verbouwing", 5_000m, from: Moment.Month(2), until: Moment.Month(3))],
            },
        };

        var result = Calculate(options, 10_000m, 12)[11];

        result.Cash.Tax.ShouldBe(default(Amount));
        result.Taxes.ShouldBe(default(Amount));
    }

    [Fact]
    public void Cash_without_an_asset_class_is_untaxed() =>
        Calculate(Taxed(OnSavings), 100_000m, 12)[11].Taxes.ShouldBe(default(Amount));

    [Fact]
    public void A_home_that_is_not_the_own_home_pays_the_taxes_on_real_estate_from_cash()
    {
        var home = Plans.Home("Pand", 200_000m) with { IsOwnHome = false };

        var results = Calculate(Taxed(OnRealEstate) with { Homes = [home] }, 10_000m, 12);

        results[11].Taxes.Nominal.ShouldBe(2_000m);
        results[10].Cash.ClosingBalance.Nominal.ShouldBe(10_000m);
        results[11].Cash.ClosingBalance.Nominal.ShouldBe(8_000m);
    }

    [Fact]
    public void The_own_home_pays_no_taxes_on_real_estate() =>
        Calculate(Taxed(OnRealEstate) with { Homes = [Plans.Home("Huis", 200_000m)] }, 0m, 12)[11]
            .Taxes.ShouldBe(default(Amount));

    [Fact]
    public void A_home_bought_during_a_year_pays_from_the_next_1_January()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 100_000m);
        var purchase = new HomePurchase
        {
            Name = "Pand gekocht",
            Home = Plans.Home("Pand", 100_000m) with { IsOwnHome = false },
            DownPaymentShare = 1m,
            PaidFrom = [savings],
            NotBefore = Moment.Month(3),
        };

        var results = Calculate(Taxed(OnRealEstate) with { Accounts = [savings], Milestones = [purchase] }, 0m, 24);

        results[11].Taxes.ShouldBe(default(Amount));
        results[23].Taxes.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void The_mortgages_of_a_home_do_not_lower_its_tax()
    {
        var home = Plans.Home("Pand", 200_000m, Plans.Mortgage("Bank", 150_000m)) with { IsOwnHome = false };

        Calculate(Taxed(OnRealEstate) with { Homes = [home] }, 20_000m, 12)[11].Taxes.Nominal.ShouldBe(2_000m);
    }

    [Fact]
    public void Every_pot_has_an_allowance_of_its_own()
    {
        var first = Plans.Pot("Sparen", startingBalance: 60_000m).Taxed(AssetClass.Savings);
        var second = Plans.Pot("Deposito", startingBalance: 60_000m).Taxed(AssetClass.Savings);
        var system = new TaxSystem { Savings = [PlanTaxes.Wealth(0.01m, allowance: 50_000m)] };

        Calculate(Taxed(system) with { Accounts = [first, second] }, 0m, 12)[11].Taxes.Nominal.ShouldBe(200m);
    }

    [Fact]
    public void A_pot_emptied_during_a_year_still_pays_the_tax_on_what_it_held()
    {
        var purchase = new HomePurchase
        {
            Name = "Huis gekocht",
            Home = Plans.Home("Huis", 100_000m),
            DownPaymentShare = 1m,
            PaidFrom = [Savings],
            NotBefore = Moment.Month(6),
        };

        var result = Calculate(Taxed(OnSavings) with { Accounts = [Savings], Milestones = [purchase] }, 0m, 12)[11];

        result.Accounts[Savings].Tax.Nominal.ShouldBe(1_000m);
        result.Accounts[Savings].ClosingBalance.Nominal.ShouldBe(-1_000m);
    }

    /// <summary>A plan taxed under a system from 2026, for an own income of 50,000 in every year.</summary>
    private static PlanOptions Taxed(TaxSystem system) => new() { Taxation = PlanTaxes.Of(system) };

    private static IReadOnlyList<PlanPeriodResult> Calculate(PlanOptions options, decimal startingAmount, int months) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
