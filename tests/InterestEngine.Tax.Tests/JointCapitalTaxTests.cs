namespace InterestEngine.Tax.Tests;

// A taxpayer's holdings taxed together, as box 3 counts them: one allowance and one tariff for all of them, lowered by
// the debts. Rules that differ across the classes, as in most countries, are taxes of their own, each on the holdings of
// its classes. The values are exact in decimal, except where a division doesn't end; those are compared to 20
// significant digits.
public class JointCapitalTaxTests
{
    private const int Year = 2026;

    private static readonly CapitalTax WealthTax = new()
    {
        Base = CapitalTaxBase.Wealth,
        Allowance = 50_000m,
        Brackets = Brackets.Flat(0.01m),
    };

    // 15 % on the interest above 1,020.
    private static readonly CapitalTax InterestTax = new()
    {
        Base = CapitalTaxBase.ActualReturn,
        Allowance = 1_020m,
        Brackets = Brackets.Flat(0.15m),
    };

    // 0.15 % of the value above a million.
    private static readonly CapitalTax SecuritiesAccountTax = new()
    {
        Base = CapitalTaxBase.Wealth,
        Allowance = 1_000_000m,
        Brackets = Brackets.Flat(0.0015m),
    };

    private static readonly CapitalTaxYear SavingsYear = new() { OpeningBalance = 100_000m, Return = 5_000m };

    private static readonly CapitalTaxYear InvestmentsYear = new() { OpeningBalance = 200_000m, Return = 12_000m };

    // Wealth taxed at 1 % above 50,000; debts count above 5,000.
    private static readonly TaxSystem OnWealth = new()
    {
        Savings = [WealthTax],
        Investments = [WealthTax],
        Debts = [new DebtDeduction { Threshold = 5_000m }],
    };

    // Box 3 in 2026: 1.28 % on savings and 6 % on other assets, deemed on the capital above 59,357, at 36 %, with
    // counter-evidence; debts count above 3,800, with a deemed return of 2.70 %.
    private static readonly TaxSystem Box3In2026 = Dutch2026.System with { Debts = [Dutch2026.Box3Debts] };

    // The bill from 2029: the actual return on savings and investments above 1,800, at 35.5 % up to 60,000 and 38.5 %
    // above; the realized gain on real estate; the interest on every debt lowers the return.
    private static readonly TaxSystem Box3From2029 = new()
    {
        Savings = [Dutch2026.ActualReturn2029],
        Investments = [Dutch2026.ActualReturn2029],
        RealEstate = [Dutch2026.CapitalGains2029],
        Debts = [Dutch2026.Debts2029],
    };

    private static readonly CapitalTax Box3In2022 = new()
    {
        Base = CapitalTaxBase.DeemedReturn,
        Allowance = 50_650m,
        DeemedReturn = [new(0m, 0.0182m), new(50_650m, 0.0437m), new(962_350m, 0.0553m)],
        Brackets = Brackets.Flat(0.31m),
    };

    // One holding without debts, for every base: a rule, the holding's class, its figures and the losses carried forward.
    private static readonly Dictionary<string, (CapitalTax Rule, AssetClass Class, CapitalTaxYear Year, decimal Losses)>
        SingleHoldings = new()
        {
            ["wealth"] = (WealthTax, AssetClass.Savings, new() { OpeningBalance = 150_000m }, 0m),
            ["deemed return"] = (Dutch2026.Box3OtherAssets, AssetClass.Investments, new() { OpeningBalance = 100_000m, Return = 10_000m }, 0m),
            ["counter-evidence"] = (Dutch2026.Box3Savings, AssetClass.Savings, new() { OpeningBalance = 100_000m, Return = 300m }, 0m),
            ["deemed return rising with the wealth"] = (Box3In2022, AssetClass.Savings, new() { OpeningBalance = 200_000m }, 0m),
            ["actual return after losses"] = (Dutch2026.ActualReturn2029, AssetClass.Investments, new() { Return = 10_000m }, 3_000m),
            ["actual loss"] = (Dutch2026.ActualReturn2029, AssetClass.Savings, new() { Return = -5_000m }, 1_000m),
        };

