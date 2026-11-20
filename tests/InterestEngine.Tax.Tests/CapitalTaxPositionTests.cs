namespace InterestEngine.Tax.Tests;

// The position remembers what the capital taxes on a pot need from period to period. A withdrawal sells its share of the
// pot at average cost: the same share of the cost basis goes with it, and the rest is a realized gain.
public class CapitalTaxPositionTests
{
    private const int Year = 2026;

    private static readonly CapitalTax WealthTax = new() { Base = CapitalTaxBase.Wealth, Brackets = Brackets.Flat(0.01m) };

    private static readonly CapitalTax ReturnTax = new()
    {
        Base = CapitalTaxBase.ActualReturn,
        Brackets = Brackets.Flat(0.3m),
        CarryForwardLosses = true,
    };

    private static readonly CapitalTax GainsTax = ReturnTax with { Base = CapitalTaxBase.RealizedGain };

    [Fact]
    public void A_new_pot_costs_what_it_holds() =>
        CapitalTaxPosition.Open(1_000m).ShouldBe(new CapitalTaxPosition { CostBasis = 1_000m });

    [Fact]
    public void A_position_starts_with_an_index_of_1_and_nothing_else() =>
        new CapitalTaxPosition().ShouldSatisfyAllConditions(
            position => position.CostBasis.ShouldBe(0m),
            position => position.AmountsIndex.ShouldBe(1m),
            position => position.YearOpeningBalance.ShouldBe(0m),
            position => position.YearNetDeposits.ShouldBe(0m),
            position => position.YearRealizedGain.ShouldBe(0m),
            position => position.LossesCarriedForward.ShouldBeEmpty());

    [Fact]
    public void Starting_a_year_remembers_its_opening_balance_and_clears_the_year_before()
    {
        var position = new CapitalTaxPosition
        {
            CostBasis = 900m,
            YearOpeningBalance = 1_000m,
            YearNetDeposits = 50m,
            YearRealizedGain = 7m,
            LossesCarriedForward = [20m],
        };

        position.StartYear(1_200m, 1.1m).ShouldBe(new CapitalTaxPosition
        {
            CostBasis = 900m,
            AmountsIndex = 1.1m,
            YearOpeningBalance = 1_200m,
            LossesCarriedForward = [20m],
        });
    }

    [Fact]
    public void The_index_compounds_over_the_years() =>
        CapitalTaxPosition.Open(1_000m).StartYear(1_000m, 1.1m).StartYear(1_000m, 1.2m).AmountsIndex.ShouldBe(1.32m);

    [Fact]
    public void A_deposit_adds_to_the_cost_basis() =>
        Started(1_000m).Adjust(500m, balanceBefore: 1_000m).ShouldSatisfyAllConditions(
            position => position.CostBasis.ShouldBe(1_500m),
            position => position.YearNetDeposits.ShouldBe(500m),
            position => position.YearRealizedGain.ShouldBe(0m));

    [Fact]
    public void A_withdrawal_takes_its_share_of_the_cost_basis_and_realizes_the_rest() =>
        Started(1_000m).Adjust(-250m, balanceBefore: 1_250m).ShouldSatisfyAllConditions(
            position => position.CostBasis.ShouldBe(800m),
            position => position.YearRealizedGain.ShouldBe(50m),
            position => position.YearNetDeposits.ShouldBe(-250m));

    [Fact]
    public void A_withdrawal_from_a_pot_worth_less_than_it_cost_realizes_a_loss() =>
        Started(1_000m).Adjust(-400m, balanceBefore: 800m).ShouldSatisfyAllConditions(
            position => position.CostBasis.ShouldBe(500m),
            position => position.YearRealizedGain.ShouldBe(-100m));

    [Fact]
    public void Withdrawing_everything_realizes_the_whole_gain() =>
        Started(1_000m).Adjust(-1_250m, balanceBefore: 1_250m).ShouldSatisfyAllConditions(
            position => position.CostBasis.ShouldBe(0m),
            position => position.YearRealizedGain.ShouldBe(250m));

    [Fact]
    public void A_withdrawal_beyond_the_balance_sells_no_more_than_everything() =>
        Started(1_000m).Adjust(-2_000m, balanceBefore: 1_250m).ShouldSatisfyAllConditions(
            position => position.CostBasis.ShouldBe(0m),
            position => position.YearRealizedGain.ShouldBe(250m),
            position => position.YearNetDeposits.ShouldBe(-2_000m));

