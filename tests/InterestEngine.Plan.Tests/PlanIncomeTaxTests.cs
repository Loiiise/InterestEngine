namespace InterestEngine.Plan.Tests;

// The income tax of a taxed plan is one calculation a year, at the end of its last month: the own income of the taxation,
// with the deductible part of the pension contributions, the taxable part of the payouts, and the own home's imputed rent
// and deductible interest, so they share the brackets. What that changes in the tax on the own income alone is paid from
// cash, or refunded into it. A flat 40 % on an own income of 50,000 keeps the hand-checked values round: 20,000 on the own
// income alone, and 40 % of every item.
public class PlanIncomeTaxTests
{
    private static readonly PensionAccount Pension = Plans.Pension("Lijfrente", 0m, accumulationYears: 5, payoutYears: 5);

    [Fact]
    public void An_untaxed_plan_reports_no_income_tax_and_no_taxes()
    {
        var results = Calculate(new PlanOptions { CashFlow = Plans.Income(3_000m) }, 0m, 24);

        results.ShouldAllBe(result => result.IncomeTax == null && result.Taxes == default(Amount));
    }

    [Fact]
    public void A_taxed_plan_reports_the_income_tax_in_the_last_month_of_every_year()
    {
        var results = Calculate(Taxed(PlanTaxes.Flat(0.4m)), 0m, 36);

        for (var month = 1; month <= results.Count; month++)
        {
            (results[month - 1].IncomeTax is not null).ShouldBe(month % 12 == 0, $"month {month}");
        }
    }

    [Fact]
    public void Without_items_of_the_plan_the_income_tax_is_that_of_the_own_income_and_nothing_is_settled()
    {
        var result = Calculate(Taxed(PlanTaxes.Flat(0.4m)), 0m, 12)[11];

        var tax = result.IncomeTaxOf();
        tax.OwnIncome.Nominal.ShouldBe(50_000m);
        tax.TaxableIncome.Nominal.ShouldBe(50_000m);
        tax.Tax.Nominal.ShouldBe(20_000m);
        tax.TaxOnOwnIncome.Nominal.ShouldBe(20_000m);
        tax.Settlement.Nominal.ShouldBe(0m);
        result.Taxes.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_deducted_contribution_is_refunded_into_cash_at_the_end_of_the_year()
    {
        var results = Calculate(
            Taxed(PlanTaxes.Flat(0.4m)) with { Accounts = [Pension], Allocation = [PlanTaxes.Contribute(Pension, 5_000m)] },
            10_000m,
            12);

        var tax = results[11].IncomeTaxOf();
        tax.DeductedContributions.Nominal.ShouldBe(5_000m);
        tax.TaxableIncome.Nominal.ShouldBe(45_000m);
        tax.Tax.Nominal.ShouldBe(18_000m);
        tax.Settlement.Nominal.ShouldBe(-2_000m);
        results[11].Taxes.Nominal.ShouldBe(-2_000m);
        results[10].Cash.ClosingBalance.Nominal.ShouldBe(5_000m);
        results[11].Cash.ClosingBalance.Nominal.ShouldBe(7_000m);
    }

    [Fact]
    public void The_deduction_limit_caps_what_is_deducted()
    {
        var system = PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = _ => 3_000m };

        var tax = Calculate(
                Taxed(system) with { Accounts = [Pension], Allocation = [PlanTaxes.Contribute(Pension, 5_000m)] },
                10_000m,
                12)[11]
            .IncomeTaxOf();

        tax.DeductedContributions.Nominal.ShouldBe(3_000m);
        tax.Settlement.Nominal.ShouldBe(-1_200m);
    }

    [Fact]
    public void The_pensions_share_one_deduction_limit()
    {
        var other = Plans.Pension("Lijfrenteverzekering", 0m, accumulationYears: 5, payoutYears: 5);
        var system = PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = _ => 3_000m };

        var tax = Calculate(
                Taxed(system) with
                {
                    Accounts = [Pension, other],
                    Allocation = [PlanTaxes.Contribute(Pension, 2_000m), PlanTaxes.Contribute(other, 2_000m)],
                },
                10_000m,
                12)[11]
            .IncomeTaxOf();

