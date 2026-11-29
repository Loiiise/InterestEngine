namespace InterestEngine.Plan.Tests;

// A taxed plan is checked when the calculator is created: its taxation, the options that need one, and the asset classes it
// taxes. Every test changes one thing in a plan that takes its net income from the taxation, taxes cash and savings, and
// contributes the most that can be deducted to a pension.
public class PlanTaxValidationTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen", startingBalance: 5_000m).Taxed(AssetClass.Savings);
    private static readonly PensionAccount Pension =
        Plans.Pension("Lijfrente", 0.05m, accumulationYears: 20, payoutYears: 15);

    private static readonly TaxSystem System = PlanTaxes.Flat(0.4m) with
    {
        PensionDeductionLimit = _ => 4_000m,
        Savings = [PlanTaxes.Wealth(0.01m)],
    };

    [Fact]
    public void A_plan_is_untaxed_unless_set()
    {
        new PlanOptions().Taxation.ShouldBeNull();
        new CashOptions().AssetClass.ShouldBeNull();
    }

    [Fact]
    public void Accepts_a_taxed_plan() => Should.NotThrow(() => new PlanCalculator(Full()));

    [Fact]
    public void Accepts_a_taxed_plan_through_the_scenario_calculator() =>
        Should.NotThrow(() => new ScenarioPlanCalculator(Full()));

    [Fact]
    public void Rejects_a_taxation_with_a_start_year_below_1() =>
        Reject<ArgumentOutOfRangeException>(Full() with { Taxation = PlanTaxes.Of(System) with { StartYear = 0 } });

    [Fact]
    public void Rejects_a_taxation_with_a_negative_income() =>
        Reject<ArgumentOutOfRangeException>(Full() with { Taxation = PlanTaxes.Of(System, income: -1m) });

    [Fact]
    public void Rejects_a_taxation_without_a_system() =>
        Reject<ArgumentException>(Full() with { Taxation = PlanTaxes.Of(System) with { System = null! } });

    [Fact]
    public void Rejects_a_taxation_with_an_invalid_system() =>
        Reject<ArgumentException>(Full() with
        {
            Taxation = PlanTaxes.Of(System with
            {
                IncomeTax = [PlanTaxes.FlatIncomeTax(0.4m), PlanTaxes.FlatIncomeTax(0.3m)],
            }),
        });

    [Fact]
    public void Rejects_net_income_from_a_taxation_the_plan_does_not_have() =>
        Reject<ArgumentException>(new PlanOptions { CashFlow = new CashFlow { NetIncomeFromTaxation = true } });

    [Fact]
    public void Rejects_a_contribution_without_an_amount_in_an_untaxed_plan() =>
        Reject<ArgumentException>(new PlanOptions { Accounts = [Pension], Allocation = [PlanTaxes.MaxOut(Pension)] });

    [Fact]
    public void Rejects_a_contribution_without_an_amount_under_a_system_without_a_deduction_limit() =>
        Reject<ArgumentException>(Full() with { Taxation = PlanTaxes.Of(System with { PensionDeductionLimit = null }) });

    [Fact]
    public void Accepts_contributions_with_an_amount_under_a_system_without_a_deduction_limit() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Taxation = PlanTaxes.Of(System with { PensionDeductionLimit = null }),
            Allocation = [PlanTaxes.Contribute(Pension, 1_000m)],
        }));

    [Fact]
    public void Rejects_cash_with_an_asset_class_that_is_not_defined() =>
        Reject<ArgumentOutOfRangeException>(Full() with { Cash = new CashOptions { AssetClass = (AssetClass)99 } });

    [Fact]
    public void Rejects_a_pot_with_an_asset_class_that_is_not_defined() =>
        Reject<ArgumentOutOfRangeException>(Full() with
        {
            Accounts = [Savings, Pension, Plans.Pot("Beleggen").Taxed((AssetClass)99)],
        });

    [Fact]
    public void An_untaxed_plan_ignores_asset_classes() =>
        Should.NotThrow(() => new PlanCalculator(new PlanOptions
        {
            Cash = new CashOptions { AssetClass = (AssetClass)99 },
            Accounts = [Plans.Pot("Beleggen").Taxed((AssetClass)99)],
        }));

    // Rules on holdings that differ across the asset classes are taxes of their own, each on the holdings of its classes.
    [Fact]
    public void Accepts_rules_on_holdings_that_differ_across_the_asset_classes() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Taxation = PlanTaxes.Of(System with { Investments = [PlanTaxes.Wealth(0.02m)] }),
        }));

    [Fact]
    public void Accepts_two_rules_on_holdings_of_one_asset_class_in_the_same_year() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Taxation = PlanTaxes.Of(System with { Savings = [PlanTaxes.Wealth(0.01m), PlanTaxes.ActualReturn(0.3m)] }),
        }));

    // Debts count against capital taxed as one, as box 3 does with one allowance and one tariff, so in a year with a debt
    // rule the rules on holdings may differ in their deemed return alone.
    [Fact]
    public void Rejects_rules_on_holdings_that_differ_across_the_asset_classes_in_a_year_debts_count() =>
        Reject<ArgumentException>(Full() with
        {
            Taxation = PlanTaxes.Of(System with
            {
                Investments = [PlanTaxes.Wealth(0.02m)],
                Debts = [new DebtDeduction { Threshold = 5_000m }],
            }),
        });

    [Fact]
    public void Rejects_two_rules_on_holdings_of_one_asset_class_in_a_year_debts_count() =>
        Reject<ArgumentException>(Full() with
        {
            Taxation = PlanTaxes.Of(System with
            {
                Savings = [PlanTaxes.Wealth(0.01m), PlanTaxes.Wealth(0.01m)],
                Debts = [new DebtDeduction { Threshold = 5_000m }],
            }),
        });

    [Fact]
    public void Accepts_rules_on_holdings_that_differ_in_years_without_a_debt_rule() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Taxation = PlanTaxes.Of(System with
            {
                Investments = [PlanTaxes.Wealth(0.02m) with { FromYear = 2030 }],
                Debts = [new DebtDeduction { Threshold = 5_000m, UntilYear = 2029 }],
            }),
        }));

    // The household keeps one pool of losses carried forward, so two taxes that carry losses forward can't apply in the
    // same year.
    [Fact]
    public void Rejects_two_taxes_that_carry_losses_forward_in_the_same_year() =>
        Reject<ArgumentException>(Full() with
        {
            Taxation = PlanTaxes.Of(System with
            {
                Savings = [PlanTaxes.ActualReturn(0.3m) with { CarryForwardLosses = true }],
                Investments = [PlanTaxes.ActualReturn(0.25m) with { CarryForwardLosses = true }],
            }),
        });

    [Fact]
    public void Accepts_rules_on_holdings_that_apply_in_different_years() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Taxation = PlanTaxes.Of(System with
            {
                Savings = [PlanTaxes.Wealth(0.01m) with { UntilYear = 2028 }],
                Investments = [PlanTaxes.ActualReturn(0.3m) with { FromYear = 2029 }],
            }),
        }));

    [Fact]
    public void Accepts_a_rule_on_realized_gains_beside_the_rules_on_holdings() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Taxation = PlanTaxes.Of(System with { RealEstate = [PlanTaxes.RealizedGain(0.3m)] }),
        }));

    [Fact]
    public void Accepts_the_dutch_taxes() =>
        Should.NotThrow(() => new PlanCalculator(Full() with { Taxation = PlanTaxes.Of(TaxSystemPresets.For(Country.Netherlands, 2026)) }));

    [Fact]
    public void Rejects_a_pot_with_a_taxation_of_its_own_in_a_taxed_plan()
    {
        var pot = Plans.Pot("Beleggen").Taxed(AssetClass.Investments);

        Reject<ArgumentException>(Full() with
        {
            Accounts = [Savings, Pension, pot with { Options = pot.Options with { Taxation = PlanTaxes.Of(System) } }],
        });
    }

    /// <summary>
    /// A valid taxed plan: its net income from the taxation, cash and savings taxed, and the most that can be deducted
    /// contributed to a pension.
    /// </summary>
    private static PlanOptions Full() => new()
    {
        Taxation = PlanTaxes.Of(System),
        Cash = new CashOptions { AssetClass = AssetClass.Savings },
        CashFlow = new CashFlow { NetIncomeFromTaxation = true },
        Accounts = [Savings, Pension],
        Allocation = [PlanTaxes.MaxOut(Pension)],
    };

    private static void Reject<TException>(PlanOptions options)
        where TException : Exception =>
        Should.Throw<TException>(() => new PlanCalculator(options));
}
