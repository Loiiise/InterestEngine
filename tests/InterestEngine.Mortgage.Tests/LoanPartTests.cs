namespace InterestEngine.Mortgage.Tests;

// Most tests borrow 350,000: a main annuity part of 250,000 at 4.8 % and an interest-only part of 100,000 at 3.6 %,
// both fixed again at 6 % later on. 3.6 % and 6 % a year are exactly 0.3 % and 0.5 % a month.
public class LoanPartTests
{
    [Fact]
    public void The_main_part_takes_what_the_additional_parts_leave_of_the_amount_borrowed()
    {
        var result = Mortgage().CalculateFinal(350_000m, 1);

        result.Parts.Count.ShouldBe(2);
        result.Parts[0].OpeningBalance.ShouldBe(new Amount(250_000m, 250_000m));
        result.Parts[1].OpeningBalance.ShouldBe(new Amount(100_000m, 100_000m));
        result.OpeningBalance.ShouldBe(new Amount(350_000m, 350_000m));
    }

    [Fact]
    public void The_additional_parts_follow_the_main_part_in_their_order()
    {
        var calculator = Mortgages.Calculator(
            MortgageRepaymentType.Annuity,
            0.04m,
            additionalParts:
            [
                Mortgages.Part(10_000m, MortgageRepaymentType.Linear, 0.05m),
                Mortgages.Part(20_000m, MortgageRepaymentType.InterestOnly, 0.06m),
                Mortgages.Part(30_000m, MortgageRepaymentType.Annuity, 0.07m),
            ]);

        calculator.CalculateFinal(100_000m, 1).Parts.Select(p => p.OpeningBalance.Nominal)
            .ShouldBe([40_000m, 10_000m, 20_000m, 30_000m]);
    }

    [Fact]
    public void A_mortgage_of_one_part_has_the_figures_of_that_part()
    {
        var results = Mortgages.Calculator(
                MortgageRepaymentType.Annuity,
                0.048m,
                termInMonths: 24,
                fixedRatePeriodInMonths: 12,
                followUpAnnualInterestRate: 0.06m,
                annualInflationRate: 0.02m)
            .CalculatePeriods(100_000m, 24);

        foreach (var result in results)
        {
            var part = result.Parts.ShouldHaveSingleItem();
            result.InterestRate.ShouldBe(part.InterestRate);
            result.InflationRate.ShouldBe(part.InflationRate);
            result.RealInterestRate.ShouldBe(part.RealInterestRate);
            result.PriceIndex.ShouldBe(part.PriceIndex);
            result.OpeningBalance.ShouldBe(part.OpeningBalance);
            result.Adjustment.ShouldBe(part.Adjustment);
            result.Interest.ShouldBe(part.Interest);
            result.ClosingBalance.ShouldBe(part.ClosingBalance);
            result.Payment.ShouldBe(part.Payment);
            result.Repayment.ShouldBe(part.Repayment);
            result.TotalAdjustments.ShouldBe(part.TotalAdjustments);
            result.TotalInterest.ShouldBe(part.TotalInterest);
            result.TotalPayments.ShouldBe(part.TotalPayments);
            result.TotalRepayments.ShouldBe(part.TotalRepayments);
        }
    }

    [Fact]
    public void Each_part_runs_like_a_mortgage_of_its_own()
    {
        var mortgage = Mortgage().CalculatePeriods(350_000m, 360);
        var main = Mortgages.Calculator(
                MortgageRepaymentType.Annuity,
                0.048m,
                fixedRatePeriodInMonths: 120,
                followUpAnnualInterestRate: 0.06m,
                annualInflationRate: 0.02m)
            .CalculatePeriods(250_000m, 360);
        var additional = Mortgages.Calculator(
                MortgageRepaymentType.InterestOnly,
                0.036m,
                termInMonths: 240,
                fixedRatePeriodInMonths: 60,
                followUpAnnualInterestRate: 0.06m,
                annualInflationRate: 0.02m)
            .CalculatePeriods(100_000m, 360);

        for (var month = 0; month < 360; month++)
        {
            mortgage[month].Parts[0].ShouldBe(main[month].Parts[0]);
            mortgage[month].Parts[1].ShouldBe(additional[month].Parts[0]);
        }
    }

