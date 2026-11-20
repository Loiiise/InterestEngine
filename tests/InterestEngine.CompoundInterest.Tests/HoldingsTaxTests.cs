namespace InterestEngine.CompoundInterest.Tests;

// A tax on what the pot holds (on wealth, a deemed return or the actual return) is settled at the end of the last period
// of every tax year and paid from the pot, before the withdrawal of that moment. Round figures keep the values exact.
public class HoldingsTaxTests
{
    public static TheoryData<decimal, decimal> WealthTaxes => Grid.Of([0.03m, 0.07m, -0.02m], [0.01m, 0.005m]);

    public static TheoryData<decimal, decimal> ReturnTaxes => Grid.Of([0.03m, 0.07m], [0.3m, 0.36m]);

    public static TheoryData<CapitalTaxBase> HoldingsBases =>
        [CapitalTaxBase.Wealth, CapitalTaxBase.DeemedReturn, CapitalTaxBase.ActualReturn];

    [Fact]
    public void A_wealth_tax_is_paid_from_the_pot_at_the_end_of_the_year()
    {
        var result = Taxed(0.05m, Taxes.Wealth(0.01m)).CalculateFinal(1_000m, 1);

        result.Tax.ShouldBe(new Amount(10m, 10m));
        result.Adjustment.Nominal.ShouldBe(-10m);
        result.Contribution.Nominal.ShouldBe(0m);
        result.ClosingBalance.Nominal.ShouldBe(1_040m);
    }

    [Theory]
    [MemberData(nameof(WealthTaxes))]
    public void With_a_flat_wealth_tax_the_pot_grows_by_1_plus_r_minus_t_a_year(decimal rate, decimal tax) =>
        Taxed(rate, Taxes.Wealth(tax)).CalculateFinal(1_000m, 20).ClosingBalance.Nominal
            .ShouldBeApproximately(1_000m * DecimalMath.Pow(1m + rate - tax, 20));

    [Theory]
    [MemberData(nameof(ReturnTaxes))]
    public void With_a_flat_tax_on_the_return_the_pot_grows_by_1_plus_r_times_1_minus_t_a_year(decimal rate, decimal tax) =>
        Taxed(rate, Taxes.ActualReturn(tax)).CalculateFinal(1_000m, 20).ClosingBalance.Nominal
            .ShouldBeApproximately(1_000m * DecimalMath.Pow(1m + rate * (1m - tax), 20));

    [Fact]
    public void A_deemed_return_is_taxed_on_the_wealth_above_the_allowance()
    {
        var results = Taxed(0.1m, Taxes.DeemedReturn(0.06m, 0.36m, allowance: 59_357m)).CalculatePeriods(100_000m, 2);

        results.Select(result => result.Tax.Nominal).ShouldBe([877.8888m, 1_074.92640192m]);
        results.Select(result => result.ClosingBalance.Nominal).ShouldBe([109_122.1112m, 118_959.39591808m]);
    }

    [Fact]
    public void Counter_evidence_taxes_an_actual_return_below_the_deemed_return()
    {
        var result = Taxed(0.01m, Taxes.DeemedReturn(0.06m, 0.36m, allowance: 59_357m, counterEvidence: true))
            .CalculateFinal(100_000m, 1);

        result.Tax.Nominal.ShouldBe(360m);
        result.ClosingBalance.Nominal.ShouldBe(100_640m);
    }

    [Fact]
    public void Monthly_the_tax_is_settled_in_the_last_month_of_every_year()
    {
        var results = Taxed(0m, Taxes.Wealth(0.01m), Period.Month).CalculatePeriods(1_000m, 24);

        for (var month = 1; month <= 24; month++)
        {
            results[month - 1].Tax.Nominal.ShouldBe(month switch
            {
                12 => 10m,
                24 => 9.9m,
                _ => 0m,
            });
        }
    }

    [Theory]
    [MemberData(nameof(HoldingsBases))]
    public void Monthly_and_yearly_calculations_settle_the_same_tax(CapitalTaxBase taxBase)
    {
        // An effective rate makes twelve months grow as much as a year.
        var yearly = Taxed(0.06m, Taxes.OfBase(taxBase)).CalculatePeriods(1_000m, 5);
        var monthly = Taxed(0.06m, Taxes.OfBase(taxBase), Period.Month).CalculatePeriods(1_000m, 60);

        for (var year = 0; year < 5; year++)
        {
            monthly[12 * year + 11].Tax.Nominal.ShouldBeApproximately(yearly[year].Tax.Nominal, 1_000m);
            monthly[12 * year + 11].ClosingBalance.Nominal.ShouldBeApproximately(yearly[year].ClosingBalance.Nominal);
        }
    }

