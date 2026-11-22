namespace InterestEngine.Plan.Tests;

// With a fiscal partner, the income tax is two calculations a year: each partner on their own income, in their own brackets.
// The own home's imputed rent and deductible interest go to one partner every year, the one with whom the partners' tax
// together is lowest, and the first (the person of PlanOptions.Taxation) when it is the same. With NetIncomeFromTaxation
// both partners' net incomes come in. Two brackets, 30 % up to 50,000 and 50 % above, make the choice of partner matter;
// an income of 80,000 pays 30,000 on its own, and one of 30,000 pays 9,000.
public class PlanPartnerIncomeTaxTests
{
    private static readonly MortgageAccount Bank = Plans.Mortgage("Bank", 200_000m).Deductible();

    [Fact]
    public void A_plan_has_no_fiscal_partner_unless_set() => new PlanOptions().FiscalPartner.ShouldBeNull();

    [Fact]
    public void A_plan_without_a_partner_reports_no_partner_income_tax()
    {
        var results = Calculate(new PlanOptions { Taxation = PlanTaxes.Of(PlanTaxes.Flat(0.4m)) }, 0m, 24);

        results.ShouldAllBe(result => result.PartnerIncomeTax == null);
    }

    [Fact]
    public void A_plan_with_a_partner_reports_the_partners_income_tax_in_the_last_month_of_every_year()
    {
        var results = Calculate(Partners(PlanTaxes.Flat(0.4m), 50_000m, 30_000m), 0m, 36);

        for (var month = 1; month <= results.Count; month++)
        {
            (results[month - 1].PartnerIncomeTax is not null).ShouldBe(month % 12 == 0, $"month {month}");
            (results[month - 1].IncomeTax is not null).ShouldBe(month % 12 == 0, $"month {month}");
        }
    }

    [Fact]
    public void Each_partner_is_taxed_on_their_own_income_in_their_own_brackets()
    {
        var result = Calculate(Partners(Progressive(), 80_000m, 30_000m), 0m, 12)[11];

        // Together, 110,000 would pay 45,000 in one set of brackets; apart, they pay 39,000.
        var first = result.IncomeTaxOf();
        first.OwnIncome.Nominal.ShouldBe(80_000m);
        first.TaxOnOwnIncome.Nominal.ShouldBe(30_000m);
        first.Tax.Nominal.ShouldBe(30_000m);
        first.Settlement.ShouldBe(default(Amount));
        var partner = result.PartnerIncomeTaxOf();
        partner.OwnIncome.Nominal.ShouldBe(30_000m);
        partner.TaxableIncome.Nominal.ShouldBe(30_000m);
        partner.TaxOnOwnIncome.Nominal.ShouldBe(9_000m);
        partner.Tax.Nominal.ShouldBe(9_000m);
        partner.Settlement.ShouldBe(default(Amount));
        result.Taxes.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_partners_incomes_apply_in_their_own_years()
    {
        var options = Partners(PlanTaxes.Flat(0.4m), 50_000m, 0m) with
        {
            FiscalPartner = PlanTaxes.Of(PlanTaxes.Flat(0.4m)) with
            {
                Income = [new Income { FromYear = 2027, Amount = 30_000m }],
            },
        };

        var results = Calculate(options, 0m, 24);

        results[11].PartnerIncomeTaxOf().OwnIncome.ShouldBe(default(Amount));
        results[23].PartnerIncomeTaxOf().OwnIncome.Nominal.ShouldBe(30_000m);
        results[23].IncomeTaxOf().OwnIncome.Nominal.ShouldBe(50_000m);
    }

    [Fact]
    public void The_partners_income_follows_its_own_indexation()
    {
        var options = Partners(PlanTaxes.Flat(0.4m), 50_000m, 0m) with
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            FiscalPartner = PlanTaxes.Of(PlanTaxes.Flat(0.4m)) with
            {
                Income = [new Income { Amount = 30_000m, Indexation = Indexation.None }],
            },
        };

        var result = Calculate(options, 0m, 24)[23];

        result.PartnerIncomeTaxOf().OwnIncome.Nominal.ShouldBe(30_000m);
        result.IncomeTaxOf().OwnIncome.Nominal.ShouldBeApproximately(50_000m * Plans.YearOfOnePercentAMonth);
    }