    [Fact]
    public void Every_amount_adds_up_over_the_parts()
    {
        foreach (var result in Mortgage().CalculatePeriods(350_000m, 360))
        {
            ShouldAddUp(result.OpeningBalance, result.Parts.Select(p => p.OpeningBalance));
            ShouldAddUp(result.Adjustment, result.Parts.Select(p => p.Adjustment));
            ShouldAddUp(result.Interest, result.Parts.Select(p => p.Interest));
            ShouldAddUp(result.ClosingBalance, result.Parts.Select(p => p.ClosingBalance));
            ShouldAddUp(result.Payment, result.Parts.Select(p => p.Payment));
            ShouldAddUp(result.Repayment, result.Parts.Select(p => p.Repayment));
            ShouldAddUp(result.TotalAdjustments, result.Parts.Select(p => p.TotalAdjustments));
            ShouldAddUp(result.TotalInterest, result.Parts.Select(p => p.TotalInterest));
            ShouldAddUp(result.TotalPayments, result.Parts.Select(p => p.TotalPayments));
            ShouldAddUp(result.TotalRepayments, result.Parts.Select(p => p.TotalRepayments));
        }
    }

    [Fact]
    public void Every_part_shares_the_inflation()
    {
        foreach (var result in Mortgage().CalculatePeriods(350_000m, 360))
        {
            result.Parts.Select(p => p.InflationRate).ShouldAllBe(inflation => inflation == result.InflationRate);
            result.Parts.Select(p => p.PriceIndex).ShouldAllBe(priceIndex => priceIndex == result.PriceIndex);
        }
    }

    [Fact]
    public void The_interest_rate_is_the_average_of_the_parts_weighted_by_their_debt()
    {
        // 300,000 at 1 % a month and 100,000 at 2 %.
        var calculator = Mortgages.Calculator(
            MortgageRepaymentType.InterestOnly,
            0.12m,
            termInMonths: 12,
            additionalParts: [Mortgages.Part(100_000m, MortgageRepaymentType.InterestOnly, 0.24m, termInMonths: 12)]);

        var result = calculator.CalculateFinal(400_000m, 1);

        result.InterestRate.ShouldBe(0.0125m);
        result.Interest.Nominal.ShouldBe(5_000m);
    }

    [Fact]
    public void Once_a_part_is_repaid_the_interest_rate_is_that_of_the_parts_still_owing()
    {
        var calculator = Mortgages.Calculator(
            MortgageRepaymentType.Linear,
            0.12m,
            termInMonths: 24,
            additionalParts: [Mortgages.Part(100_000m, MortgageRepaymentType.Linear, 0.24m, termInMonths: 12)]);

        var results = calculator.CalculatePeriods(400_000m, 24);

        results.Take(12).Select(r => r.InterestRate).ShouldAllBe(rate => rate > 0.01m && rate < 0.02m);
        results.Skip(12).Select(r => r.InterestRate).ShouldAllBe(rate => rate == 0.01m);
    }

    [Fact]
    public void Once_nothing_is_owed_the_interest_rate_is_that_of_the_main_part()
    {
        var calculator = Mortgages.Calculator(
            MortgageRepaymentType.Linear,
            0.12m,
            termInMonths: 12,
            additionalParts: [Mortgages.Part(100_000m, MortgageRepaymentType.Linear, 0.24m, termInMonths: 12)]);

        var results = calculator.CalculatePeriods(400_000m, 15);

        results.Skip(12).Select(r => r.InterestRate).ShouldAllBe(rate => rate == 0.01m);
    }