        tax.DeductedContributions.Nominal.ShouldBe(3_000m);
        tax.Settlement.Nominal.ShouldBe(-1_200m);
    }

    [Fact]
    public void A_payout_is_taxed_as_income_at_the_end_of_the_year_and_a_starting_balance_counts_as_deducted()
    {
        var paying = Plans.Pension("Lijfrente", 0m, accumulationYears: 0, payoutYears: 1, startingBalance: 10_000m);

        var result = Calculate(Taxed(PlanTaxes.Flat(0.4m)) with { Accounts = [paying] }, 0m, 12)[11];

        var tax = result.IncomeTaxOf();
        tax.TaxablePayouts.Nominal.ShouldBe(10_000m);
        tax.Tax.Nominal.ShouldBe(24_000m);
        tax.Settlement.Nominal.ShouldBe(4_000m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(6_000m);
    }

    [Fact]
    public void A_payout_that_pays_back_contributions_that_were_not_deducted_is_tax_free_up_to_them()
    {
        var pension = Plans.Pension("Lijfrente", 0m, accumulationYears: 1, payoutYears: 1);
        var system = PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = _ => 3_000m };

        var results = Calculate(
            Taxed(system) with { Accounts = [pension], Allocation = [PlanTaxes.Contribute(pension, 5_000m)] },
            5_000m,
            24);

        // 2,000 of the 5,000 wasn't deducted, so it comes back tax-free with the payout of 5,000.
        results[11].IncomeTaxOf().DeductedContributions.Nominal.ShouldBe(3_000m);
        results[23].IncomeTaxOf().TaxablePayouts.Nominal.ShouldBe(3_000m);
        results[23].IncomeTaxOf().Settlement.Nominal.ShouldBe(1_200m);
    }

    [Fact]
    public void The_part_beyond_the_limit_comes_back_tax_free_with_the_pension_it_went_into()
    {
        var first = Plans.Pension("Lijfrente", 0m, accumulationYears: 1, payoutYears: 1);
        var second = Plans.Pension("Lijfrenteverzekering", 0m, accumulationYears: 2, payoutYears: 1);
        var system = PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = _ => 3_000m };

        var results = Calculate(
            Taxed(system) with
            {
                Accounts = [first, second],
                Allocation = [PlanTaxes.Contribute(first, 2_000m), PlanTaxes.Contribute(second, 2_000m)],
            },
            10_000m,
            36);

        // The limit takes the first contribution in full and 1,000 of the second, the first year's; the second year's is
        // deducted in full. So the first pension's payout is all taxable, and 1,000 of the second's comes back tax-free.
        results[23].IncomeTaxOf().TaxablePayouts.Nominal.ShouldBe(2_000m);
        results[35].IncomeTaxOf().TaxablePayouts.Nominal.ShouldBe(3_000m);
    }

    [Fact]
    public void The_imputed_rent_of_the_own_home_is_added()
    {
        var result = Calculate(
            Taxed(PlanTaxes.WithOwnHome(0.4m, imputedRent: 0.01m)) with { Homes = [Plans.Home("Huis", 300_000m)] },
            0m,
            12)[11];

        var tax = result.IncomeTaxOf();
        tax.ImputedRent.Nominal.ShouldBe(3_000m);
        tax.TaxableIncome.Nominal.ShouldBe(53_000m);
        tax.Settlement.Nominal.ShouldBe(1_200m);
        result.Taxes.Nominal.ShouldBe(1_200m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(-1_200m);
    }

    [Fact]
    public void The_deductible_interest_of_the_own_homes_mortgages_is_deducted()
    {
        var bank = Plans.Mortgage("Bank", 200_000m).Deductible();

        var tax = Calculate(
                Taxed(PlanTaxes.WithOwnHome(0.4m)) with { Homes = [Plans.Home("Huis", 300_000m, bank)] },
                12_000m,
                12)[11]
            .IncomeTaxOf();

        tax.DeductibleInterest.Nominal.ShouldBe(12_000m);
        tax.TaxableIncome.Nominal.ShouldBe(38_000m);
        tax.Settlement.Nominal.ShouldBe(-4_800m);
    }

    [Fact]
    public void Interest_outside_a_mortgages_deduction_months_is_not_deducted()
    {
        // An interest-only mortgage has no deduction months unless set.
        var bank = Plans.Mortgage("Bank", 200_000m);

        Calculate(Taxed(PlanTaxes.WithOwnHome(0.4m)) with { Homes = [Plans.Home("Huis", 300_000m, bank)] }, 12_000m, 12)[11]
            .IncomeTaxOf()
            .DeductibleInterest.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_imputed_rent_counts_for_the_months_the_own_home_is_owned()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 240_000m);
        var purchase = new HomePurchase
        {
            Name = "Huis gekocht",
            Home = Plans.Home("Huis", 240_000m),
            DownPaymentShare = 1m,
            PaidFrom = [savings],
            NotBefore = Moment.Month(7),
        };

        var results = Calculate(
            Taxed(PlanTaxes.WithOwnHome(0.4m, imputedRent: 0.01m)) with { Accounts = [savings], Milestones = [purchase] },
            0m,
            24);

        results[11].IncomeTaxOf().ImputedRent.Nominal.ShouldBe(1_200m);
        results[11].IncomeTaxOf().Settlement.Nominal.ShouldBe(480m);
        results[23].IncomeTaxOf().ImputedRent.Nominal.ShouldBe(2_400m);
    }

    [Fact]
    public void The_interest_counts_from_the_month_the_own_home_is_bought()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 120_000m);
        var purchase = new HomePurchase
        {
            Name = "Huis gekocht",
            Home = Plans.Home("Huis", 240_000m, Plans.Mortgage("Bank").Deductible()),
            DownPaymentShare = 0.5m,
            PaidFrom = [savings],
            NotBefore = Moment.Month(7),
        };

        var tax = Calculate(
                Taxed(PlanTaxes.WithOwnHome(0.4m)) with { Accounts = [savings], Milestones = [purchase] },
                10_000m,
                12)[11]
            .IncomeTaxOf();

        // 120,000 borrowed at 0.5 % a month, from month 7 on.
        tax.DeductibleInterest.Nominal.ShouldBe(3_600m);
        tax.Settlement.Nominal.ShouldBe(-1_440m);
    }

    [Fact]
    public void A_home_that_is_not_the_own_home_plays_no_part_in_the_income_tax()
    {
        var home = Plans.Home("Pand", 300_000m, Plans.Mortgage("Bank", 200_000m).Deductible()) with { IsOwnHome = false };

        var tax = Calculate(
                Taxed(PlanTaxes.WithOwnHome(0.4m, imputedRent: 0.01m)) with { Homes = [home] },
                12_000m,
                12)[11]
            .IncomeTaxOf();

        tax.ImputedRent.ShouldBe(default(Amount));
        tax.DeductibleInterest.ShouldBe(default(Amount));
        tax.Settlement.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_deductions_of_a_pension_and_a_mortgage_share_the_brackets()
    {
        var system = new TaxSystem
        {
            IncomeTax = [new IncomeTax { Brackets = [new(0m, 0.3m), new(50_000m, 0.5m)] }],
            OwnHome = [new OwnHomeTax()],
        };
        var bank = Plans.Mortgage("Bank", 200_000m).Deductible();

        var tax = Calculate(
                Taxed(system, income: 60_000m) with
                {
                    Accounts = [Pension],
                    Homes = [Plans.Home("Huis", 300_000m, bank)],
                    Allocation = [PlanTaxes.Contribute(Pension, 5_000m)],
                },
                20_000m,
                12)[11]
            .IncomeTaxOf();

        // Together they take the income from 60,000 down to 43,000: 10,000 of it saves 50 % and 7,000 saves 30 %. Each
        // settled on its own against the own income, they would save 2,500 and 5,600, 8,100 together.
        tax.TaxOnOwnIncome.Nominal.ShouldBe(20_000m);
        tax.Tax.Nominal.ShouldBe(12_900m);
        tax.Settlement.Nominal.ShouldBe(-7_100m);
    }

    [Fact]
    public void The_own_home_rules_apply_in_full()
    {
        var tax = Calculate(
                Taxed(PlanTaxes.WithOwnHome(0.4m, imputedRent: 0.01m, excessImputedRentDeduction: 0.5m)) with
                {
                    Homes = [Plans.Home("Huis", 300_000m)],
                },
                0m,
                12)[11]
            .IncomeTaxOf();

        tax.ImputedRent.Nominal.ShouldBe(3_000m);
        tax.ExcessImputedRentDeduction.Nominal.ShouldBe(1_500m);
        tax.Settlement.Nominal.ShouldBe(600m);
    }

    [Fact]
    public void In_a_year_without_an_income_tax_nothing_is_settled()
    {
        var system = new TaxSystem { IncomeTax = [PlanTaxes.FlatIncomeTax(0.4m) with { UntilYear = 2026 }] };

        var results = Calculate(
            Taxed(system) with { Accounts = [Pension], Allocation = [PlanTaxes.Contribute(Pension, 5_000m)] },
            10_000m,
            24);

        results[11].IncomeTaxOf().Settlement.Nominal.ShouldBe(-2_000m);
        results[23].IncomeTaxOf().Tax.ShouldBe(default(Amount));
        results[23].IncomeTaxOf().Settlement.ShouldBe(default(Amount));
        results[23].Taxes.ShouldBe(default(Amount));
    }

    [Fact]
    public void From_the_state_pension_year_the_income_tax_for_that_age_applies()
    {
        var system = PlanTaxes.Flat(0.4m) with { IncomeTaxFromStatePensionAge = [PlanTaxes.FlatIncomeTax(0.2m)] };

        var results = Calculate(
            new PlanOptions { Taxation = PlanTaxes.Of(system) with { StatePensionYear = 2027 } },
            0m,
            24);

        results[11].IncomeTaxOf().TaxOnOwnIncome.Nominal.ShouldBe(20_000m);
        results[23].IncomeTaxOf().TaxOnOwnIncome.Nominal.ShouldBe(10_000m);
    }

    [Fact]
    public void The_income_tax_follows_the_inflation_of_the_year_before_and_is_deflated_at_the_end_of_the_month()
    {
        var results = Calculate(
            Taxed(PlanTaxes.Flat(0.4m)) with { AnnualInflationRate = Plans.InflationOfOnePercent },
            0m,
            24);

        var tax = results[23].IncomeTaxOf();
        tax.OwnIncome.Nominal.ShouldBeApproximately(50_000m * Plans.YearOfOnePercentAMonth);
        tax.TaxOnOwnIncome.Nominal.ShouldBeApproximately(20_000m * Plans.YearOfOnePercentAMonth);
        tax.TaxOnOwnIncome.Real.ShouldBeApproximately(tax.TaxOnOwnIncome.Nominal / results[23].PriceIndex);
        tax.OwnIncome.Real.ShouldBeApproximately(tax.OwnIncome.Nominal / results[23].PriceIndex);
    }

    [Fact]
    public void The_pensions_and_mortgages_run_untaxed_but_the_mortgage_reports_its_deductible_interest()
    {
        var bank = Plans.Mortgage("Bank", 200_000m).Deductible();

        var result = Calculate(
            Taxed(PlanTaxes.WithOwnHome(0.4m)) with
            {
                Accounts = [Pension],
                Homes = [Plans.Home("Huis", 300_000m, bank)],
                Allocation = [PlanTaxes.Contribute(Pension, 5_000m)],
            },
            20_000m,
            12)[11];

        result.Of(Pension).ShouldNotBeNull().TaxRefund.ShouldBe(default(Amount));
        result.Of(bank).ShouldNotBeNull().TaxBenefit.ShouldBe(default(Amount));
        result.Of(bank).ShouldNotBeNull().DeductibleInterest.Nominal.ShouldBe(1_000m);
    }

    /// <summary>A plan taxed under a system from 2026, for an own income in every year.</summary>
    private static PlanOptions Taxed(TaxSystem system, decimal income = 50_000m) =>
        new() { Taxation = PlanTaxes.Of(system, income) };

    private static IReadOnlyList<PlanPeriodResult> Calculate(PlanOptions options, decimal startingAmount, int months) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