    // Rules on holdings of savings and of investments that don't agree, so they can't be taxed together: they're taxes of
    // their own, unless debts count or both carry losses forward.
    private static readonly Dictionary<string, (CapitalTax Savings, CapitalTax Investments)> RulesThatDisagree = new()
    {
        ["allowance"] = (WealthTax, WealthTax with { Allowance = 40_000m }),
        ["tariff"] = (WealthTax, WealthTax with { Brackets = Brackets.Flat(0.02m) }),
        ["base"] = (WealthTax, Dutch2026.Box3OtherAssets),
        ["counter-evidence"] = (Dutch2026.Box3Savings, Dutch2026.Box3OtherAssets with { CounterEvidence = false }),
        ["loss threshold"] = (Dutch2026.ActualReturn2029, Dutch2026.ActualReturn2029 with { LossThreshold = 0m }),
        ["carrying losses forward"] = (
            Dutch2026.ActualReturn2029,
            Dutch2026.ActualReturn2029 with { CarryForwardLosses = false, LossThreshold = 0m }),
    };

    public static TheoryData<string> SingleHoldingCases => [.. SingleHoldings.Keys];

    public static TheoryData<string> DisagreeingRules => [.. RulesThatDisagree.Keys];

    public static TheoryData<string> RulesOfTheirOwn =>
    [
        .. RulesThatDisagree
            .Where(pair => !(pair.Value.Savings.CarryForwardLosses && pair.Value.Investments.CarryForwardLosses))
            .Select(pair => pair.Key),
    ];

    [Fact]
    public void Nothing_held_is_not_taxed() =>
        Box3In2026.CapitalTaxOn(Year, new CapitalTaxItems()).ShouldBe(new CapitalTaxResult(0m, 0m, 0m));

