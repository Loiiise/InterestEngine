namespace InterestEngine.Pension.Tests;

// Every accumulation year, the contribution up to the deduction limit is deducted from the income, and what that saves
// in income tax is refunded. The pension pot takes the whole contribution and the alternative the contribution minus the
// refund. With one rate and no credits, the refund is that rate times the deducted contribution. Without a return, the
// pots hold just the contributions.
public class ContributionTaxTests
{
    [Fact]
    public void With_one_rate_the_refund_is_the_rate_times_the_contribution()
    {
        var result = new PensionCalculator(Options().TaxedWith(Taxes.Flat(0.4m))).CalculateFinal(0m, 1);

        result.DeductedContribution.Nominal.ShouldBe(2_400m);
        result.TaxRefund.Nominal.ShouldBe(960m);
        result.NetContribution.Nominal.ShouldBe(1_440m);
    }

    [Fact]
    public void The_pension_pot_takes_the_whole_contribution_and_the_alternative_the_net_one()
    {
        var results = new PensionCalculator(Options().TaxedWith(Taxes.Flat(0.4m))).CalculatePeriods(0m, 3);

        results.Select(result => result.Contribution.Nominal).ShouldBe([2_400m, 2_400m, 2_400m]);
        results.Select(result => result.Alternative.Contribution.Nominal).ShouldBe([1_440m, 1_440m, 1_440m]);
        results[^1].ClosingBalance.Nominal.ShouldBe(7_200m);
        results[^1].Alternative.ClosingBalance.Nominal.ShouldBe(4_320m);
        results[^1].Alternative.TotalContributions.Nominal.ShouldBe(4_320m);
        results[^1].TotalTaxRefunds.Nominal.ShouldBe(2_880m);
    }

    [Fact]
    public void Nothing_is_deducted_or_refunded_after_the_accumulation_years()
    {
        var results = new PensionCalculator(Options().TaxedWith(Taxes.Flat(0.4m))).CalculatePeriods(0m, 5);

        results.Skip(3).ShouldAllBe(result =>
            result.DeductedContribution == default(Amount) && result.TaxRefund == default(Amount));
    }

    [Fact]
    public void The_refund_follows_the_rates_the_deduction_takes_the_income_through()
    {
        // From €41,000 down to €39,000: €1,000 at 50 % and €1,000 at 30 %.
        var system = new TaxSystem { IncomeTax = [new IncomeTax { Brackets = [new(0m, 0.3m), new(40_000m, 0.5m)] }] };

        new PensionCalculator(Options(contribution: 2_000m).TaxedWith(system, income: 41_000m)).CalculateFinal(0m, 1)
            .TaxRefund.Nominal.ShouldBe(800m);
    }

    [Fact]
    public void The_refund_is_at_most_the_tax_on_the_income() =>
        new PensionCalculator(Options().TaxedWith(Taxes.Flat(0.4m), income: 1_000m)).CalculateFinal(0m, 1)
            .TaxRefund.Nominal.ShouldBe(400m);

    [Fact]
    public void Only_the_contribution_up_to_the_limit_is_deducted()
    {
        var system = Taxes.Flat(0.4m) with { PensionDeductionLimit = _ => 1_000m };

        var result = new PensionCalculator(Options().TaxedWith(system)).CalculateFinal(0m, 1);

        result.DeductedContribution.Nominal.ShouldBe(1_000m);
        result.TaxRefund.Nominal.ShouldBe(400m);
        result.NetContribution.Nominal.ShouldBe(2_000m);
    }

    [Fact]
    public void A_limit_above_the_contribution_deducts_all_of_it()
    {
        var system = Taxes.Flat(0.4m) with { PensionDeductionLimit = _ => 10_000m };

        new PensionCalculator(Options().TaxedWith(system)).CalculateFinal(0m, 1)
            .DeductedContribution.Nominal.ShouldBe(2_400m);
    }

