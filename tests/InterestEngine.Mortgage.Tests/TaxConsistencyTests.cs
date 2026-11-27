namespace InterestEngine.Mortgage.Tests;

// Generated runs under the Dutch rules from 2026: every repayment type, with and without an additional part, with a
// fixed-rate period, inflation, a term that ends before the calculation does, and an owner who reaches the state pension
// age in 2032. A taxed mortgage stays consistent, and every scenario is taxed on its own.
public class TaxConsistencyTests
{
    private const decimal Borrowed = 250_000m;
    private const int Months = 120;

    public static TheoryData<MortgageRepaymentType, bool> Runs => Grid.Of(Enum.GetValues<MortgageRepaymentType>(), [false, true]);

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var calculator = new MortgageCalculator(Options(repaymentType, withAdditionalPart));

        calculator.CalculateFinal(Borrowed, Months).ShouldBe(calculator.CalculatePeriods(Borrowed, Months)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var calculator = new MortgageCalculator(Options(repaymentType, withAdditionalPart));
        var simulation = calculator.StartSimulation(Borrowed);

        for (var month = 0; month < Months; month++)
        {
            simulation.Next();
        }

        simulation.Results.ShouldBe(calculator.CalculatePeriods(Borrowed, Months));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_month_adds_up(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var results = new MortgageCalculator(Options(repaymentType, withAdditionalPart)).CalculatePeriods(Borrowed, Months);

        MortgagePeriodResult? previous = null;
        foreach (var result in results)
        {
            result.NetPayment.Nominal.ShouldBeApproximately(result.Payment.Nominal - result.TaxBenefit.Nominal, Borrowed);
            result.NetPayment.Real.ShouldBeApproximately(result.Payment.Real - result.TaxBenefit.Real, Borrowed);
            result.TotalTaxBenefit.Nominal.ShouldBeApproximately(
                (previous?.TotalTaxBenefit.Nominal ?? 0m) + result.TaxBenefit.Nominal,
                Borrowed);
            result.TotalTaxBenefit.Real.ShouldBeApproximately(
                (previous?.TotalTaxBenefit.Real ?? 0m) + result.TaxBenefit.Real,
                Borrowed);
            result.TotalNetPayments.Nominal.ShouldBeApproximately(
                (previous?.TotalNetPayments.Nominal ?? 0m) + result.NetPayment.Nominal,
                Borrowed);
            result.TotalNetPayments.Real.ShouldBeApproximately(
                (previous?.TotalNetPayments.Real ?? 0m) + result.NetPayment.Real,
                Borrowed);
            previous = result;
        }

        results[^1].TotalNetPayments.Nominal.ShouldBeApproximately(
            results[^1].TotalPayments.Nominal - results[^1].TotalTaxBenefit.Nominal,
            Borrowed);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Only_the_last_month_of_a_tax_year_settles_the_income_tax(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var results = new MortgageCalculator(Options(repaymentType, withAdditionalPart)).CalculatePeriods(Borrowed, Months);

        for (var month = 1; month <= Months; month++)
        {
            var result = results[month - 1];
            if (month % 12 == 0)
            {
                result.ImputedRent.Nominal.ShouldBeGreaterThan(0m);
                result.TaxBenefit.Nominal.ShouldNotBe(0m);
            }
            else
            {
                result.ImputedRent.ShouldBe(default(Amount));
                result.ExcessImputedRentDeduction.ShouldBe(default(Amount));
                result.TaxBenefit.ShouldBe(default(Amount));
                result.NetPayment.ShouldBe(result.Payment);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_deductible_interest_is_the_interest_of_the_parts_within_their_deduction_months(
        MortgageRepaymentType repaymentType,
        bool withAdditionalPart)
    {
        // Unless set, the main part is deductible for 360 months unless it is interest-only; the additional part is set
        // to be deductible.
        var results = new MortgageCalculator(Options(repaymentType, withAdditionalPart)).CalculatePeriods(Borrowed, Months);

        foreach (var result in results)
        {
            var main = repaymentType == MortgageRepaymentType.InterestOnly ? 0m : result.Parts[0].Interest.Nominal;
            var additional = withAdditionalPart ? result.Parts[1].Interest.Nominal : 0m;
            result.DeductibleInterest.Nominal.ShouldBeApproximately(main + additional, Borrowed);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_tax_figures_are_deflated_at_the_end_of_their_month(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        var results = new MortgageCalculator(Options(repaymentType, withAdditionalPart)).CalculatePeriods(Borrowed, Months);

        foreach (var result in results)
        {
            result.DeductibleInterest.Real.ShouldBeApproximately(result.DeductibleInterest.Nominal / result.PriceIndex, Borrowed);
            result.ImputedRent.Real.ShouldBeApproximately(result.ImputedRent.Nominal / result.PriceIndex, Borrowed);
            result.ExcessImputedRentDeduction.Real.ShouldBeApproximately(
                result.ExcessImputedRentDeduction.Nominal / result.PriceIndex,
                Borrowed);
            result.TaxBenefit.Real.ShouldBeApproximately(result.TaxBenefit.Nominal / result.PriceIndex, Borrowed);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_imputed_rent_is_charged_on_the_home_value_reported(MortgageRepaymentType repaymentType, bool withAdditionalPart)
    {
        // The Dutch imputed rent is 0.35 % of a home value below €1,350,000.
        var results = new MortgageCalculator(Options(repaymentType, withAdditionalPart)).CalculatePeriods(Borrowed, Months);

        foreach (var result in results.Where(result => Period.Month.IsLastPeriodOfYear(result.PeriodNumber)))
        {
            result.ImputedRent.Nominal.ShouldBeApproximately(0.0035m * result.HomeValue.Nominal);
        }
    }

    [Fact]
    public void A_scenario_is_taxed_like_a_calculator_with_its_rates()
    {
        var options = Options(MortgageRepaymentType.Annuity, withAdditionalPart: true);
        var scenarios = Mortgages.Scenarios(Ranged(options));

        // The minimum scenario has the lowest follow-up rate and the highest inflation.
        var minimum = new MortgageCalculator(options with
        {
            FollowUpAnnualInterestRate = Rate.Fixed(0.02m),
            AnnualInflationRate = Rate.Fixed(0.04m),
        });

        scenarios.CalculatePeriods(Borrowed, Months).Select(result => result.Minimum)
            .ShouldBe(minimum.CalculatePeriods(Borrowed, Months));
    }

    [Fact]
    public void Every_scenario_indexes_the_home_value_with_its_own_inflation()
    {
        // The imputed rent of 2027 is 0.35 % of the €350,000 home value raised by the inflation of 2026.
        var result = Mortgages.Scenarios(Ranged(Options(MortgageRepaymentType.Annuity, withAdditionalPart: false)))
            .CalculateFinal(Borrowed, 24);

        result.Minimum.ImputedRent.Nominal.ShouldBeApproximately(1_274m);
        result.Maximum.ImputedRent.Nominal.ShouldBe(1_225m);
        result.Average.ImputedRent.Nominal.ShouldBeApproximately(1_249.5m);
    }

    /// <summary>
    /// A mortgage taxed under the Dutch rules of 2026, from that year, on a home worth €350,000, for an owner who
    /// earns €60,000 until 2031 and has €25,000 from the state pension age in 2032. The additional part is interest-only
    /// and set to be deductible.
    /// </summary>
    private static MortgageOptions Options(MortgageRepaymentType repaymentType, bool withAdditionalPart) =>
        Mortgages.Options(
            repaymentType,
            0.045m,
            termInMonths: 96,
            fixedRatePeriodInMonths: 24,
            followUpAnnualInterestRate: 0.06m,
            annualInflationRate: 0.02m,
            additionalParts: withAdditionalPart
                ? [Mortgages.Part(50_000m, MortgageRepaymentType.InterestOnly, 0.05m, termInMonths: 60) with { InterestDeductionMonths = 360 }]
                : null) with
        {
            HomeValue = 350_000m,
            Taxation = new Taxation
            {
                System = TaxSystemPresets.For(Country.Netherlands, 2026),
                StartYear = 2026,
                Income = [new Income { Amount = 60_000m, UntilYear = 2031 }, new Income { FromYear = 2032, Amount = 25_000m }],
                StatePensionYear = 2032,
            },
        };

    /// <summary>The options with a follow-up rate from 2 % to 6 % and inflation from 0 % to 4 %.</summary>
    private static MortgageOptions Ranged(MortgageOptions options) => options with
    {
        FollowUpAnnualInterestRate = Rate.Range(0.02m, 0.06m),
        AnnualInflationRate = Rate.Range(0m, 0.04m),
    };
}
