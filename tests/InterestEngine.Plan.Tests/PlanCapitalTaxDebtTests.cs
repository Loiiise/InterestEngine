using InterestEngine.Loan;

namespace InterestEngine.Plan.Tests;

// Debts in the household's taxes on capital (box 3): the loans, the pots without an asset class that start a year below
// zero, and the mortgages of the homes that aren't the own home. What they owe on 1 January counts against the capital,
// and the interest charged on them during the year against the return, as far as the system's debt rule says. A tax of
// 1 % on wealth, without an allowance or a debt threshold, keeps the hand-checked values round.
public class PlanCapitalTaxDebtTests
{
    private static readonly TaxSystem OnWealth = new()
    {
        Savings = [PlanTaxes.Wealth(0.01m)],
        Investments = [PlanTaxes.Wealth(0.01m)],
        RealEstate = [PlanTaxes.Wealth(0.01m)],
        Debts = [new DebtDeduction()],
    };

    private static readonly PotAccount Savings = Plans.Pot("Sparen", startingBalance: 100_000m).Taxed(AssetClass.Savings);

    // A loan of 20,000 paid off by 1,000 a month: it owes 20,000 on the first 1 January, 8,000 on the second and nothing
    // on the third.
    [Fact]
    public void A_loan_lowers_the_capital_by_what_it_owes_on_1_January()
    {
        var loan = Plans.Loan("Autolening", 20_000m, annualInterestRate: 0m, termInPeriods: 20);

        var results = Calculate(Taxed(OnWealth) with { Accounts = [Savings, loan] }, 50_000m, 36);

        results[11].CapitalTax.ShouldNotBeNull().Debts.Nominal.ShouldBe(20_000m);
        results[11].Taxes.Nominal.ShouldBe(800m);
        results[23].CapitalTax.ShouldNotBeNull().Debts.Nominal.ShouldBe(8_000m);
        results[23].Taxes.Nominal.ShouldBe(920m);
        results[35].CapitalTax.ShouldNotBeNull().Debts.ShouldBe(default(Amount));
        results[35].Taxes.Nominal.ShouldBe(1_000m);
    }

    // At 1 % a month on a debt that falls by 1,000 a month from 20,000: 1 % of 20,000 + 19,000 + … + 9,000.
    [Fact]
    public void A_loan_counts_the_interest_it_was_charged_during_the_year()
    {
        var loan = Plans.Loan("Autolening", 20_000m, termInPeriods: 20);

        var results = Calculate(Taxed(OnWealth) with { Accounts = [Savings, loan] }, 50_000m, 12);

        results[11].CapitalTax.ShouldNotBeNull().DebtInterest.Nominal.ShouldBe(1_740m);
        results.Sum(result => result.Of(loan).ShouldNotBeNull().Interest.Nominal).ShouldBe(1_740m);
    }

    [Fact]
    public void A_pot_without_an_asset_class_below_zero_is_a_debt()
    {
        var loan = Plans.Pot("Lening", startingBalance: -20_000m);

        var result = Calculate(Taxed(OnWealth) with { Accounts = [Savings, loan] }, 0m, 12)[11];

        result.CapitalTax.ShouldNotBeNull().Debts.Nominal.ShouldBe(20_000m);
        result.Taxes.Nominal.ShouldBe(800m);
    }

    [Fact]
    public void A_pot_without_an_asset_class_above_zero_is_no_debt()
    {
        var untaxed = Plans.Pot("Spaarpot", startingBalance: 20_000m);

        var result = Calculate(Taxed(OnWealth) with { Accounts = [Savings, untaxed] }, 0m, 12)[11];

        result.CapitalTax.ShouldNotBeNull().Debts.ShouldBe(default(Amount));
        result.CapitalTax.ShouldNotBeNull().Capital.Nominal.ShouldBe(100_000m);
        result.Taxes.Nominal.ShouldBe(1_000m);
    }

