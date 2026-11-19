namespace InterestEngine.Pension.Tests;

// Without accumulation years the starting amount is the pot at the pension date and the payouts start in the first
// year. Every payout year ends with a payout: an annuity over the payout years left, recalculated from what the pot
// holds.
public class PayoutTests
{
    public static TheoryData<decimal, decimal, int> Annuities => Grid.Of(
        [100_000m, 312_345.67m],
        [0m, 0.03m, 0.06m, -0.02m],
        [1, 5, 25]);

    [Theory]
    [MemberData(nameof(Annuities))]
    public void Every_payout_is_the_annuity_of_the_pot_at_the_pension_date(decimal pot, decimal rate, int years)
    {
        var payout = Oracle.AnnuityPayment(pot, rate, years);

        var results = Pensions.Calculator(rate, accumulationYears: 0, payoutYears: years).CalculatePeriods(pot, years);

        foreach (var result in results)
        {
            result.Payout.Nominal.ShouldBeApproximately(payout);
        }
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void The_pot_is_what_the_payouts_still_to_come_are_worth(decimal pot, decimal rate, int years)
    {
        var results = Pensions.Calculator(rate, accumulationYears: 0, payoutYears: years).CalculatePeriods(pot, years);

        for (var year = 1; year <= years; year++)
        {
            results[year - 1].ClosingBalance.Nominal.ShouldBeApproximately(
                PensionOracle.PotAfterPayouts(pot, rate, years, year),
                pot);
        }
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void The_payouts_add_up_to_the_pot_and_its_return(decimal pot, decimal rate, int years)
    {
        var payouts = years * Oracle.AnnuityPayment(pot, rate, years);

        var result = Pensions.Calculator(rate, accumulationYears: 0, payoutYears: years).CalculateFinal(pot, years);

        var scale = pot + payouts;
        result.TotalPayouts.Nominal.ShouldBeApproximately(payouts, scale);
        result.TotalInterest.Nominal.ShouldBeApproximately(payouts - pot, scale);
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void The_pot_is_empty_after_the_last_payout(decimal pot, decimal rate, int years) =>
        Pensions.Calculator(rate, accumulationYears: 0, payoutYears: years).CalculateFinal(pot, years)
            .ClosingBalance.Nominal.ShouldBe(0m);

    [Fact]
    public void A_payout_comes_after_the_return_of_its_year()
    {
        var result = Pensions.Calculator(0.1m, accumulationYears: 0, payoutYears: 10).CalculateFinal(10_000m, 1);

        result.Interest.Nominal.ShouldBe(1_000m);
        result.Adjustment.Nominal.ShouldBe(-result.Payout.Nominal);
        result.ClosingBalance.Nominal.ShouldBe(11_000m - result.Payout.Nominal);
    }

    [Fact]
    public void Payouts_start_the_year_after_the_accumulation_years()
    {
        // The pot holds 231 at the pension date, which pays out 133.1 at the end of both payout years at 10 %.
        var results = Pensions.Calculator(0.1m, accumulationYears: 2, payoutYears: 2, contribution: 100m)
            .CalculatePeriods(0m, 4);

        results[0].Payout.Nominal.ShouldBe(0m);
        results[1].Payout.Nominal.ShouldBe(0m);
        results[1].ClosingBalance.Nominal.ShouldBe(231m);
        results[2].Payout.Nominal.ShouldBeApproximately(133.1m);
        results[3].Payout.Nominal.ShouldBeApproximately(133.1m);
        results[2].ClosingBalance.Nominal.ShouldBeApproximately(121m, 231m);
        results[3].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Without_a_return_the_payouts_spread_the_pot_over_the_payout_years()
    {
        var results = Pensions.Calculator(0m, accumulationYears: 0, payoutYears: 4).CalculatePeriods(1_200m, 4);

        results.Select(r => r.Payout.Nominal).ShouldAllBe(payout => payout == 300m);
        results.Select(r => r.Interest.Nominal).ShouldAllBe(interest => interest == 0m);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([900m, 600m, 300m, 0m]);
    }

    [Fact]
    public void A_negative_return_lowers_the_payouts_but_still_empties_the_pot()
    {
        // At -50 % a pot of 600 halves to 300 and pays out 100; the 200 left halves to the last payout of 100.
        var results = Pensions.Calculator(-0.5m, accumulationYears: 0, payoutYears: 2).CalculatePeriods(600m, 2);

        results[0].Payout.Nominal.ShouldBeApproximately(100m);
        results[1].Payout.Nominal.ShouldBeApproximately(100m);
        results[0].ClosingBalance.Nominal.ShouldBeApproximately(200m, 600m);
        results[1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Years_after_the_payout_years_pay_out_nothing()
    {
        var results = Pensions.Calculator(0.1m, accumulationYears: 1, payoutYears: 2, contribution: 1_000m)
            .CalculatePeriods(0m, 6);

        foreach (var result in results.Skip(3))
        {
            result.Contribution.ShouldBe(new Amount(0m, 0m));
            result.Payout.ShouldBe(new Amount(0m, 0m));
            result.Interest.ShouldBe(new Amount(0m, 0m));
            result.ClosingBalance.ShouldBe(new Amount(0m, 0m));
        }

        results[^1].TotalPayouts.ShouldBe(results[2].TotalPayouts);
    }

    [Fact]
    public void A_deposit_after_the_payout_years_is_paid_out_in_the_same_year()
    {
        var simulation = Pensions.Calculator(0.1m, accumulationYears: 0, payoutYears: 1).StartSimulation(1_000m);
        simulation.Run(1);

        simulation.Adjust(500m);
        var result = simulation.Next();

        result.Interest.Nominal.ShouldBe(50m);
        result.Payout.Nominal.ShouldBe(550m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Withdrawing_more_than_the_pot_holds_leaves_it_below_zero_without_payouts()
    {
        // At 0 % the pot below zero stays where it is, and a payout is never negative.
        var simulation = Pensions.Calculator(0m, accumulationYears: 0, payoutYears: 3).StartSimulation(1_000m);

        simulation.Adjust(-1_500m);
        var results = simulation.Run(4);

        results.Select(r => r.Payout.Nominal).ShouldAllBe(payout => payout == 0m);
        results.Select(r => r.ClosingBalance.Nominal).ShouldAllBe(pot => pot == -500m);
    }
}
