namespace InterestEngine.Pension.Tests;

// Generated runs under the Dutch rules from 2026: with and without accumulation years and a starting amount, with rising
// contributions, inflation, a pension accrual that limits the deduction, a state pension year in 2032, and an alternative
// of real estate, taxed on a deemed return until 2028 and on its realized gains after. A taxed pension stays consistent,
// and every scenario is taxed on its own.
public class TaxConsistencyTests
{
    private const int Years = 16;

    // The largest amounts of the runs stay below this, so it is the scale every comparison is made at.
    private const decimal Scale = 250_000m;

    public static TheoryData<int, int, decimal> Runs => Grid.Of<int, int, decimal>([0, 5], [1, 8], [0m, 50_000m]);

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(
        int accumulationYears,
        int payoutYears,
        decimal startingAmount)
    {
        var calculator = new PensionCalculator(Options(accumulationYears, payoutYears));

        calculator.CalculateFinal(startingAmount, Years)
            .ShouldBe(calculator.CalculatePeriods(startingAmount, Years)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(
        int accumulationYears,
        int payoutYears,
        decimal startingAmount)
    {
        var calculator = new PensionCalculator(Options(accumulationYears, payoutYears));
        var simulation = calculator.StartSimulation(startingAmount);

        for (var year = 0; year < Years; year++)
        {
            simulation.Next();
        }

        simulation.Results.ShouldBe(calculator.CalculatePeriods(startingAmount, Years));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_year_adds_up(int accumulationYears, int payoutYears, decimal startingAmount)
    {
        var results = new PensionCalculator(Options(accumulationYears, payoutYears)).CalculatePeriods(startingAmount, Years);

        PensionPeriodResult? previous = null;
        foreach (var result in results)
        {
            result.NetContribution.Nominal.ShouldBeApproximately(result.Contribution.Nominal - result.TaxRefund.Nominal, Scale);
            result.NetContribution.Real.ShouldBeApproximately(result.Contribution.Real - result.TaxRefund.Real, Scale);
            result.NetPayout.Nominal.ShouldBeApproximately(result.Payout.Nominal - result.PayoutTax.Nominal, Scale);
            result.NetPayout.Real.ShouldBeApproximately(result.Payout.Real - result.PayoutTax.Real, Scale);
            result.TotalTaxRefunds.Nominal.ShouldBeApproximately(
                (previous?.TotalTaxRefunds.Nominal ?? 0m) + result.TaxRefund.Nominal,
                Scale);
            result.TotalPayoutTax.Nominal.ShouldBeApproximately(
                (previous?.TotalPayoutTax.Nominal ?? 0m) + result.PayoutTax.Nominal,
                Scale);
            result.TotalNetPayouts.Nominal.ShouldBeApproximately(
                (previous?.TotalNetPayouts.Nominal ?? 0m) + result.NetPayout.Nominal,
                Scale);
            result.TotalNetPayouts.Real.ShouldBeApproximately(
                (previous?.TotalNetPayouts.Real ?? 0m) + result.NetPayout.Real,
                Scale);
            result.Advantage.Nominal.ShouldBeApproximately(
                result.TotalNetPayouts.Nominal - result.Alternative.TotalNetPayouts.Nominal,
                Scale);
            result.Advantage.Real.ShouldBeApproximately(
                result.TotalNetPayouts.Real - result.Alternative.TotalNetPayouts.Real,
                Scale);
            result.Alternative.Contribution.Nominal.ShouldBeApproximately(result.NetContribution.Nominal, Scale);
            result.Alternative.Contribution.Real.ShouldBeApproximately(result.NetContribution.Real, Scale);
            result.Alternative.TotalTax.Nominal.ShouldBeApproximately(
                (previous?.Alternative.TotalTax.Nominal ?? 0m) + result.Alternative.Tax.Nominal,
                Scale);
            result.Alternative.TotalNetPayouts.Nominal.ShouldBeApproximately(
                (previous?.Alternative.TotalNetPayouts.Nominal ?? 0m) + result.Alternative.NetPayout.Nominal,
                Scale);
            result.DeductedContribution.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.DeductedContribution.Nominal.ShouldBeLessThanOrEqualTo(result.Contribution.Nominal);
            result.TaxRefund.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.PayoutTax.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.Alternative.Tax.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            previous = result;
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_tax_figures_are_deflated_at_their_moment(int accumulationYears, int payoutYears, decimal startingAmount)
    {
        var results = new PensionCalculator(Options(accumulationYears, payoutYears)).CalculatePeriods(startingAmount, Years);

        // What comes with a contribution is counted at the start of the year; payouts and taxes at the end.
        PensionPeriodResult? previous = null;
        foreach (var result in results)
        {
            var atStart = previous?.PriceIndex ?? 1m;
            result.DeductedContribution.Real.ShouldBeApproximately(result.DeductedContribution.Nominal / atStart, Scale);
            result.TaxRefund.Real.ShouldBeApproximately(result.TaxRefund.Nominal / atStart, Scale);
            result.PayoutTax.Real.ShouldBeApproximately(result.PayoutTax.Nominal / result.PriceIndex, Scale);
            result.Alternative.Tax.Real.ShouldBeApproximately(result.Alternative.Tax.Nominal / result.PriceIndex, Scale);
            result.Alternative.NetPayout.Real.ShouldBeApproximately(
                result.Alternative.NetPayout.Nominal / result.PriceIndex,
                Scale);
            result.Alternative.DeferredTax.Real.ShouldBeApproximately(
                result.Alternative.DeferredTax.Nominal / result.PriceIndex,
                Scale);
            previous = result;
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_year_of_the_alternative_follows_from_the_previous_one(
        int accumulationYears,
        int payoutYears,
        decimal startingAmount)
    {
        var results = new PensionCalculator(Options(accumulationYears, payoutYears)).CalculatePeriods(startingAmount, Years);

        // A tax on what the alternative holds is paid from the pot, and a tax on its gains out of its payout.
        PotPeriodResult? previous = null;
        foreach (var alternative in results.Select(result => result.Alternative))
        {
            alternative.OpeningBalance.ShouldBe(previous?.ClosingBalance ?? new Amount(startingAmount, startingAmount));
            alternative.ClosingBalance.Nominal.ShouldBeApproximately(
                alternative.OpeningBalance.Nominal + alternative.Adjustment.Nominal + alternative.Interest.Nominal,
                Scale);
            alternative.Adjustment.Nominal.ShouldBeApproximately(
                alternative.Contribution.Nominal - alternative.NetPayout.Nominal - alternative.Tax.Nominal,
                Scale);
            alternative.TaxPosition.ShouldNotBeNull();
            previous = alternative;
        }
    }

    [Fact]
    public void A_scenario_is_taxed_like_a_calculator_with_its_rates()
    {
        var options = Options(accumulationYears: 5, payoutYears: 8);
        var scenarios = Pensions.Scenarios(options with
        {
            AnnualInterestRate = Rate.Range(0.02m, 0.08m),
            AnnualInflationRate = Rate.Range(0m, 0.04m),
        });

        // The minimum scenario has the lowest return and the highest inflation.
        var minimum = new PensionCalculator(options with
        {
            AnnualInterestRate = Rate.Fixed(0.02m),
            AnnualInflationRate = Rate.Fixed(0.04m),
        });

        scenarios.CalculatePeriods(50_000m, Years).Select(result => result.Minimum)
            .ShouldBe(minimum.CalculatePeriods(50_000m, Years));
    }

    /// <summary>
    /// A pension taxed under the Dutch rules of 2026, from that year, for an owner who earns €45,000 until 2031,
    /// builds up €1,000 of pension elsewhere every year, and has €20,000 from the state pension age in 2032. The
    /// alternative holds real estate.
    /// </summary>
    private static PensionOptions Options(int accumulationYears, int payoutYears) =>
        Pensions.Options(
            0.05m,
            accumulationYears,
            payoutYears,
            contribution: 6_000m,
            annualContributionIncrease: 0.02m,
            annualInflationRate: 0.02m) with
        {
            AlternativeAssetClass = AssetClass.RealEstate,
            Taxation = new Taxation
            {
                System = TaxSystemPresets.For(Country.Netherlands, 2026),
                StartYear = 2026,
                Income = [new Income { Amount = 45_000m, UntilYear = 2031 }, new Income { FromYear = 2032, Amount = 20_000m }],
                StatePensionYear = 2032,
                PensionAccrual = 1_000m,
            },
        };
}
