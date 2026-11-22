namespace InterestEngine.Plan.Tests;

// With a fiscal partner, each pension is one partner's: the first's (the person of PlanOptions.Taxation) unless it is held by
// the partner. Its contributions are deducted, up to that partner's own deduction limit, and its payouts taxed, in that
// partner's income tax; the money still comes from and goes to the household's cash. A flat 40 % keeps the hand-checked
// values round; the first earns 50,000 and the partner 30,000.
public class PlanPartnerPensionTests
{
    private static readonly PensionAccount FirstPension =
        Plans.Pension("Lijfrente", 0m, accumulationYears: 5, payoutYears: 5);

    private static readonly PensionAccount PartnerPension =
        Plans.Pension("Lijfrente partner", 0m, accumulationYears: 5, payoutYears: 5).ForPartner();

    private static readonly PensionAccount PartnerOther =
        Plans.Pension("Lijfrenteverzekering partner", 0m, accumulationYears: 5, payoutYears: 5).ForPartner();

    /// <summary>A deduction limit of a tenth of last year's income: 5,000 for the first and 3,000 for the partner.</summary>
    private static readonly TaxSystem TenthOfIncome =
        PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = context => 0.1m * context.PreviousYearIncome };

    private static readonly TaxSystem LimitOf4000 = PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = _ => 4_000m };

    [Fact]
    public void A_pension_is_the_first_taxpayers_unless_set() => FirstPension.HeldByPartner.ShouldBeFalse();

    [Fact]
    public void A_contribution_to_the_partners_pension_is_deducted_in_the_partners_income_tax()
    {
        var result = Calculate(
            Partners(PlanTaxes.Flat(0.4m)) with
            {
                Accounts = [PartnerPension],
                Allocation = [PlanTaxes.Contribute(PartnerPension, 5_000m)],
            },
            10_000m,
            12)[11];

        var partner = result.PartnerIncomeTaxOf();
        partner.DeductedContributions.Nominal.ShouldBe(5_000m);
        partner.TaxableIncome.Nominal.ShouldBe(25_000m);
        partner.Settlement.Nominal.ShouldBe(-2_000m);
        result.IncomeTaxOf().DeductedContributions.ShouldBe(default(Amount));
        result.IncomeTaxOf().Settlement.ShouldBe(default(Amount));
        result.Taxes.Nominal.ShouldBe(-2_000m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(7_000m);
    }

    [Fact]
    public void A_contribution_to_the_first_taxpayers_pension_stays_in_the_first_taxpayers_income_tax()
    {
        var result = Calculate(
            Partners(PlanTaxes.Flat(0.4m)) with
            {
                Accounts = [FirstPension],
                Allocation = [PlanTaxes.Contribute(FirstPension, 5_000m)],
            },
            10_000m,
            12)[11];

        result.IncomeTaxOf().DeductedContributions.Nominal.ShouldBe(5_000m);
        result.IncomeTaxOf().Settlement.Nominal.ShouldBe(-2_000m);
        result.PartnerIncomeTaxOf().DeductedContributions.ShouldBe(default(Amount));
        result.PartnerIncomeTaxOf().Settlement.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_partners_pension_is_deducted_up_to_the_partners_own_limit()
    {
        var result = Calculate(
            Partners(TenthOfIncome) with
            {
                Accounts = [PartnerPension],
                Allocation = [PlanTaxes.Contribute(PartnerPension, 5_000m)],
            },
            10_000m,
            12)[11];

        // The first's unused room of 5,000 doesn't pass to the partner.
        result.PartnerIncomeTaxOf().DeductedContributions.Nominal.ShouldBe(3_000m);
        result.PartnerIncomeTaxOf().Settlement.Nominal.ShouldBe(-1_200m);
        result.IncomeTaxOf().DeductedContributions.ShouldBe(default(Amount));
    }

    [Fact]
    public void Each_partner_has_a_deduction_limit_of_their_own()
    {
        var result = Calculate(
            Partners(LimitOf4000) with
            {
                Accounts = [FirstPension, PartnerPension],
                Allocation =
                [
                    PlanTaxes.Contribute(FirstPension, 4_000m),
                    PlanTaxes.Contribute(PartnerPension, 4_000m),
                ],
            },
            10_000m,
            12)[11];

        result.IncomeTaxOf().DeductedContributions.Nominal.ShouldBe(4_000m);
        result.PartnerIncomeTaxOf().DeductedContributions.Nominal.ShouldBe(4_000m);
        result.Taxes.Nominal.ShouldBe(-3_200m);
    }

    [Fact]
    public void The_pensions_of_one_partner_share_that_partners_limit()
    {
        var result = Calculate(
            Partners(LimitOf4000) with
            {
                Accounts = [PartnerPension, PartnerOther],
                Allocation =
                [
                    PlanTaxes.Contribute(PartnerPension, 3_000m),
                    PlanTaxes.Contribute(PartnerOther, 3_000m),
                ],
            },
            10_000m,
            12)[11];

        result.PartnerIncomeTaxOf().DeductedContributions.Nominal.ShouldBe(4_000m);
        result.PartnerIncomeTaxOf().Settlement.Nominal.ShouldBe(-1_600m);
    }

    [Fact]
    public void Without_an_amount_a_contribution_fills_the_limit_of_the_partner_who_holds_the_pension()
    {
        var results = Calculate(
            Partners(TenthOfIncome) with
            {
                Accounts = [PartnerPension],
                Allocation = [PlanTaxes.MaxOut(PartnerPension)],
            },
            10_000m,
            12);

        results[0].Accounts[PartnerPension].Deposits.Nominal.ShouldBe(3_000m);
        results[11].PartnerIncomeTaxOf().DeductedContributions.Nominal.ShouldBe(3_000m);
    }

    [Fact]
    public void Contributions_without_an_amount_fill_both_partners_limits_in_the_same_year()
    {
        var results = Calculate(
            Partners(TenthOfIncome) with
            {
                Accounts = [FirstPension, PartnerPension],
                Allocation = [PlanTaxes.MaxOut(FirstPension), PlanTaxes.MaxOut(PartnerPension)],
            },
            10_000m,
            12);

        results[0].Accounts[FirstPension].Deposits.Nominal.ShouldBe(5_000m);
        results[0].Accounts[PartnerPension].Deposits.Nominal.ShouldBe(3_000m);
        results[11].IncomeTaxOf().DeductedContributions.Nominal.ShouldBe(5_000m);
        results[11].PartnerIncomeTaxOf().DeductedContributions.Nominal.ShouldBe(3_000m);
        results[11].Taxes.Nominal.ShouldBe(-3_200m);
    }

    [Fact]
    public void Without_an_amount_it_takes_what_the_holders_earlier_contributions_left()
    {
        var result = Calculate(
            Partners(LimitOf4000) with
            {
                Accounts = [FirstPension, PartnerPension, PartnerOther],
                Allocation =
                [
                    PlanTaxes.Contribute(FirstPension, 3_000m),
                    PlanTaxes.Contribute(PartnerPension, 1_500m),
                    PlanTaxes.MaxOut(PartnerOther),
                ],
            },
            10_000m,
            1)[0];

        // The first's contribution takes nothing of the partner's limit.
        result.Accounts[PartnerOther].Deposits.Nominal.ShouldBe(2_500m);
    }

    [Fact]
    public void A_payout_of_the_partners_pension_is_taxed_in_the_partners_income_tax()
    {
        var paying = Plans.Pension("Lijfrente partner", 0m, accumulationYears: 0, payoutYears: 1, startingBalance: 10_000m)
            .ForPartner();

        var result = Calculate(Partners(PlanTaxes.Flat(0.4m)) with { Accounts = [paying] }, 0m, 12)[11];

        var partner = result.PartnerIncomeTaxOf();
        partner.TaxablePayouts.Nominal.ShouldBe(10_000m);
        partner.Tax.Nominal.ShouldBe(16_000m);
        partner.Settlement.Nominal.ShouldBe(4_000m);
        result.IncomeTaxOf().TaxablePayouts.ShouldBe(default(Amount));
        result.IncomeTaxOf().Settlement.ShouldBe(default(Amount));
        result.Taxes.Nominal.ShouldBe(4_000m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(6_000m);
    }

    [Fact]
    public void The_partners_payouts_are_taxed_at_the_partners_state_pension_age()
    {
        var system = PlanTaxes.Flat(0.4m) with { IncomeTaxFromStatePensionAge = [PlanTaxes.FlatIncomeTax(0.2m)] };
        var paying = Plans.Pension("Lijfrente partner", 0m, accumulationYears: 0, payoutYears: 1, startingBalance: 10_000m)
            .ForPartner();
        var options = new PlanOptions
        {
            Taxation = PlanTaxes.Of(system),
            FiscalPartner = PlanTaxes.Of(system, 10_000m) with { StatePensionYear = 2026 },
            Accounts = [paying],
        };

        var result = Calculate(options, 0m, 12)[11];

        result.PartnerIncomeTaxOf().TaxOnOwnIncome.Nominal.ShouldBe(2_000m);
        result.PartnerIncomeTaxOf().Settlement.Nominal.ShouldBe(2_000m);
        result.IncomeTaxOf().TaxOnOwnIncome.Nominal.ShouldBe(20_000m);
    }

    [Fact]
    public void What_the_partners_limit_did_not_deduct_comes_back_tax_free_with_the_partners_payout()
    {
        var pension = Plans.Pension("Lijfrente partner", 0m, accumulationYears: 1, payoutYears: 1).ForPartner();
        var system = PlanTaxes.Flat(0.4m) with { PensionDeductionLimit = _ => 3_000m };

        var results = Calculate(
            Partners(system) with { Accounts = [pension], Allocation = [PlanTaxes.Contribute(pension, 5_000m)] },
            5_000m,
            24);

        // 2,000 of the 5,000 wasn't deducted, so it comes back tax-free with the payout of 5,000.
        results[11].PartnerIncomeTaxOf().DeductedContributions.Nominal.ShouldBe(3_000m);
        results[23].PartnerIncomeTaxOf().TaxablePayouts.Nominal.ShouldBe(3_000m);
        results[23].PartnerIncomeTaxOf().Settlement.Nominal.ShouldBe(1_200m);
        results[23].IncomeTaxOf().TaxablePayouts.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_partners_pension_runs_untaxed_like_every_pension_of_a_plan()
    {
        var result = Calculate(
            Partners(PlanTaxes.Flat(0.4m)) with
            {
                Accounts = [PartnerPension],
                Allocation = [PlanTaxes.Contribute(PartnerPension, 5_000m)],
            },
            10_000m,
            12)[11];

        result.Of(PartnerPension).ShouldNotBeNull().TaxRefund.ShouldBe(default(Amount));
        result.Accounts[PartnerPension].ClosingBalance.Nominal.ShouldBe(5_000m);
    }

    /// <summary>A plan taxed under a system from 2026 for two fiscal partners: the first earns 50,000, the partner 30,000.</summary>
    private static PlanOptions Partners(TaxSystem system) => new()
    {
        Taxation = PlanTaxes.Of(system, 50_000m),
        FiscalPartner = PlanTaxes.Of(system, 30_000m),
    };

    private static IReadOnlyList<PlanPeriodResult> Calculate(PlanOptions options, decimal startingAmount, int months) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
