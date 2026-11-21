namespace InterestEngine.Mortgage.Tests;

// Generated runs: every repayment type, with and without fixed-rate periods and an additional part, with inflation, and
// for longer than the term.
public class ConsistencyTests
{
    private const decimal Borrowed = 250_000m;
    private const int Months = 120;

    public static TheoryData<MortgageRepaymentType, int?, bool> Runs => Grid.Of<MortgageRepaymentType, int?, bool>(
        Enum.GetValues<MortgageRepaymentType>(),
        [null, 12],
        [false, true]);

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(
        MortgageRepaymentType repaymentType,
        int? fixedRatePeriod,
        bool withAdditionalPart)
    {
        var calculator = Calculator(repaymentType, fixedRatePeriod, withAdditionalPart);

        calculator.CalculateFinal(Borrowed, Months).ShouldBe(calculator.CalculatePeriods(Borrowed, Months)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(
        MortgageRepaymentType repaymentType,
        int? fixedRatePeriod,
        bool withAdditionalPart)
    {
        var calculator = Calculator(repaymentType, fixedRatePeriod, withAdditionalPart);
        var simulation = calculator.StartSimulation(Borrowed);

        for (var month = 0; month < Months; month++)
        {
            simulation.Next();
        }

        simulation.PeriodsCompleted.ShouldBe(Months);
        simulation.Results.ShouldBe(calculator.CalculatePeriods(Borrowed, Months));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_month_follows_from_the_previous_one(
        MortgageRepaymentType repaymentType,
        int? fixedRatePeriod,
        bool withAdditionalPart)
    {
        var results = Calculator(repaymentType, fixedRatePeriod, withAdditionalPart).CalculatePeriods(Borrowed, Months);

        MortgagePeriodResult? previous = null;
        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            result.PeriodNumber.ShouldBe(index + 1);
            result.Parts.Count.ShouldBe(withAdditionalPart ? 2 : 1);
            result.OpeningBalance.ShouldBe(previous?.ClosingBalance ?? new Amount(Borrowed, Borrowed));
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal,
                Borrowed);
            result.Adjustment.Nominal.ShouldBeApproximately(-result.Payment.Nominal, Borrowed);
            result.Repayment.Nominal.ShouldBeApproximately(result.Payment.Nominal - result.Interest.Nominal, Borrowed);
            result.Payment.Real.ShouldBeApproximately(result.Payment.Nominal / result.PriceIndex, Borrowed);
            result.TotalPayments.Nominal.ShouldBeApproximately(
                (previous?.TotalPayments.Nominal ?? 0m) + result.Payment.Nominal,
                Borrowed);
            result.TotalRepayments.Nominal.ShouldBeApproximately(
                (previous?.TotalRepayments.Nominal ?? 0m) + result.Repayment.Nominal,
                Borrowed);
            result.TotalInterest.Nominal.ShouldBeApproximately(
                (previous?.TotalInterest.Nominal ?? 0m) + result.Interest.Nominal,
                Borrowed);
            result.Payment.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.Repayment.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.ClosingBalance.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            previous = result;
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_home_value_moves_once_a_year_and_the_equity_follows_from_it(
        MortgageRepaymentType repaymentType,
        int? fixedRatePeriod,
        bool withAdditionalPart)
    {
        // The home value rises by 1 % a year and half the inflation of the year before.
        const decimal homeValue = 350_000m;
        var options = Options(repaymentType, fixedRatePeriod, withAdditionalPart) with
        {
            HomeValue = homeValue,
            HomeValueIndexation = new Indexation { AnnualIncrease = 0.01m, InflationLinkage = 0.5m },
        };

        var results = new MortgageCalculator(options).CalculatePeriods(Borrowed, Months);

        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            var expected = index == 0 ? homeValue
                : index % 12 == 0 ? results[index - 1].HomeValue.Nominal * 1.01m * (1m + 0.5m * InflationOfYear(results, index / 12))
                : results[index - 1].HomeValue.Nominal;
            result.HomeValue.Nominal.ShouldBeApproximately(expected);
            result.HomeValue.Real.ShouldBeApproximately(result.HomeValue.Nominal / result.PriceIndex);
            result.Equity.Nominal.ShouldBeApproximately(result.HomeValue.Nominal - result.ClosingBalance.Nominal, homeValue);
            result.Equity.Real.ShouldBeApproximately(result.HomeValue.Real - result.ClosingBalance.Real, homeValue);
        }
    }

    [Fact]
    public void The_calculator_can_be_reused()
    {
        var calculator = Calculator(MortgageRepaymentType.Annuity, 12, withAdditionalPart: true);

        calculator.CalculatePeriods(Borrowed, 24).ShouldBe(calculator.CalculatePeriods(Borrowed, 24));
    }

    [Fact]
    public void Simulations_of_the_same_calculator_are_independent()
    {
        var calculator = Calculator(MortgageRepaymentType.Linear, 12, withAdditionalPart: true);
        var first = calculator.StartSimulation(Borrowed);
        var second = calculator.StartSimulation(Borrowed);

        first.Next();
        first.Adjust(-5_000m);
        first.Next();
        var result = second.Next();

        result.ShouldBe(calculator.CalculateFinal(Borrowed, 1));
        second.PeriodsCompleted.ShouldBe(1);
    }

    private static MortgageCalculator Calculator(
        MortgageRepaymentType repaymentType,
        int? fixedRatePeriod,
        bool withAdditionalPart) =>
        new(Options(repaymentType, fixedRatePeriod, withAdditionalPart));

    private static MortgageOptions Options(
        MortgageRepaymentType repaymentType,
        int? fixedRatePeriod,
        bool withAdditionalPart) =>
        Mortgages.Options(
            repaymentType,
            0.045m,
            termInMonths: 96,
            fixedRatePeriodInMonths: fixedRatePeriod,
            followUpAnnualInterestRate: 0.06m,
            annualInflationRate: 0.02m,
            additionalParts: withAdditionalPart
                ? [Mortgages.Part(50_000m, MortgageRepaymentType.InterestOnly, 0.05m, termInMonths: 60, fixedRatePeriodInMonths: 24)]
                : null);

    /// <summary>The inflation over a year of the calculation, from the price index at its end and at its start.</summary>
    /// <param name="results">The results of at least that year.</param>
    /// <param name="year">The year, from 1.</param>
    private static decimal InflationOfYear(IReadOnlyList<MortgagePeriodResult> results, int year) =>
        results[year * 12 - 1].PriceIndex / (year == 1 ? 1m : results[(year - 1) * 12 - 1].PriceIndex) - 1m;
}