    [Fact]
    public void A_withdrawal_from_an_empty_pot_sells_nothing() =>
        Started(1_000m).Adjust(-100m, balanceBefore: 0m).ShouldSatisfyAllConditions(
            position => position.CostBasis.ShouldBe(1_000m),
            position => position.YearRealizedGain.ShouldBe(0m),
            position => position.YearNetDeposits.ShouldBe(-100m));

    [Fact]
    public void Gains_and_losses_realized_in_a_year_are_netted() =>
        Started(1_000m)
            .Adjust(-250m, balanceBefore: 1_250m)
            .Adjust(-400m, balanceBefore: 600m)
            .YearRealizedGain.ShouldBe(50m - 133.3333333333333333333333333m, 1e-20m);

    [Fact]
    public void A_tax_paid_from_the_pot_takes_its_share_of_the_cost_basis_without_realizing_a_gain() =>
        Started(1_000m).PayTax(250m, balanceBefore: 1_250m).ShouldSatisfyAllConditions(
            position => position.CostBasis.ShouldBe(800m),
            position => position.YearRealizedGain.ShouldBe(0m),
            position => position.YearNetDeposits.ShouldBe(-250m));

    [Fact]
    public void A_wealth_tax_is_settled_on_the_opening_balance_and_paid_from_the_pot()
    {
        var settlement = Started(1_000m).SettleHoldings([WealthTax], Year, balance: 1_100m);

        settlement.Tax.ShouldBe(10m);
        settlement.Position.CostBasis.ShouldBeApproximately(1_000m - 10m * 1_000m / 1_100m);
        settlement.Position.YearNetDeposits.ShouldBe(-10m);
    }

    [Fact]
    public void The_actual_return_is_the_growth_minus_the_net_deposits() =>
        Started(1_000m).Adjust(500m, balanceBefore: 1_000m)
            .SettleHoldings([ReturnTax], Year, balance: 1_650m).Tax.ShouldBe(45m);

    [Fact]
    public void A_withdrawal_does_not_lower_the_actual_return() =>
        Started(1_000m).Adjust(-200m, balanceBefore: 1_000m)
            .SettleHoldings([ReturnTax], Year, balance: 880m).Tax.ShouldBe(24m);

    [Fact]
    public void A_negative_return_is_carried_forward_by_its_rule()
    {
        var settlement = Started(1_000m).SettleHoldings([ReturnTax], Year, balance: 900m);

        settlement.Tax.ShouldBe(0m);
        settlement.Position.LossesCarriedForward.ShouldBe([100m]);
    }

    [Fact]
    public void A_loss_carried_forward_lowers_the_tax_of_a_later_year()
    {
        var afterLoss = Started(1_000m).SettleHoldings([ReturnTax], Year, balance: 900m).Position;

        var settlement = afterLoss.StartYear(900m, 1m).SettleHoldings([ReturnTax], Year + 1, balance: 1_080m);

        settlement.Tax.ShouldBe(24m);
        settlement.Position.LossesCarriedForward.ShouldBe([0m]);
    }

    [Fact]
    public void A_rule_that_does_not_apply_in_the_year_is_skipped() =>
        Started(1_000m).SettleHoldings([WealthTax with { FromYear = Year + 1 }], Year, balance: 1_000m).Tax.ShouldBe(0m);

    [Fact]
    public void Overlapping_rules_are_all_charged() =>
        Started(1_000m)
            .SettleHoldings([WealthTax, WealthTax with { Brackets = Brackets.Flat(0.005m) }], Year, balance: 1_000m)
            .Tax.ShouldBe(15m);

    [Fact]
    public void Each_rule_keeps_its_own_losses()
    {
        CapitalTax[] rules = [ReturnTax with { UntilYear = Year }, ReturnTax with { FromYear = Year }];

        var settlement = Started(1_000m).SettleHoldings(rules, Year, balance: 900m);

        settlement.Position.LossesCarriedForward.ShouldBe([100m, 100m]);
        settlement.Position.StartYear(900m, 1m).SettleHoldings(rules, Year + 1, balance: 1_080m)
            .Position.LossesCarriedForward.ShouldBe([100m, 0m]);
    }

