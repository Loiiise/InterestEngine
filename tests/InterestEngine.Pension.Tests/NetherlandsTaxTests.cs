namespace InterestEngine.Pension.Tests;

// Pensions under the Dutch rules of 2026, from that year, worked out by hand to the cent. Without inflation every amount stays
// as it is, and the jaarruimte takes this year's income in the first year.
public class NetherlandsTaxTests
{
    [Fact]
    public void In_2026_a_contribution_of_2400_at_an_income_of_50000_gets_1054_99_back()
    {
        // 37.56 % of the contribution, plus the 6.398 % by which the general tax credit grows as the income falls.
        var result = Calculator(income: 50_000m, contribution: 2_400m, accumulationYears: 1).CalculateFinal(0m, 1);

        result.DeductedContribution.Nominal.ShouldBe(2_400m);
        result.TaxRefund.Nominal.ShouldBe(1_054.992m);
        result.NetContribution.Nominal.ShouldBe(1_345.008m);
        result.Alternative.Contribution.Nominal.ShouldBe(1_345.008m);
    }

    [Fact]
    public void At_an_income_of_30000_the_jaarruimte_limits_the_deduction_to_3248_40()
    {
        // 30 % of the €10,828 the income is above the AOW-franchise of €19,172.
        var result = Calculator(income: 30_000m, contribution: 5_000m, accumulationYears: 1).CalculateFinal(0m, 1);

        result.DeductedContribution.Nominal.ShouldBe(3_248.4m);
        result.TaxRefund.Nominal.ShouldBe(1_178.19372m);
        result.NetContribution.Nominal.ShouldBe(3_821.80628m);
    }

    [Fact]
    public void From_the_state_pension_age_a_payout_of_20000_on_top_of_20000_of_income_pays_4065_10()
    {
        var result = Calculator(income: 20_000m, statePensionYear: 2026).CalculateFinal(20_000m, 1);

        result.PayoutTax.Nominal.ShouldBe(4_065.0955m);
        result.NetPayout.Nominal.ShouldBe(15_934.9045m);
    }

    [Fact]
    public void In_2026_box_3_charges_an_alternative_of_100000_that_returns_10_percent_877_89()
    {
        // 36 % of a deemed return of 6 % on the €40,643 above the allowance, which is less than the actual return.
        var result = Calculator(income: 50_000m, accumulationYears: 1, annualInterestRate: 0.1m).CalculateFinal(100_000m, 1);

        result.Alternative.Tax.Nominal.ShouldBe(877.8888m);
        result.Alternative.ClosingBalance.Nominal.ShouldBe(109_122.1112m);
        result.ClosingBalance.Nominal.ShouldBe(110_000m);
    }

    /// <summary>A pension of one payout year under the Dutch rules from 2026, for one income in every year.</summary>
    private static PensionCalculator Calculator(
        decimal income,
        decimal contribution = 0m,
        int accumulationYears = 0,
        int? statePensionYear = null,
        decimal annualInterestRate = 0m) =>
        new(Pensions.Options(annualInterestRate, accumulationYears, payoutYears: 1, contribution) with
        {
            Taxation = new Taxation
            {
                System = TaxSystemPresets.For(Country.Netherlands, 2026),
                StartYear = 2026,
                Income = [new Income { Amount = income }],
                StatePensionYear = statePensionYear,
            },
        });
}