    [Fact]
    public void From_the_partners_state_pension_year_the_partner_is_taxed_at_that_age()
    {
        var system = PlanTaxes.Flat(0.4m) with { IncomeTaxFromStatePensionAge = [PlanTaxes.FlatIncomeTax(0.2m)] };
        var options = Partners(system, 50_000m, 30_000m) with
        {
            FiscalPartner = PlanTaxes.Of(system, 30_000m) with { StatePensionYear = 2027 },
        };

        var results = Calculate(options, 0m, 24);

        results[11].PartnerIncomeTaxOf().TaxOnOwnIncome.Nominal.ShouldBe(12_000m);
        results[23].PartnerIncomeTaxOf().TaxOnOwnIncome.Nominal.ShouldBe(6_000m);
        results[23].IncomeTaxOf().TaxOnOwnIncome.Nominal.ShouldBe(20_000m);
    }

    [Fact]
    public void The_own_home_goes_to_the_partner_whose_income_tax_it_lowers_most()
    {
        var result = Calculate(
            Partners(Progressive(), 80_000m, 30_000m) with { Homes = [Plans.Home("Huis", 300_000m, Bank)] },
            12_000m,
            12)[11];

        // 12,000 of interest saves 50 % for the first and 30 % for the partner.
        var first = result.IncomeTaxOf();
        first.DeductibleInterest.Nominal.ShouldBe(12_000m);
        first.TaxableIncome.Nominal.ShouldBe(68_000m);
        first.Tax.Nominal.ShouldBe(24_000m);
        first.Settlement.Nominal.ShouldBe(-6_000m);
        var partner = result.PartnerIncomeTaxOf();
        partner.DeductibleInterest.ShouldBe(default(Amount));
        partner.Settlement.ShouldBe(default(Amount));
        result.Taxes.Nominal.ShouldBe(-6_000m);
    }

    [Fact]
    public void The_own_home_goes_to_the_partner_when_it_lowers_the_partners_income_tax_most()
    {
        var result = Calculate(
            Partners(Progressive(), 30_000m, 80_000m) with { Homes = [Plans.Home("Huis", 300_000m, Bank)] },
            12_000m,
            12)[11];

        var partner = result.PartnerIncomeTaxOf();
        partner.DeductibleInterest.Nominal.ShouldBe(12_000m);
        partner.TaxableIncome.Nominal.ShouldBe(68_000m);
        partner.Settlement.Nominal.ShouldBe(-6_000m);
        var first = result.IncomeTaxOf();
        first.DeductibleInterest.ShouldBe(default(Amount));
        first.ImputedRent.ShouldBe(default(Amount));
        first.TaxableIncome.Nominal.ShouldBe(30_000m);
        first.Settlement.ShouldBe(default(Amount));
        result.Taxes.Nominal.ShouldBe(-6_000m);
    }

    [Fact]
    public void When_the_own_home_lowers_the_tax_the_same_with_either_partner_it_goes_to_the_first()
    {
        // At a flat rate the interest saves 40 % with either partner, though the partner earns more.
        var result = Calculate(
            Partners(PlanTaxes.WithOwnHome(0.4m), 30_000m, 80_000m) with { Homes = [Plans.Home("Huis", 300_000m, Bank)] },
            12_000m,
            12)[11];

        result.IncomeTaxOf().DeductibleInterest.Nominal.ShouldBe(12_000m);
        result.IncomeTaxOf().Settlement.Nominal.ShouldBe(-4_800m);
        result.PartnerIncomeTaxOf().DeductibleInterest.ShouldBe(default(Amount));
    }

