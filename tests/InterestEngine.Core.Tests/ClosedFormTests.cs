namespace InterestEngine.Core.Tests;

// Generated runs checked against closed-form formulas that don't go period by period.
public class ClosedFormTests
{
    public static TheoryData<decimal, decimal, int> Growth => Grid.Of(
        [0m, 1m, 1_000m, 12_345.67m, -2_500m],
        [0m, 0.001m, 0.0125m, 0.05m, 0.25m, -0.03m],
        [1, 2, 12, 30, 120]);

    public static TheoryData<decimal, decimal, decimal, int> Deposits => Grid.Of(
        [0m, 1_000m],
        [100m, -25m],
        [0m, 0.004m, 0.05m],
        [1, 12, 60]);

    public static TheoryData<decimal, decimal, int> RealGrowth => Grid.Of(
        [0m, 0.03m, 0.08m],
        [-0.01m, 0.02m, 0.1m],
        [1, 10, 50]);

    public static TheoryData<decimal, decimal, int> Loans => Grid.Of(
        [1_000m, 250_000m],
        [0m, 0.001m, 0.00375m, 0.05m],
        [1, 12, 30, 360]);

    public static TheoryData<decimal, decimal, int> LinearLoans => Grid.Of(
        [1_000m, 250_000m],
        [0.003m, 0.05m],
        [12, 360]);

    [Theory]
    [MemberData(nameof(Growth))]
    public void A_starting_amount_grows_with_compound_interest(decimal amount, decimal rate, int periods)
    {
        var result = Engines.Standard(rate).CalculateFinal(amount, periods);

        var expected = Oracle.Compound(amount, rate, periods);
        result.ClosingBalance.Nominal.ShouldBeApproximately(expected);
        result.TotalInterest.Nominal.ShouldBeApproximately(expected - amount, scale: expected);
    }

    [Theory]
    [MemberData(nameof(Deposits))]
    public void Deposits_at_the_start_of_every_period_grow_like_an_annuity_due(
        decimal amount,
        decimal deposit,
        decimal rate,
        int periods)
    {
        var inputs = Enumerable.Repeat(new PeriodInput { AdjustmentAtStart = deposit }, periods).ToArray();

        var result = Engines.Standard(rate).CalculateFinal(amount, inputs);

        AssertDepositsGrew(result, amount, deposit, periods, Oracle.Compound(amount, rate, periods),
            Oracle.DepositsAtStart(deposit, rate, periods));
    }

    [Theory]
    [MemberData(nameof(Deposits))]
    public void Deposits_at_the_end_of_every_period_grow_like_an_ordinary_annuity(
        decimal amount,
        decimal deposit,
        decimal rate,
        int periods)
    {
        var inputs = Enumerable.Repeat(new PeriodInput { AdjustmentAtEnd = deposit }, periods).ToArray();

        var result = Engines.Standard(rate).CalculateFinal(amount, inputs);

        AssertDepositsGrew(result, amount, deposit, periods, Oracle.Compound(amount, rate, periods),
            Oracle.DepositsAtEnd(deposit, rate, periods));
    }

    [Theory]
    [MemberData(nameof(Deposits))]
    public void Deposits_made_with_Adjust_before_every_period_grow_like_an_annuity_due(
        decimal amount,
        decimal deposit,
        decimal rate,
        int periods)
    {
        var simulation = Engines.Standard(rate).StartSimulation(amount);

        for (var period = 0; period < periods; period++)
        {
            simulation.Adjust(deposit);
            simulation.Next();
        }

        AssertDepositsGrew(simulation.Results[^1], amount, deposit, periods, Oracle.Compound(amount, rate, periods),
            Oracle.DepositsAtStart(deposit, rate, periods));
    }

    [Theory]
    [MemberData(nameof(RealGrowth))]
    public void Real_values_are_deflated_by_compound_inflation(decimal rate, decimal inflation, int periods)
    {
        var result = Engines.Standard(rate, inflation).CalculateFinal(1_000m, periods);

        var priceIndex = Oracle.PriceIndex(inflation, periods);
        result.PriceIndex.ShouldBeApproximately(priceIndex);
        result.ClosingBalance.Real.ShouldBeApproximately(Oracle.Compound(1_000m, rate, periods) / priceIndex);
    }

    [Theory]
    [MemberData(nameof(RealGrowth))]
    public void Real_values_grow_with_the_real_interest_rate(decimal rate, decimal inflation, int periods)
    {
        var result = Engines.Standard(rate, inflation).CalculateFinal(1_000m, periods);

        var realRate = Oracle.FisherRate(rate, inflation);
        result.RealInterestRate.ShouldBe(realRate);
        result.ClosingBalance.Real.ShouldBeApproximately(Oracle.Compound(1_000m, realRate, periods));
    }

    [Theory]
    [MemberData(nameof(Loans))]
    public void An_annuity_loan_paid_at_the_end_of_every_period_ends_at_zero(
        decimal principal,
        decimal rate,
        int periods)
    {
        var payment = Oracle.AnnuityPayment(principal, rate, periods);
        var inputs = Enumerable.Repeat(new PeriodInput { AdjustmentAtEnd = -payment }, periods).ToArray();

        var result = Engines.Standard(rate).CalculateFinal(principal, inputs);

        result.ClosingBalance.Nominal.ShouldBe(0m, 1e-12m);
        result.TotalAdjustments.Nominal.ShouldBe(-payment * periods, 1e-12m);
        result.TotalInterest.Nominal.ShouldBe(payment * periods - principal, 1e-10m);
    }

    [Theory]
    [MemberData(nameof(LinearLoans))]
    public void A_linear_loan_paid_step_by_step_ends_at_zero(decimal principal, decimal rate, int periods)
    {
        var repayment = principal / periods;
        var simulation = Engines.Standard(rate).StartSimulation(principal);

        for (var period = 1; period <= periods; period++)
        {
            var balance = period == 1 ? principal : simulation.Results[^1].ClosingBalance.Nominal;

            var result = simulation.Next(new PeriodInput { AdjustmentAtEnd = -(balance * rate + repayment) });

            result.ClosingBalance.Nominal.ShouldBe(principal - period * repayment, 1e-12m);
        }
    }

    private static void AssertDepositsGrew(
        PeriodResult result,
        decimal amount,
        decimal deposit,
        int periods,
        decimal growth,
        decimal deposits)
    {
        var scale = Math.Abs(growth) + Math.Abs(deposits);
        result.ClosingBalance.Nominal.ShouldBeApproximately(growth + deposits, scale);
        result.TotalAdjustments.Nominal.ShouldBe(deposit * periods);
        result.TotalInterest.Nominal.ShouldBeApproximately(growth + deposits - amount - deposit * periods, scale);
    }
}