    // Taxed one by one, each would have 10,000 above an allowance of its own.
    [Fact]
    public void The_holdings_share_one_allowance() =>
        OnWealth.CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 60_000m), Holding(AssetClass.Savings, 60_000m)))
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 70_000m, Tax: 700m, LossesCarriedForward: 0m));

    // A deemed return of 1,280 + 6,000 on 200,000 is 3.64 %, over the 140,643 above the allowance.
    [Fact]
    public void Holdings_of_different_classes_count_together_each_at_the_deemed_return_of_its_class() =>
        Box3In2026.CapitalTaxOn(
                Year,
                Items(
                    Holding(AssetClass.Savings, 100_000m, actualReturn: 5_000m),
                    Holding(AssetClass.Investments, 100_000m, actualReturn: 10_000m)))
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 5_119.4052m, Tax: 1_842.985872m, LossesCarriedForward: 0m));

    // 60,000 at 35.5 % and 18,200 at 38.5 %; taxed one by one, each return would stay in the lower bracket.
    [Fact]
    public void The_tariff_applies_once_to_the_holdings_together() =>
        Box3From2029.CapitalTaxOn(
                2029,
                Items(
                    Holding(AssetClass.Investments, 500_000m, actualReturn: 40_000m),
                    Holding(AssetClass.Investments, 500_000m, actualReturn: 40_000m)))
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 78_200m, Tax: 28_307m, LossesCarriedForward: 0m));

    [Theory]
    [MemberData(nameof(SingleHoldingCases))]
    public void One_holding_without_debts_is_taxed_as_its_rule_taxes_it(string singleHolding)
    {
        var (rule, assetClass, figures, losses) = SingleHoldings[singleHolding];
        var system = assetClass == AssetClass.Savings ? new TaxSystem { Savings = [rule] } : new TaxSystem { Investments = [rule] };

        system.CapitalTaxOn(Year, new CapitalTaxItems { Holdings = [new(assetClass, figures)], LossesCarriedForward = losses })
            .ShouldBe(rule.Calculate(figures, losses));
    }

    // From 2029 real estate pays on its realized gain alone, so its capital and return stay out of the actual return.
    [Fact]
    public void A_holding_of_a_class_without_a_rule_on_holdings_in_the_year_does_not_count() =>
        Box3From2029.CapitalTaxOn(
                2029,
                Items(
                    Holding(AssetClass.Savings, 100_000m, actualReturn: 3_000m),
                    Holding(AssetClass.RealEstate, 200_000m, actualReturn: 10_000m)))
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 1_200m, Tax: 426m, LossesCarriedForward: 0m));

    [Fact]
    public void Realized_gains_are_not_part_of_it() =>
        Box3From2029.CapitalTaxOn(
                2029,
                Items(Holding(AssetClass.Investments, 100_000m, actualReturn: 5_000m, realizedGain: 50_000m)))
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 3_200m, Tax: 1_136m, LossesCarriedForward: 0m));

    [Fact]
    public void A_year_without_rules_on_holdings_taxes_nothing_and_keeps_the_losses() =>
        new TaxSystem { Savings = [Dutch2026.ActualReturn2029 with { FromYear = 2029 }] }
            .CapitalTaxOn(
                2028,
                Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 10_000m)) with { LossesCarriedForward = 700m })
            .ShouldBe(new CapitalTaxResult(0m, 0m, LossesCarriedForward: 700m));

    // An allowance of 55,000 and a threshold of 5,500: 120,000 − (10,000 − 5,500) − 55,000.
    [Fact]
    public void The_allowance_and_the_debt_threshold_grow_with_the_index() =>
        OnWealth.CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 120_000m)) with { Debts = 10_000m }, index: 1.1m)
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 60_500m, Tax: 605m, LossesCarriedForward: 0m));

    [Fact]
    public void Debts_above_the_threshold_lower_the_wealth() =>
        OnWealth.CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 120_000m)) with { Debts = 25_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 50_000m, Tax: 500m, LossesCarriedForward: 0m));

    [Fact]
    public void Debts_up_to_the_threshold_do_not_lower_the_wealth() =>
        OnWealth.CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 120_000m)) with { Debts = 5_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 70_000m, Tax: 700m, LossesCarriedForward: 0m));

    [Fact]
    public void Debts_larger_than_the_holdings_leave_nothing_to_tax() =>
        OnWealth.CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 120_000m)) with { Debts = 200_000m })
            .ShouldBe(new CapitalTaxResult(0m, 0m, 0m));

    [Fact]
    public void Without_a_debt_rule_debts_and_their_interest_do_not_count()
    {
        (OnWealth with { Debts = [] })
            .CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 120_000m)) with { Debts = 25_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 70_000m, Tax: 700m, LossesCarriedForward: 0m));
        (Box3From2029 with { Debts = [] })
            .CapitalTaxOn(
                2029,
                Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 5_000m)) with { Debts = 20_000m, DebtInterest = 1_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 3_200m, Tax: 1_136m, LossesCarriedForward: 0m));
    }

    // The debts above the threshold, 46,200, leave 153,800 of capital, 94,443 of it above the allowance; the deemed return
    // of 7,280 − 2.70 % × 46,200 counts for 94,443 / 153,800 of it.
    [Fact]
    public void Until_2028_debts_lower_the_capital_and_the_deemed_return()
    {
        var result = Box3In2026.CapitalTaxOn(
            Year,
            Items(
                Holding(AssetClass.Savings, 100_000m, actualReturn: 5_000m),
                Holding(AssetClass.Investments, 100_000m, actualReturn: 10_000m)) with
            {
                Debts = 50_000m,
                DebtInterest = 2_000m,
            });

        var deemed = 6_032.6m * 94_443m / 153_800m;
        result.TaxableAmount.ShouldBeApproximately(deemed);
        result.Tax.ShouldBeApproximately(deemed * 0.36m);
        result.LossesCarriedForward.ShouldBe(0m);
    }

    // Debts of 100,000 count for 96,200, with a deemed return of 2,597.40 against 2,560 on the savings.
    [Fact]
    public void A_deemed_return_on_the_debts_above_that_of_the_holdings_leaves_nothing_to_tax() =>
        Box3In2026.CapitalTaxOn(
                Year,
                Items(Holding(AssetClass.Savings, 200_000m, actualReturn: 10_000m)) with { Debts = 100_000m })
            .ShouldBe(new CapitalTaxResult(0m, 0m, 0m));

    [Fact]
    public void Capital_net_of_the_debts_up_to_the_allowance_is_not_taxed() =>
        Box3In2026.CapitalTaxOn(
                Year,
                Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 5_000m)) with { Debts = 50_000m })
            .ShouldBe(new CapitalTaxResult(0m, 0m, 0m));

    // The debts are below the threshold, so they don't lower the capital, but their interest still lowers the actual
    // return: 800 − 300 is lower than the deemed 520.2304, where 800 alone isn't.
    [Fact]
    public void With_counter_evidence_the_interest_on_every_debt_lowers_the_actual_return() =>
        Box3In2026.CapitalTaxOn(
                Year,
                Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 800m)) with { Debts = 3_000m, DebtInterest = 300m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 500m, Tax: 180m, LossesCarriedForward: 0m));

    [Fact]
    public void From_2029_the_interest_on_debts_lowers_the_actual_return() =>
        Box3From2029.CapitalTaxOn(
                2029,
                Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 5_000m)) with { Debts = 20_000m, DebtInterest = 1_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 2_200m, Tax: 781m, LossesCarriedForward: 0m));

    [Fact]
    public void Interest_received_on_a_debt_adds_to_the_actual_return() =>
        Box3From2029.CapitalTaxOn(
                2029,
                Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 5_000m)) with { Debts = 20_000m, DebtInterest = -500m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 3_700m, Tax: 1_313.5m, LossesCarriedForward: 0m));

    // A loss of 2,000, of which the part above 500 is carried forward.
    [Fact]
    public void Interest_above_the_returns_is_a_loss_carried_forward() =>
        Box3From2029.CapitalTaxOn(
                2029,
                Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 1_000m)) with { Debts = 50_000m, DebtInterest = 3_000m })
            .ShouldBe(new CapitalTaxResult(0m, 0m, LossesCarriedForward: 1_500m));

    [Fact]
    public void Without_holdings_the_interest_on_debts_is_still_a_loss() =>
        Box3From2029.CapitalTaxOn(2029, new CapitalTaxItems { Debts = 20_000m, DebtInterest = 2_000m })
            .ShouldBe(new CapitalTaxResult(0m, 0m, LossesCarriedForward: 1_500m));

    [Fact]
    public void The_losses_carried_forward_are_offset_after_the_allowance() =>
        Box3From2029.CapitalTaxOn(
                2029,
                Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 10_000m)) with { LossesCarriedForward = 3_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 5_200m, Tax: 1_846m, LossesCarriedForward: 0m));

    [Fact]
    public void Rules_on_holdings_that_apply_in_different_years_do_not_have_to_agree()
    {
        var system = new TaxSystem
        {
            Savings = [WealthTax with { UntilYear = 2027 }],
            Investments = [Dutch2026.Box3OtherAssets with { FromYear = 2028 }],
        };
        var items = Items(
            Holding(AssetClass.Savings, 60_000m),
            Holding(AssetClass.Investments, 100_000m, actualReturn: 10_000m));

        system.CapitalTaxOn(2026, items).Tax.ShouldBe(100m);
        system.CapitalTaxOn(2028, items).Tax.ShouldBe(877.8888m);
    }

    [Fact]
    public void Rejects_missing_items()
    {
        Should.Throw<ArgumentNullException>(() => OnWealth.CapitalTaxOn(Year, null!));
        Should.Throw<ArgumentNullException>(() => OnWealth.CapitalTaxOn(Year, new CapitalTaxItems { Holdings = null! }));
    }

    [Fact]
    public void Rejects_negative_debts_or_losses()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => OnWealth.CapitalTaxOn(Year, new CapitalTaxItems { Debts = -1m }));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            OnWealth.CapitalTaxOn(Year, new CapitalTaxItems { LossesCarriedForward = -1m }));
    }

    [Fact]
    public void Rejects_an_undefined_asset_class() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            OnWealth.CapitalTaxOn(Year, Items(Holding((AssetClass)42, 100_000m))));

    // Each rule taxes the holdings of its own class, with its own allowance and tariff.
    [Theory]
    [MemberData(nameof(RulesOfTheirOwn))]
    public void Rules_on_holdings_that_differ_across_the_classes_are_taxes_of_their_own(string difference)
    {
        var (savings, investments) = RulesThatDisagree[difference];
        var system = new TaxSystem { Savings = [savings], Investments = [investments] };
        var onSavings = savings.Calculate(SavingsYear);
        var onInvestments = investments.Calculate(InvestmentsYear);

        system.CapitalTaxOn(Year, Items(new(AssetClass.Savings, SavingsYear), new(AssetClass.Investments, InvestmentsYear)))
            .ShouldBe(new CapitalTaxResult(
                onSavings.TaxableAmount + onInvestments.TaxableAmount,
                onSavings.Tax + onInvestments.Tax,
                LossesCarriedForward: 0m));
    }

    // As in Belgium, savings pay on their interest and a securities account on its value, each above an allowance of its
    // own: 15 % of 500, and 0.15 % of 200,000.
    [Fact]
    public void Each_class_pays_its_own_tax_where_the_rules_differ() =>
        new TaxSystem { Savings = [InterestTax], Investments = [SecuritiesAccountTax] }
            .CapitalTaxOn(
                Year,
                Items(
                    Holding(AssetClass.Savings, 50_000m, actualReturn: 1_520m),
                    Holding(AssetClass.Investments, 1_200_000m, actualReturn: 60_000m)))
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 200_500m, Tax: 375m, LossesCarriedForward: 0m));

    // As in Spain, a tax on wealth over every class beside a tax on the interest on savings alone: the wealth tax keeps one
    // allowance for the holdings together (1 % of 100,000 − 50,000), and the interest tax counts the savings' return
    // alone (15 % of 3,000 − 1,020).
    [Fact]
    public void A_rule_the_classes_share_keeps_one_allowance_beside_a_rule_of_one_class() =>
        new TaxSystem { Savings = [WealthTax, InterestTax], Investments = [WealthTax] }
            .CapitalTaxOn(
                Year,
                Items(
                    Holding(AssetClass.Savings, 60_000m, actualReturn: 3_000m),
                    Holding(AssetClass.Investments, 40_000m, actualReturn: 2_000m)))
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 51_980m, Tax: 797m, LossesCarriedForward: 0m));

    [Fact]
    public void Two_rules_on_holdings_of_one_class_are_both_charged() =>
        new TaxSystem { Savings = [WealthTax, InterestTax] }
            .CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 3_000m)))
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 51_980m, Tax: 797m, LossesCarriedForward: 0m));

    // Debts count against capital taxed as one, as box 3 does, so where they count the rules must agree. The check is on
    // the system's rules, so it holds also when only one of the classes has a holding.
    [Theory]
    [MemberData(nameof(DisagreeingRules))]
    public void Where_debts_count_rules_on_holdings_that_differ_across_the_classes_are_rejected(string difference)
    {
        var (savings, investments) = RulesThatDisagree[difference];
        var system = new TaxSystem
        {
            Savings = [savings],
            Investments = [investments],
            Debts = [new DebtDeduction { Threshold = 5_000m }],
        };

        Should.Throw<InvalidOperationException>(() =>
            system.CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 5_000m))));
    }

    [Fact]
    public void Where_debts_count_two_rules_on_holdings_of_one_class_are_rejected() =>
        Should.Throw<InvalidOperationException>(() =>
            (OnWealth with { Savings = [WealthTax, WealthTax with { Brackets = Brackets.Flat(0.02m) }] })
                .CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 100_000m))));

    // The debt rule ended in 2025, so in 2026 the classes' rules may differ: 1 % of 50,000 and 1 % of 60,000.
    [Fact]
    public void In_a_year_without_a_debt_rule_rules_that_differ_are_taxes_of_their_own() =>
        new TaxSystem
            {
                Savings = [WealthTax],
                Investments = [WealthTax with { Allowance = 40_000m }],
                Debts = [new DebtDeduction { UntilYear = 2025 }],
            }
            .CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 100_000m), Holding(AssetClass.Investments, 100_000m)))
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 110_000m, Tax: 1_100m, LossesCarriedForward: 0m));

    // The losses belong to the one tax that carries them forward: the actual return on investments, 10,000 above 1,800
    // less the 3,000 carried forward at 35.5 %, beside 1 % of the savings above 50,000.
    [Fact]
    public void The_losses_carried_forward_go_to_the_tax_that_carries_them() =>
        new TaxSystem { Savings = [WealthTax], Investments = [Dutch2026.ActualReturn2029] }
            .CapitalTaxOn(
                Year,
                Items(Holding(AssetClass.Savings, 100_000m), Holding(AssetClass.Investments, 100_000m, actualReturn: 10_000m))
                    with { LossesCarriedForward = 3_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 55_200m, Tax: 2_346m, LossesCarriedForward: 0m));

    // A loss of 2,000 on investments, of which the part above 500 adds to the 3,000 carried forward.
    [Fact]
    public void A_loss_is_carried_forward_beside_the_tax_of_another_class() =>
        new TaxSystem { Savings = [WealthTax], Investments = [Dutch2026.ActualReturn2029] }
            .CapitalTaxOn(
                Year,
                Items(Holding(AssetClass.Savings, 100_000m), Holding(AssetClass.Investments, 100_000m, actualReturn: -2_000m))
                    with { LossesCarriedForward = 3_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 50_000m, Tax: 500m, LossesCarriedForward: 4_500m));

    [Fact]
    public void Without_a_tax_that_carries_losses_forward_the_losses_stay_as_they_are() =>
        new TaxSystem { Savings = [WealthTax], Investments = [WealthTax with { Allowance = 40_000m }] }
            .CapitalTaxOn(
                Year,
                Items(Holding(AssetClass.Savings, 100_000m), Holding(AssetClass.Investments, 100_000m)) with { LossesCarriedForward = 1_000m })
            .ShouldBe(new CapitalTaxResult(TaxableAmount: 110_000m, Tax: 1_100m, LossesCarriedForward: 1_000m));

    // The household keeps one pool of losses carried forward, so two taxes that carry losses forward can't apply together.
    [Fact]
    public void Two_taxes_that_carry_losses_forward_in_the_same_year_are_rejected() =>
        Should.Throw<InvalidOperationException>(() =>
            new TaxSystem { Savings = [Dutch2026.ActualReturn2029], Investments = [Dutch2026.ActualReturn2029 with { LossThreshold = 0m }] }
                .CapitalTaxOn(Year, Items(Holding(AssetClass.Savings, 100_000m, actualReturn: 5_000m))));

    private static CapitalHolding Holding(
        AssetClass assetClass,
        decimal openingBalance,
        decimal actualReturn = 0m,
        decimal realizedGain = 0m) =>
        new(assetClass, new CapitalTaxYear { OpeningBalance = openingBalance, Return = actualReturn, RealizedGain = realizedGain });

    private static CapitalTaxItems Items(params CapitalHolding[] holdings) => new() { Holdings = holdings };
}