    [Fact]
    public void An_imputed_rent_above_the_interest_goes_to_the_partner_it_costs_least()
    {
        // A home without a mortgage only adds its imputed rent of 3,000: 50 % of it for the first, 30 % for the partner.
        var result = Calculate(
            Partners(Progressive(imputedRent: 0.01m), 80_000m, 30_000m) with { Homes = [Plans.Home("Huis", 300_000m)] },
            0m,
            12)[11];

        var partner = result.PartnerIncomeTaxOf();
        partner.ImputedRent.Nominal.ShouldBe(3_000m);
        partner.TaxableIncome.Nominal.ShouldBe(33_000m);
        partner.Settlement.Nominal.ShouldBe(900m);
        result.IncomeTaxOf().ImputedRent.ShouldBe(default(Amount));
        result.IncomeTaxOf().Settlement.ShouldBe(default(Amount));
        result.Taxes.Nominal.ShouldBe(900m);
    }

    [Fact]
    public void The_imputed_rent_and_the_interest_go_to_the_same_partner()
    {
        var result = Calculate(
            Partners(Progressive(imputedRent: 0.01m), 30_000m, 80_000m) with
            {
                Homes = [Plans.Home("Huis", 300_000m, Bank)],
            },
            12_000m,
            12)[11];

        // 3,000 of imputed rent and 12,000 of interest take 9,000 off the partner's income, at 50 %.
        var partner = result.PartnerIncomeTaxOf();
        partner.ImputedRent.Nominal.ShouldBe(3_000m);
        partner.DeductibleInterest.Nominal.ShouldBe(12_000m);
        partner.Settlement.Nominal.ShouldBe(-4_500m);
        result.IncomeTaxOf().ImputedRent.ShouldBe(default(Amount));
        result.IncomeTaxOf().DeductibleInterest.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_own_home_is_given_to_a_partner_again_every_year()
    {
        var options = Partners(Progressive(), 0m, 60_000m) with
        {
            Taxation = PlanTaxes.Of(Progressive()) with
            {
                Income =
                [
                    new Income { UntilYear = 2026, Amount = 80_000m },
                    new Income { FromYear = 2027, Amount = 20_000m },
                ],
            },
            Homes = [Plans.Home("Huis", 300_000m, Bank)],
        };

        var results = Calculate(options, 24_000m, 24);

        // In 2026 the interest saves the first 6,000 and the partner 5,600; in 2027 the first 3,600 and the partner 5,600.
        results[11].IncomeTaxOf().DeductibleInterest.Nominal.ShouldBe(12_000m);
        results[11].IncomeTaxOf().Settlement.Nominal.ShouldBe(-6_000m);
        results[11].PartnerIncomeTaxOf().DeductibleInterest.ShouldBe(default(Amount));
        results[23].IncomeTaxOf().DeductibleInterest.ShouldBe(default(Amount));
        results[23].PartnerIncomeTaxOf().DeductibleInterest.Nominal.ShouldBe(12_000m);
        results[23].PartnerIncomeTaxOf().Settlement.Nominal.ShouldBe(-5_600m);
    }

    [Fact]
    public void The_own_home_is_given_after_each_partners_pension_deductions()
    {
        var pension = Plans.Pension("Lijfrente", 0m, accumulationYears: 5, payoutYears: 5);
        var options = Partners(Progressive(), 60_000m, 55_000m) with
        {
            Accounts = [pension],
            Homes = [Plans.Home("Huis", 300_000m, Bank)],
            Allocation = [PlanTaxes.Contribute(pension, 10_000m)],
        };

        var result = Calculate(options, 30_000m, 12)[11];

        // Before its contribution the first would save 5,600 on the interest, more than the partner's 4,600; after it, the
        // first's income is down to 50,000 and the interest would save only 3,600.
        var first = result.IncomeTaxOf();
        first.DeductedContributions.Nominal.ShouldBe(10_000m);
        first.DeductibleInterest.ShouldBe(default(Amount));
        first.Settlement.Nominal.ShouldBe(-5_000m);
        var partner = result.PartnerIncomeTaxOf();
        partner.DeductibleInterest.Nominal.ShouldBe(12_000m);
        partner.TaxableIncome.Nominal.ShouldBe(43_000m);
        partner.Settlement.Nominal.ShouldBe(-4_600m);
        result.Taxes.Nominal.ShouldBe(-9_600m);
    }

    [Fact]
    public void A_home_that_is_not_the_own_home_plays_no_part_in_either_income_tax()
    {
        var home = Plans.Home("Pand", 300_000m, Bank) with { IsOwnHome = false };

        var result = Calculate(
            Partners(Progressive(imputedRent: 0.01m), 80_000m, 30_000m) with { Homes = [home] },
            12_000m,
            12)[11];

        result.IncomeTaxOf().Settlement.ShouldBe(default(Amount));
        result.PartnerIncomeTaxOf().Settlement.ShouldBe(default(Amount));
        result.PartnerIncomeTaxOf().ImputedRent.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_partners_income_tax_is_deflated_at_the_end_of_the_month()
    {
        var options = Partners(PlanTaxes.Flat(0.4m), 50_000m, 30_000m) with
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
        };

        var result = Calculate(options, 0m, 24)[23];

        var partner = result.PartnerIncomeTaxOf();
        partner.OwnIncome.Nominal.ShouldBeApproximately(30_000m * Plans.YearOfOnePercentAMonth);
        partner.TaxOnOwnIncome.Nominal.ShouldBeApproximately(12_000m * Plans.YearOfOnePercentAMonth);
        partner.OwnIncome.Real.ShouldBeApproximately(partner.OwnIncome.Nominal / result.PriceIndex);
        partner.TaxOnOwnIncome.Real.ShouldBeApproximately(partner.TaxOnOwnIncome.Nominal / result.PriceIndex);
    }

    [Fact]
    public void The_net_income_of_both_partners_comes_in_every_month()
    {
        var options = Partners(PlanTaxes.Flat(0.4m), 60_000m, 30_000m) with
        {
            CashFlow = new CashFlow { NetIncomeFromTaxation = true },
        };

        var results = Calculate(options, 0m, 12);

        // 36,000 and 18,000 after their taxes: 4,500 a month.
        results.ShouldAllBe(result => result.Income.Nominal == 4_500m);
        results[11].Cash.ClosingBalance.Nominal.ShouldBe(54_000m);
        results[11].Taxes.ShouldBe(default(Amount));
    }

    [Fact]
    public void Each_partners_net_income_is_after_the_tax_in_their_own_brackets()
    {
        var options = Partners(Progressive(), 80_000m, 40_000m) with
        {
            CashFlow = new CashFlow { NetIncomeFromTaxation = true },
        };

        // 50,000 and 28,000 after their taxes: 6,500 a month.
        Calculate(options, 0m, 1)[0].Income.Nominal.ShouldBe(6_500m);
    }

    [Fact]
    public void Without_net_income_the_partners_incomes_bring_nothing_into_cash()
    {
        var results = Calculate(Partners(PlanTaxes.Flat(0.4m), 60_000m, 30_000m), 0m, 12);

        results.ShouldAllBe(result => result.Income == default(Amount));
        results[11].Cash.ClosingBalance.ShouldBe(default(Amount));
    }

    /// <summary>
    /// A system of two brackets, 30 % up to 50,000 and 50 % above, with own-home rules: an imputed rent of one rate and no
    /// maximum deduction rate.
    /// </summary>
    private static TaxSystem Progressive(decimal imputedRent = 0m) => new()
    {
        IncomeTax = [new IncomeTax { Brackets = [new(0m, 0.3m), new(50_000m, 0.5m)] }],
        OwnHome = [new OwnHomeTax { ImputedRent = Brackets.Flat(imputedRent) }],
    };

    /// <summary>A plan taxed under a system from 2026 for two fiscal partners, each with an income in every year.</summary>
    private static PlanOptions Partners(TaxSystem system, decimal income, decimal partnerIncome) => new()
    {
        Taxation = PlanTaxes.Of(system, income),
        FiscalPartner = PlanTaxes.Of(system, partnerIncome),
    };

    private static IReadOnlyList<PlanPeriodResult> Calculate(PlanOptions options, decimal startingAmount, int months) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