    [Fact]
    public void Deposits_count_for_a_tax_on_wealth_from_the_next_year_on() =>
        Taxed(0m, Taxes.Wealth(0.01m), Period.Month, contribution: 100m).CalculatePeriods(1_000m, 24)
            .Where(result => result.PeriodNumber % 12 == 0)
            .Select(result => result.Tax.Nominal)
            .ShouldBe([10m, 21.9m]);

    [Fact]
    public void Deposits_are_not_a_return() =>
        Taxed(0m, Taxes.ActualReturn(0.3m), contribution: 100m).CalculatePeriods(1_000m, 3)
            .ShouldAllBe(result => result.Tax.Nominal == 0m);

    [Fact]
    public void The_contribution_does_not_include_the_tax()
    {
        var result = Taxed(0m, Taxes.Wealth(0.1m), contribution: 100m, timing: ContributionTiming.End)
            .CalculateFinal(1_000m, 1);

        result.Contribution.Nominal.ShouldBe(100m);
        result.Tax.Nominal.ShouldBe(100m);
        result.Adjustment.Nominal.ShouldBe(0m);
        result.ClosingBalance.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void The_tax_comes_before_the_withdrawal_at_the_end_of_the_year()
    {
        var result = Taxed(0m, Taxes.Wealth(0.1m), contribution: -2_000m, timing: ContributionTiming.End)
            .CalculateFinal(1_000m, 1);

        result.Tax.Nominal.ShouldBe(100m);
        result.Contribution.Nominal.ShouldBe(-900m);
        result.Shortfall.Nominal.ShouldBe(1_100m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_tax_on_a_pot_emptied_during_the_year_takes_the_balance_below_zero()
    {
        var result = Taxed(0m, Taxes.Wealth(0.1m), contribution: -2_000m).CalculateFinal(1_000m, 1);

        result.Contribution.Nominal.ShouldBe(-1_000m);
        result.Tax.Nominal.ShouldBe(100m);
        result.ClosingBalance.Nominal.ShouldBe(-100m);
    }

    [Fact]
    public void A_loss_is_carried_forward_and_lowers_a_later_tax()
    {
        var results = Taxed(0m, Taxes.ActualReturn(0.3m, carryForwardLosses: true))
            .CalculatePeriods(1_000m, Rates(-0.1m, 0.2m));

        results.Select(result => result.Tax.Nominal).ShouldBe([0m, 24m]);
        results[0].TaxPosition.ShouldNotBeNull().LossesCarriedForward.ShouldBe([100m]);
        results[1].ClosingBalance.Nominal.ShouldBe(1_056m);
    }

    [Fact]
    public void Only_the_part_of_a_loss_above_the_threshold_is_carried_forward() =>
        Taxed(0m, Taxes.ActualReturn(0.3m, carryForwardLosses: true, lossThreshold: 50m))
            .CalculatePeriods(1_000m, Rates(-0.1m, 0.2m))
            .Select(result => result.Tax.Nominal).ShouldBe([0m, 39m]);

    [Fact]
    public void The_allowance_follows_inflation() =>
        Taxed(0m, Taxes.Wealth(0.01m, allowance: 500m), annualInflationRate: 0.1m).CalculatePeriods(1_000m, 2)
            .Select(result => result.Tax.Nominal).ShouldBe([5m, 4.45m]);

    [Fact]
    public void Without_indexation_the_allowance_stays_the_same()
    {
        var options = Calculators.Options(0m, annualInflationRate: 0.1m) with
        {
            Taxation = new Taxation
            {
                System = new TaxSystem { Investments = [Taxes.Wealth(0.01m, allowance: 500m)], AmountsIndexation = Indexation.None },
                StartYear = Taxes.StartYear,
            },
            AssetClass = AssetClass.Investments,
        };

        new CompoundInterestCalculator(options).CalculatePeriods(1_000m, 2)
            .Select(result => result.Tax.Nominal).ShouldBe([5m, 4.95m]);
    }

    [Fact]
    public void The_index_of_the_tax_amounts_follows_the_inflation_of_the_calculation() =>
        Taxed(0m, Taxes.Wealth(0.01m, allowance: 500m), annualInflationRate: 0.1m).CalculatePeriods(1_000m, 3)
            .Select(result => result.TaxPosition.ShouldNotBeNull().AmountsIndex).ShouldBe([1m, 1.1m, 1.21m]);

    [Fact]
    public void Each_rule_applies_in_its_own_calendar_years()
    {
        var results = Taxed(
                0.1m,
                Taxes.Wealth(0.01m) with { UntilYear = 2027 },
                Taxes.ActualReturn(0.3m) with { FromYear = 2028 })
            .CalculatePeriods(1_000m, 3);

        results.Select(result => result.Tax.Nominal).ShouldBe([10m, 10.9m, 35.643m]);
        results[^1].ClosingBalance.Nominal.ShouldBe(1_271.267m);
    }

    [Fact]
    public void The_start_year_decides_which_rules_apply()
    {
        var options = Calculators.Options(0.1m).TaxedWith(
            Taxes.Wealth(0.01m) with { UntilYear = 2027 },
            Taxes.ActualReturn(0.3m) with { FromYear = 2028 });

        new CompoundInterestCalculator(options with { Taxation = options.Taxation! with { StartYear = 2028 } })
            .CalculateFinal(1_000m, 1).Tax.Nominal.ShouldBe(30m);
    }

    [Fact]
    public void Rules_that_overlap_are_all_charged() =>
        Taxed(0m, Taxes.Wealth(0.01m), Taxes.Wealth(0.005m)).CalculateFinal(1_000m, 1).Tax.Nominal.ShouldBe(15m);

    [Fact]
    public void The_asset_class_picks_the_rules()
    {
        var options = Calculators.Options(0m) with
        {
            Taxation = new Taxation
            {
                System = new TaxSystem { Savings = [Taxes.Wealth(0.01m)], Investments = [Taxes.Wealth(0.02m)] },
                StartYear = Taxes.StartYear,
            },
        };

        new CompoundInterestCalculator(options with { AssetClass = AssetClass.Savings })
            .CalculateFinal(1_000m, 1).Tax.Nominal.ShouldBe(10m);
        new CompoundInterestCalculator(options with { AssetClass = AssetClass.Investments })
            .CalculateFinal(1_000m, 1).Tax.Nominal.ShouldBe(20m);
    }

    [Fact]
    public void The_tax_paid_from_the_pot_is_part_of_the_adjustment()
    {
        var results = Taxed(
                0.05m,
                Taxes.Wealth(0.01m),
                Period.Month,
                contribution: 100m,
                timing: ContributionTiming.End,
                annualInflationRate: 0.02m)
            .CalculatePeriods(1_000m, 36);

        // Adding in another order can round the last digit differently.
        foreach (var result in results)
        {
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal);
            result.Adjustment.Nominal.ShouldBe(result.Contribution.Nominal - result.Tax.Nominal);
        }
    }

    [Fact]
    public void The_tax_is_deflated_at_the_end_of_the_year()
    {
        var results = Taxed(0m, Taxes.Wealth(0.1m), annualInflationRate: 0.1m).CalculatePeriods(1_000m, 2);

        results[0].Tax.ShouldBe(new Amount(100m, 100m / 1.1m));
        results[1].Tax.ShouldBe(new Amount(90m, 90m / 1.21m));
        results[1].TotalTax.ShouldBe(new Amount(190m, 100m / 1.1m + 90m / 1.21m));
    }

    [Fact]
    public void A_year_the_calculation_does_not_complete_is_not_settled()
    {
        var results = Taxed(0m, Taxes.Wealth(0.01m), Period.Month).CalculatePeriods(1_000m, 18);

        results.Skip(12).ShouldAllBe(result => result.Tax.Nominal == 0m);
        results[^1].TotalTax.Nominal.ShouldBe(10m);
    }

    [Fact]
    public void Paying_the_tax_from_the_pot_lowers_its_cost_basis() =>
        Taxed(0m, Taxes.Wealth(0.1m)).CalculateFinal(1_000m, 1).TaxPosition.ShouldNotBeNull().CostBasis.ShouldBe(900m);

    [Theory]
    [MemberData(nameof(HoldingsBases))]
    public void A_tax_on_holdings_leaves_no_deferred_tax(CapitalTaxBase taxBase) =>
        Taxed(0.1m, Taxes.OfBase(taxBase)).CalculatePeriods(1_000m, 3)
            .ShouldAllBe(result => result.DeferredTax == default(Amount));

    /// <summary>A calculator for a pot of investments taxed with the given rule from 2026.</summary>
    private static CompoundInterestCalculator Taxed(
        decimal annualInterestRate,
        CapitalTax rule,
        Period period = Period.Year,
        decimal contribution = 0m,
        ContributionTiming timing = ContributionTiming.Start,
        decimal? annualInflationRate = null) =>
        new(Calculators.Options(annualInterestRate, period, contribution, timing, annualInflationRate: annualInflationRate)
            .TaxedWith(rule));

    /// <summary>A yearly calculator for a pot of investments taxed with both rules from 2026.</summary>
    private static CompoundInterestCalculator Taxed(decimal annualInterestRate, CapitalTax first, CapitalTax second) =>
        new(Calculators.Options(annualInterestRate).TaxedWith(first, second));

    /// <summary>One input per year, each with its own annual interest rate.</summary>
    private static PeriodInput[] Rates(params decimal[] rates) =>
        [.. rates.Select(rate => new PeriodInput { InterestRate = Rate.Fixed(rate) })];
}