    // An interest-only mortgage at 0.5 % a month: 750 of interest a month.
    [Fact]
    public void The_mortgages_of_a_home_that_is_not_the_own_home_are_debts()
    {
        var home = Plans.Home("Pand", 200_000m, Plans.Mortgage("Bank", 150_000m)) with { IsOwnHome = false };

        var result = Calculate(Taxed(OnWealth) with { Homes = [home] }, 20_000m, 12)[11];

        result.CapitalTax.ShouldBe(new PlanCapitalTax
        {
            Capital = new Amount(200_000m, 200_000m),
            Debts = new Amount(150_000m, 150_000m),
            DebtInterest = new Amount(9_000m, 9_000m),
            TaxableAmount = new Amount(50_000m, 50_000m),
            Tax = new Amount(500m, 500m),
        });
        result.Taxes.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void The_mortgages_of_the_own_home_are_no_debts()
    {
        var home = Plans.Home("Huis", 200_000m, Plans.Mortgage("Bank", 150_000m));

        var result = Calculate(Taxed(OnWealth) with { Accounts = [Savings], Homes = [home] }, 20_000m, 12)[11];

        result.CapitalTax.ShouldNotBeNull().Debts.ShouldBe(default(Amount));
        result.CapitalTax.ShouldNotBeNull().DebtInterest.ShouldBe(default(Amount));
        result.Taxes.Nominal.ShouldBe(1_000m);
    }

    // Bought in month 3 with 20,000 of own funds and 80,000 borrowed interest-only at 0.5 % a month: in the first year the
    // home and its mortgage aren't there on 1 January, but ten months of interest are charged.
    [Fact]
    public void A_mortgage_taken_out_during_a_year_counts_from_the_next_1_January()
    {
        var savings = Plans.Pot("Spaarpot", startingBalance: 50_000m);
        var purchase = new HomePurchase
        {
            Name = "Pand gekocht",
            Home = Plans.Home("Pand", 100_000m, Plans.Mortgage("Bank")) with { IsOwnHome = false },
            DownPaymentShare = 0.2m,
            PaidFrom = [savings],
            NotBefore = Moment.Month(3),
        };

        var results = Calculate(Taxed(OnWealth) with { Accounts = [savings], Milestones = [purchase] }, 10_000m, 24);

        var first = results[11].CapitalTax.ShouldNotBeNull();
        first.Debts.ShouldBe(default(Amount));
        first.DebtInterest.Nominal.ShouldBe(4_000m);
        first.Tax.ShouldBe(default(Amount));
        var second = results[23].CapitalTax.ShouldNotBeNull();
        second.Capital.Nominal.ShouldBe(100_000m);
        second.Debts.Nominal.ShouldBe(80_000m);
        second.DebtInterest.Nominal.ShouldBe(4_800m);
        second.Tax.Nominal.ShouldBe(200m);
    }

    [Fact]
    public void Debts_larger_than_the_holdings_leave_nothing_to_tax()
    {
        var loan = Plans.Pot("Lening", startingBalance: -150_000m);

        Calculate(Taxed(OnWealth) with { Accounts = [Savings, loan] }, 0m, 12)[11].Taxes.ShouldBe(default(Amount));
    }

    [Fact]
    public void Without_a_debt_rule_the_debts_are_reported_but_lower_nothing()
    {
        var loan = Plans.Pot("Lening", startingBalance: -20_000m);

        var result = Calculate(Taxed(OnWealth with { Debts = [] }) with { Accounts = [Savings, loan] }, 0m, 12)[11];

        result.CapitalTax.ShouldNotBeNull().Debts.Nominal.ShouldBe(20_000m);
        result.Taxes.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void The_interest_on_the_debts_lowers_the_actual_return()
    {
        var savings = Plans.Pot("Sparen", 0.06m, 100_000m).Taxed(AssetClass.Savings);
        var loan = Plans.Loan("Autolening", 20_000m, termInPeriods: 20);
        var system = new TaxSystem { Savings = [PlanTaxes.ActualReturn(0.3m)], Debts = [new DebtDeduction()] };

        var results = Calculate(Taxed(system) with { Accounts = [savings, loan] }, 50_000m, 12);

        var tax = results[11].CapitalTax.ShouldNotBeNull();
        tax.Return.Nominal.ShouldBeApproximately(results.Sum(result => result.Of(savings).ShouldNotBeNull().Interest.Nominal));
        tax.DebtInterest.Nominal.ShouldBe(1_740m);
        tax.Tax.Nominal.ShouldBeApproximately(0.3m * (tax.Return.Nominal - 1_740m));
    }

    // Interest of 1,740 in the first year and 360 in the second, with nothing to set it against.
    [Fact]
    public void Interest_above_the_return_is_a_loss_carried_forward()
    {
        var loan = Plans.Loan("Autolening", 20_000m, termInPeriods: 20);
        var system = new TaxSystem
        {
            Savings = [PlanTaxes.ActualReturn(0.3m) with { CarryForwardLosses = true }],
            Debts = [new DebtDeduction()],
        };

        var results = Calculate(Taxed(system) with { Accounts = [Savings, loan] }, 50_000m, 24);

        results[11].CapitalTax.ShouldNotBeNull().LossesCarriedForward.Nominal.ShouldBe(1_740m);
        results[23].CapitalTax.ShouldNotBeNull().LossesCarriedForward.Nominal.ShouldBe(2_100m);
        results[23].Taxes.ShouldBe(default(Amount));
    }

    // Two savings pots of €50,000, each below an allowance of its own, pay together; a loan of €20,000 counts for 16,200,
    // which leaves 83,800 of capital, 24,443 of it above the allowance. The deemed return of 1,280 − 2.70 % × 16,200
    // counts for 24,443 / 83,800 of it.
    [Fact]
    public void Under_the_dutch_taxes_a_loan_lowers_box_3_on_two_savings_pots_in_2026()
    {
        var savings = Plans.Pot("Sparen", 0.03m, 50_000m).Taxed(AssetClass.Savings);
        var deposit = Plans.Pot("Deposito", 0.03m, 50_000m).Taxed(AssetClass.Savings);
        var loan = Plans.Loan("Autolening", 20_000m, annualInterestRate: 0.06m, termInPeriods: 20);
        var options = Taxed(TaxSystemPresets.For(Country.Netherlands, 2026)) with { Accounts = [savings, deposit] };

        var withoutLoan = Calculate(options, 30_000m, 12)[11];
        var withLoan = Calculate(options with { Accounts = [savings, deposit, loan] }, 30_000m, 12)[11];

        withoutLoan.CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(187.282944m);
        withLoan.CapitalTax.ShouldNotBeNull().Tax.Nominal
            .ShouldBeApproximately((1_280m - 437.4m) * 24_443m / 83_800m * 0.36m);
    }

    [Fact]
    public void A_loan_in_a_plan_without_holdings_lowers_nothing()
    {
        var loan = Plans.Loan("Autolening", 20_000m, LoanRepaymentType.Annuity, termInPeriods: 48);

        var result = Calculate(Taxed(OnWealth) with { Accounts = [loan] }, 50_000m, 12)[11];

        result.CapitalTax.ShouldNotBeNull().Debts.Nominal.ShouldBe(20_000m);
        result.Taxes.ShouldBe(default(Amount));
    }

    /// <summary>A plan taxed under a system from 2026, for an own income of 50,000 in every year.</summary>
    private static PlanOptions Taxed(TaxSystem system) => new() { Taxation = PlanTaxes.Of(system) };

    private static IReadOnlyList<PlanPeriodResult> Calculate(PlanOptions options, decimal startingAmount, int months) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