    [Fact]
    public void Settling_the_holdings_leaves_a_tax_on_realized_gains_alone() =>
        Started(1_000m).Adjust(-250m, balanceBefore: 1_250m)
            .SettleHoldings([GainsTax], Year, balance: 1_000m).Tax.ShouldBe(0m);

    [Fact]
    public void Settling_the_gains_leaves_a_tax_on_holdings_alone() =>
        Started(1_000m).SettleGains([WealthTax], Year).Tax.ShouldBe(0m);

    [Fact]
    public void The_realized_gain_of_the_year_is_settled_and_cleared()
    {
        var withdrawn = Started(1_000m).Adjust(-250m, balanceBefore: 1_250m);

        var settlement = withdrawn.SettleGains([GainsTax], Year);

        settlement.Tax.ShouldBe(15m);
        settlement.Position.YearRealizedGain.ShouldBe(0m);
        settlement.Position.CostBasis.ShouldBe(withdrawn.CostBasis);
    }

    [Fact]
    public void A_realized_loss_is_carried_forward_by_its_rule() =>
        Started(1_000m).Adjust(-400m, balanceBefore: 800m).SettleGains([GainsTax], Year)
            .Position.LossesCarriedForward.ShouldBe([100m]);

    [Fact]
    public void The_index_raises_the_allowance()
    {
        var withAllowance = WealthTax with { Allowance = 500m };

        CapitalTaxPosition.Open(1_000m).StartYear(1_000m, 1.1m).SettleHoldings([withAllowance], Year, 1_000m)
            .Tax.ShouldBe(4.5m);
        CapitalTaxPosition.Open(1_000m).StartYear(1_000m, 2m).SettleHoldings([withAllowance], Year, 1_000m)
            .Tax.ShouldBe(0m);
    }

    [Fact]
    public void The_deferred_tax_is_the_tax_on_the_gain_not_realized_yet() =>
        Started(1_000m).DeferredTax([GainsTax], Year, balance: 1_100m).ShouldBe(30m);

    [Fact]
    public void The_deferred_tax_includes_the_gain_realized_this_year() =>
        Started(1_000m).Adjust(-250m, balanceBefore: 1_250m).DeferredTax([GainsTax], Year, balance: 1_000m).ShouldBe(75m);

    [Fact]
    public void The_deferred_tax_uses_the_losses_carried_forward() =>
        (Started(1_000m) with { LossesCarriedForward = [100m] }).DeferredTax([GainsTax], Year, balance: 1_100m)
            .ShouldBe(0m);

    [Fact]
    public void There_is_no_deferred_tax_without_a_tax_on_realized_gains() =>
        Started(1_000m).DeferredTax([WealthTax, ReturnTax], Year, balance: 2_000m).ShouldBe(0m);

    [Fact]
    public void There_is_no_deferred_tax_in_a_year_without_a_tax_on_realized_gains() =>
        Started(1_000m).DeferredTax([GainsTax with { FromYear = Year + 1 }], Year, balance: 2_000m).ShouldBe(0m);

    [Fact]
    public void Positions_with_equal_figures_are_equal_whatever_holds_their_losses()
    {
        var position = new CapitalTaxPosition { CostBasis = 10m, LossesCarriedForward = [1m, 2m] };
        var same = new CapitalTaxPosition { CostBasis = 10m, LossesCarriedForward = new List<decimal> { 1m, 2m } };

        position.ShouldBe(same);
        position.GetHashCode().ShouldBe(same.GetHashCode());
    }

    [Fact]
    public void Positions_with_different_losses_are_not_equal() =>
        new CapitalTaxPosition { LossesCarriedForward = [1m, 2m] }
            .ShouldNotBe(new CapitalTaxPosition { LossesCarriedForward = [1m, 3m] });

    [Fact]
    public void The_settlements_require_rules()
    {
        var position = Started(1_000m);

        Should.Throw<ArgumentNullException>(() => position.SettleHoldings(null!, Year, 1_000m));
        Should.Throw<ArgumentNullException>(() => position.SettleGains(null!, Year));
        Should.Throw<ArgumentNullException>(() => position.DeferredTax(null!, Year, 1_000m));
    }

    /// <summary>A pot that starts with <paramref name="balance"/>, in its first year.</summary>
    private static CapitalTaxPosition Started(decimal balance) => CapitalTaxPosition.Open(balance).StartYear(balance, 1m);
}