    [Fact]
    public void Each_part_is_repaid_on_its_own_schedule()
    {
        var results = Mortgage().CalculatePeriods(350_000m, 360);

        results[238].Parts[1].ClosingBalance.Nominal.ShouldBe(100_000m);
        results[239].Parts[1].Payment.Nominal.ShouldBe(100_500m);
        results[239].Parts[1].Repayment.Nominal.ShouldBe(100_000m);
        results[239].Parts[1].ClosingBalance.Nominal.ShouldBe(0m);
        results.Skip(240).Select(r => r.Parts[1].Payment.Nominal).ShouldAllBe(payment => payment == 0m);
        results[358].Parts[0].ClosingBalance.Nominal.ShouldBeGreaterThan(0m);
        results[359].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Each_part_is_fixed_again_on_its_own_schedule_at_the_same_follow_up_rate()
    {
        // The main part is fixed for 2 months and the additional part for 3, and both at 2 % a month after that.
        var calculator = Mortgages.Calculator(
            MortgageRepaymentType.InterestOnly,
            0.12m,
            termInMonths: 12,
            fixedRatePeriodInMonths: 2,
            followUpAnnualInterestRate: 0.24m,
            additionalParts:
            [
                Mortgages.Part(1_000m, MortgageRepaymentType.InterestOnly, 0.36m, termInMonths: 12, fixedRatePeriodInMonths: 3),
            ]);

        var results = calculator.CalculatePeriods(2_000m, 5);

        results.Select(r => r.Parts[0].InterestRate).ShouldBe([0.01m, 0.01m, 0.02m, 0.02m, 0.02m]);
        results.Select(r => r.Parts[1].InterestRate).ShouldBe([0.03m, 0.03m, 0.03m, 0.02m, 0.02m]);
    }

    [Fact]
    public void A_main_part_of_nothing_owes_and_pays_nothing()
    {
        var calculator = Mortgages.Calculator(
            MortgageRepaymentType.Annuity,
            0.12m,
            termInMonths: 12,
            additionalParts: [Mortgages.Part(1_200m, MortgageRepaymentType.Linear, 0.24m, termInMonths: 12)]);

        foreach (var result in calculator.CalculatePeriods(1_200m, 12))
        {
            result.Parts[0].Payment.ShouldBe(new Amount(0m, 0m));
            result.Parts[0].ClosingBalance.ShouldBe(new Amount(0m, 0m));
            result.InterestRate.ShouldBe(0.02m);
            result.Payment.ShouldBe(result.Parts[1].Payment);
        }
    }

    [Fact]
    public void An_additional_part_without_a_term_runs_30_years()
    {
        var part = new MortgagePart { Principal = 360_000m, RepaymentType = MortgageRepaymentType.Linear, AnnualInterestRate = 0m };
        var calculator = new MortgageCalculator(
            Mortgages.Options(MortgageRepaymentType.Linear, 0m, termInMonths: 12) with { AdditionalParts = [part] });

        var results = calculator.CalculatePeriods(360_000m, 360);

        results[358].Parts[1].ClosingBalance.Nominal.ShouldBe(1_000m);
        results[359].Parts[1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    private static MortgageCalculator Mortgage() =>
        Mortgages.Calculator(
            MortgageRepaymentType.Annuity,
            0.048m,
            fixedRatePeriodInMonths: 120,
            followUpAnnualInterestRate: 0.06m,
            annualInflationRate: 0.02m,
            additionalParts:
            [
                Mortgages.Part(
                    100_000m,
                    MortgageRepaymentType.InterestOnly,
                    0.036m,
                    termInMonths: 240,
                    fixedRatePeriodInMonths: 60),
            ]);

    private static void ShouldAddUp(Amount total, IEnumerable<Amount> parts)
    {
        Amount[] amounts = [.. parts];
        total.Nominal.ShouldBeApproximately(
            amounts.Sum(amount => amount.Nominal),
            amounts.Sum(amount => Math.Abs(amount.Nominal)));
        total.Real.ShouldBeApproximately(
            amounts.Sum(amount => amount.Real),
            amounts.Sum(amount => Math.Abs(amount.Real)));
    }
}