    [Fact]
    public void A_negative_limit_deducts_nothing()
    {
        var system = Taxes.Flat(0.4m) with { PensionDeductionLimit = _ => -500m };

        var result = new PensionCalculator(Options().TaxedWith(system)).CalculateFinal(0m, 1);

        result.DeductedContribution.Nominal.ShouldBe(0m);
        result.TaxRefund.Nominal.ShouldBe(0m);
        result.NetContribution.Nominal.ShouldBe(2_400m);
    }

    [Fact]
    public void The_limit_follows_the_tax_amounts()
    {
        // A limit of €1,000 in money of the first year is €1,100 after 10 % inflation.
        var system = Taxes.Flat(0.4m) with { PensionDeductionLimit = _ => 1_000m };

        var results = new PensionCalculator(Options(annualInflationRate: 0.1m).TaxedWith(system)).CalculatePeriods(0m, 2);

        results[0].DeductedContribution.Nominal.ShouldBe(1_000m);
        results[1].DeductedContribution.Nominal.ShouldBe(1_100m);
        results[1].TaxRefund.Nominal.ShouldBe(440m);
    }

    [Fact]
    public void The_limit_is_asked_with_the_calendar_year_the_incomes_and_the_pension_accrual()
    {
        var contexts = new List<DeductionLimitContext>();
        var system = Taxes.Flat(0.4m) with
        {
            PensionDeductionLimit = context =>
            {
                contexts.Add(context);
                return 1_000m;
            },
        };
        var options = Options().TaxedWith(system).WithTaxation(taxation => taxation with
        {
            Income = [new Income { Amount = 20_000m, UntilYear = 2026 }, new Income { FromYear = 2027, Amount = 30_000m }],
            PensionAccrual = 500m,
        });

        new PensionCalculator(options).CalculatePeriods(0m, 3);

        // The first year has no year before it, so last year's income is this year's.
        contexts.ShouldBe(
        [
            new DeductionLimitContext(2026, 20_000m, 20_000m, 500m),
            new DeductionLimitContext(2027, 30_000m, 20_000m, 500m),
            new DeductionLimitContext(2028, 30_000m, 30_000m, 500m),
        ]);
    }

    [Fact]
    public void The_limit_is_given_the_incomes_in_money_of_the_first_year()
    {
        // After 10 % inflation an income of €22,000 is €20,000 in money of the first year, and last year's €20,000 is
        // €18,181.82 against this year's tax amounts.
        var contexts = new List<DeductionLimitContext>();
        var system = Taxes.Flat(0.4m) with
        {
            PensionDeductionLimit = context =>
            {
                contexts.Add(context);
                return 1_000m;
            },
        };

        new PensionCalculator(Options(annualInflationRate: 0.1m).TaxedWith(system, income: 20_000m)).CalculatePeriods(0m, 2);

        contexts[1].Income.ShouldBeApproximately(20_000m);
        contexts[1].PreviousYearIncome.ShouldBeApproximately(20_000m / 1.1m);
    }

    [Fact]
    public void A_limit_on_last_years_income_follows_that_income()
    {
        // 10 % of last year's income, which rises with 10 % inflation: €2,000 in the first year, which takes its own
        // income, €2,000 in the second and €2,200 in the third.
        var system = Taxes.Flat(0.4m) with { PensionDeductionLimit = context => 0.1m * context.PreviousYearIncome };

        var results = new PensionCalculator(
                Options(contribution: 5_000m, annualInflationRate: 0.1m).TaxedWith(system, income: 20_000m))
            .CalculatePeriods(0m, 3);

        results[0].DeductedContribution.Nominal.ShouldBe(2_000m);
        results[1].DeductedContribution.Nominal.ShouldBeApproximately(2_000m);
        results[2].DeductedContribution.Nominal.ShouldBeApproximately(2_200m);
    }

    /// <summary>Three accumulation years of a level contribution and two payout years, without a return.</summary>
    private static PensionOptions Options(decimal contribution = 2_400m, decimal? annualInflationRate = null) =>
        Pensions.Options(
            0m,
            accumulationYears: 3,
            payoutYears: 2,
            contribution: contribution,
            annualInflationRate: annualInflationRate);
}
