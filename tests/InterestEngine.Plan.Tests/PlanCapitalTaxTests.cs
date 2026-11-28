namespace InterestEngine.Plan.Tests;

// The taxes on capital of a taxed plan: one calculation a year for the household (box 3) of everything it holds together,
// the pots and cash with an asset class and the homes that aren't the own home, with one allowance, paid from cash at the
// end of the year. The taxes on the gains a pot's withdrawals realized stay with the pot, and are paid from cash too. A tax
// of 1 % on wealth keeps the hand-checked values round.
public class PlanCapitalTaxTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen", startingBalance: 100_000m).Taxed(AssetClass.Savings);
    private static readonly TaxSystem OnSavings = new() { Savings = [PlanTaxes.Wealth(0.01m)] };
    private static readonly TaxSystem OnRealEstate = new() { RealEstate = [PlanTaxes.Wealth(0.01m)] };

    [Fact]
    public void The_household_pays_the_taxes_on_a_pot_from_cash_at_the_end_of_every_year()
    {
        var results = Calculate(Taxed(OnSavings) with { Accounts = [Savings] }, 1_000m, 24);

        results.Take(11).ShouldAllBe(result => result.Taxes == default(Amount));
        results[11].Taxes.Nominal.ShouldBe(1_000m);
        results[11].Accounts[Savings].ClosingBalance.Nominal.ShouldBe(100_000m);
        results[11].Cash.ClosingBalance.Nominal.ShouldBe(0m);
        results[23].Taxes.Nominal.ShouldBe(1_000m);
        results[23].Cash.ClosingBalance.Nominal.ShouldBe(-1_000m);
    }

    [Fact]
    public void The_capital_tax_of_a_year_is_reported_in_its_last_month()
    {
        var results = Calculate(Taxed(OnSavings) with { Accounts = [Savings] }, 0m, 24);

        for (var month = 1; month <= 24; month++)
        {
            (results[month - 1].CapitalTax is not null).ShouldBe(month % 12 == 0, $"month {month}");
        }

        results[11].CapitalTax.ShouldBe(new PlanCapitalTax
        {
            Capital = new Amount(100_000m, 100_000m),
            TaxableAmount = new Amount(100_000m, 100_000m),
            Tax = new Amount(1_000m, 1_000m),
        });
    }

    // Rules that differ across the classes are taxes of their own: 1 % of the savings, and 2 % of the investments above
    // 50,000, each paid from cash at the end of the year.
    [Fact]
    public void Savings_and_investments_under_rules_that_differ_each_pay_their_own_tax()
    {
        var investments = Plans.Pot("Beleggen", startingBalance: 100_000m).Taxed(AssetClass.Investments);
        var system = OnSavings with { Investments = [PlanTaxes.Wealth(0.02m, allowance: 50_000m)] };

        var results = Calculate(Taxed(system) with { Accounts = [Savings, investments] }, 0m, 12);

        results[11].CapitalTax.ShouldBe(new PlanCapitalTax
        {
            Capital = new Amount(200_000m, 200_000m),
            TaxableAmount = new Amount(150_000m, 150_000m),
            Tax = new Amount(2_000m, 2_000m),
        });
    }

    [Fact]
    public void A_taxed_plan_without_holdings_reports_a_capital_tax_of_nothing() =>
        Calculate(Taxed(OnSavings), 100_000m, 12)[11].CapitalTax.ShouldBe(new PlanCapitalTax());

    [Fact]
    public void A_pot_pays_nothing_from_itself()
    {
        var result = Calculate(Taxed(OnSavings) with { Accounts = [Savings] }, 1_000m, 12)[11];

        result.Of(Savings).ShouldNotBeNull().Tax.ShouldBe(default(Amount));
        result.Accounts[Savings].ClosingBalance.Nominal.ShouldBe(100_000m);
        result.CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void A_taxed_pot_grows_as_a_pot_calculated_on_its_own_without_taxes()
    {
        var pot = Plans.Pot("Beleggen", 0.05m, 50_000m).Taxed(AssetClass.Investments);
        var taxation = PlanTaxes.Of(new TaxSystem { Investments = [PlanTaxes.ActualReturn(0.3m)] });
        var inflation = Rate.Fixed(0.02m);

        var expected = new CompoundInterestCalculator(pot.Options with { AnnualInflationRate = inflation })
            .CalculatePeriods(50_000m, 36);
        var actual = Calculate(new PlanOptions { AnnualInflationRate = inflation, Taxation = taxation, Accounts = [pot] }, 0m, 36)
            .Select(result => result.Of(pot).ShouldNotBeNull())
            .ToList();

        actual.Select(result => result.ClosingBalance).ShouldBe(expected.Select(result => result.ClosingBalance));
        actual.Select(result => result.Interest).ShouldBe(expected.Select(result => result.Interest));
        actual.Select(result => result.Adjustment).ShouldBe(expected.Select(result => result.Adjustment));
    }

    [Fact]
    public void In_its_first_year_a_lone_pot_is_taxed_as_a_pot_calculated_on_its_own()
    {
        var pot = Plans.Pot("Beleggen", 0.05m, 50_000m).Taxed(AssetClass.Investments);
        var taxation = PlanTaxes.Of(new TaxSystem { Investments = [PlanTaxes.ActualReturn(0.3m)] });
        var inflation = Rate.Fixed(0.02m);

        var expected = new CompoundInterestCalculator(pot.Options with { Taxation = taxation, AnnualInflationRate = inflation })
            .CalculatePeriods(50_000m, 12)[11];
        var actual = Calculate(new PlanOptions { AnnualInflationRate = inflation, Taxation = taxation, Accounts = [pot] }, 0m, 12)[11];

        actual.CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBeApproximately(expected.Tax.Nominal);
    }

    [Fact]
    public void A_pot_without_an_asset_class_is_untaxed()
    {
        var loan = Plans.Pot("Autolening", startingBalance: -10_000m);
        var untaxed = Plans.Pot("Spaarrekening", startingBalance: 100_000m);

        var result = Calculate(Taxed(OnSavings) with { Accounts = [loan, untaxed] }, 0m, 12)[11];

        result.Of(untaxed).ShouldNotBeNull().Tax.ShouldBe(default(Amount));
        result.CapitalTax.ShouldNotBeNull().Capital.ShouldBe(default(Amount));
        result.Taxes.ShouldBe(default(Amount));
    }

    [Fact]
    public void An_untaxed_plan_taxes_no_pot()
    {
        var results = Calculate(new PlanOptions { Accounts = [Savings] }, 0m, 12);

        results[11].Accounts[Savings].ClosingBalance.Nominal.ShouldBe(100_000m);
        results.ShouldAllBe(result => result.Taxes == default(Amount));
        results.ShouldAllBe(result => result.CapitalTax == null);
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
        result.CapitalTax.ShouldNotBeNull().Return.ShouldBe(default(Amount));
        result.Taxes.ShouldBe(default(Amount));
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
        result.CapitalTax.ShouldNotBeNull().Tax.ShouldBe(default(Amount));
        result.Taxes.Nominal.ShouldBe(30m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(-30m);
    }

    [Fact]
    public void Cash_with_an_asset_class_counts_with_what_it_holds_on_1_January()
    {
        var result = Calculate(
            Taxed(OnSavings) with { Cash = new CashOptions { AssetClass = AssetClass.Savings } },
            100_000m,
            12)[11];

        result.CapitalTax.ShouldNotBeNull().Capital.Nominal.ShouldBe(100_000m);
        result.CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(1_000m);
        result.Cash.Tax.ShouldBe(default(Amount));
        result.Cash.ClosingBalance.Nominal.ShouldBe(99_000m);
        result.Taxes.Nominal.ShouldBe(1_000m);
    }

    // The tax comes out of cash in the same month as December's interest, so that interest counts too.
    [Fact]
    public void The_return_of_cash_counts_up_to_the_end_of_the_year()
    {
        var system = new TaxSystem { Savings = [PlanTaxes.ActualReturn(0.3m)] };

        var results = Calculate(
            Taxed(system) with { Cash = Plans.CashAtOnePercent with { AssetClass = AssetClass.Savings } },
            10_000m,
            12);

        var tax = results[11].CapitalTax.ShouldNotBeNull();
        tax.Return.Nominal.ShouldBeApproximately(results.Sum(result => result.Cash.Interest.Nominal));
        tax.Tax.Nominal.ShouldBeApproximately(0.3m * tax.Return.Nominal);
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
    public void Without_a_debt_rule_the_mortgages_of_a_home_do_not_lower_its_tax()
    {
        var home = Plans.Home("Pand", 200_000m, Plans.Mortgage("Bank", 150_000m)) with { IsOwnHome = false };

        Calculate(Taxed(OnRealEstate) with { Homes = [home] }, 20_000m, 12)[11].Taxes.Nominal.ShouldBe(2_000m);
    }

    // Taxed one by one, each pot would have 10,000 above an allowance of its own.
    [Fact]
    public void The_pots_share_one_allowance()
    {
        var first = Plans.Pot("Sparen", startingBalance: 60_000m).Taxed(AssetClass.Savings);
        var second = Plans.Pot("Deposito", startingBalance: 60_000m).Taxed(AssetClass.Savings);
        var system = new TaxSystem { Savings = [PlanTaxes.Wealth(0.01m, allowance: 50_000m)] };

        Calculate(Taxed(system) with { Accounts = [first, second] }, 0m, 12)[11].Taxes.Nominal.ShouldBe(700m);
    }

    // 60,000 of savings, 40,000 of investments, 20,000 of cash and a home of 100,000: 220,000, of which 170,000 is above
    // the allowance.
    [Fact]
    public void Pots_cash_and_homes_count_together_with_one_allowance()
    {
        var wealth = PlanTaxes.Wealth(0.01m, allowance: 50_000m);
        var system = new TaxSystem { Savings = [wealth], Investments = [wealth], RealEstate = [wealth] };
        var savings = Plans.Pot("Sparen", startingBalance: 60_000m).Taxed(AssetClass.Savings);
        var investments = Plans.Pot("Beleggen", startingBalance: 40_000m).Taxed(AssetClass.Investments);

        var result = Calculate(
            Taxed(system) with
            {
                Cash = new CashOptions { AssetClass = AssetClass.Savings },
                Accounts = [savings, investments],
                Homes = [Plans.Home("Pand", 100_000m) with { IsOwnHome = false }],
            },
            20_000m,
            12)[11];

        result.CapitalTax.ShouldNotBeNull().Capital.Nominal.ShouldBe(220_000m);
        result.CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(1_700m);
        result.Taxes.Nominal.ShouldBe(1_700m);
    }

    [Fact]
    public void A_pot_emptied_during_a_year_still_counts_with_what_it_held_on_1_January()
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

        result.Taxes.Nominal.ShouldBe(1_000m);
        result.Accounts[Savings].ClosingBalance.Nominal.ShouldBe(0m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(-1_000m);
    }

    // A loss of about 1 % a year, all of it carried forward.
    [Fact]
    public void The_losses_carried_forward_build_up_from_year_to_year()
    {
        var investments = Plans.Pot("Beleggen", -0.01m, 100_000m).Taxed(AssetClass.Investments);
        var system = new TaxSystem { Investments = [PlanTaxes.ActualReturn(0.3m) with { CarryForwardLosses = true }] };

        var results = Calculate(Taxed(system) with { Accounts = [investments] }, 0m, 24);

        var first = results[11].CapitalTax.ShouldNotBeNull();
        var second = results[23].CapitalTax.ShouldNotBeNull();
        first.LossesCarriedForward.Nominal.ShouldBeApproximately(-first.Return.Nominal, 100_000m);
        second.LossesCarriedForward.Nominal.ShouldBeApproximately(
            first.LossesCarriedForward.Nominal - second.Return.Nominal,
            100_000m);
        second.Tax.ShouldBe(default(Amount));
    }

    [Fact]
    public void Its_amounts_are_deflated_at_the_end_of_the_year()
    {
        var pot = Plans.Pot("Beleggen", 0.05m, 50_000m).Taxed(AssetClass.Investments);
        var taxation = PlanTaxes.Of(new TaxSystem { Investments = [PlanTaxes.ActualReturn(0.3m)] });

        var result = Calculate(
            new PlanOptions { AnnualInflationRate = Rate.Fixed(0.02m), Taxation = taxation, Accounts = [pot] },
            0m,
            12)[11];

        var tax = result.CapitalTax.ShouldNotBeNull();
        tax.Capital.Real.ShouldBeApproximately(tax.Capital.Nominal / result.PriceIndex);
        tax.Return.Real.ShouldBeApproximately(tax.Return.Nominal / result.PriceIndex);
        tax.TaxableAmount.Real.ShouldBeApproximately(tax.TaxableAmount.Nominal / result.PriceIndex);
        tax.Tax.Real.ShouldBeApproximately(tax.Tax.Nominal / result.PriceIndex);
    }

    /// <summary>A plan taxed under a system from 2026, for an own income of 50,000 in every year.</summary>
    private static PlanOptions Taxed(TaxSystem system) => new() { Taxation = PlanTaxes.Of(system) };

    private static IReadOnlyList<PlanPeriodResult> Calculate(PlanOptions options, decimal startingAmount, int months) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
