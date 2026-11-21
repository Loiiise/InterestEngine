namespace InterestEngine.Tax.Tests;

// The own home adds an imputed rent to the income and deducts the interest; an imputed rent above the interest is partly
// deducted again (Wet Hillen), and a deduction saves at most the maximum rate (tariefsaanpassing). 30 % up to 50,000
// and 50 % above keep the hand-checked values round.
public class OwnHomeTests
{
    private static readonly IncomeTax TwoRates = new() { Brackets = [new(0m, 0.3m), new(50_000m, 0.5m)] };

    public static TheoryData<int> MonthsOutOfRange => [-1, 13, int.MinValue, int.MaxValue];

    [Fact]
    public void Own_home_rules_charge_and_cap_nothing_unless_set()
    {
        var rules = new OwnHomeTax();

        rules.ImputedRent.ShouldBe(Brackets.Empty);
        rules.ExcessImputedRentDeduction.ShouldBe(0m);
        rules.MaximumDeductionRate.ShouldBeNull();
    }

    [Fact]
    public void The_imputed_rent_is_added_to_the_income()
    {
        var result = TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m },
            new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m) });

        result.ImputedRent.ShouldBe(1_400m);
        result.OwnHomeIncome.ShouldBe(1_400m);
        result.TaxableIncome.ShouldBe(41_400m);
        result.Tax.ShouldBe(12_420m);
    }

    [Fact]
    public void The_imputed_rent_has_brackets_of_its_own() =>
        TwoRates.Calculate(new IncomeTaxItems { HomeValue = 1_400_000m }, Dutch2026.OwnHome).ImputedRent.ShouldBe(5_900m);

    [Fact]
    public void The_deductible_interest_is_deducted()
    {
        var result = TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m, DeductibleInterest = 12_000m },
            new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m) });

        result.OwnHomeIncome.ShouldBe(-10_600m);
        result.TaxableIncome.ShouldBe(29_400m);
        result.Tax.ShouldBe(8_820m);
    }

    [Fact]
    public void Without_a_home_value_the_interest_is_still_deducted() =>
        TwoRates.Calculate(
                new IncomeTaxItems { OwnIncome = 40_000m, DeductibleInterest = 5_000m },
                new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m) })
            .OwnHomeIncome.ShouldBe(-5_000m);

    [Fact]
    public void Part_of_an_imputed_rent_above_the_interest_is_deducted_again()
    {
        var result = TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m, DeductibleInterest = 400m },
            Dutch2026.OwnHome);

        result.ImputedRent.ShouldBe(1_400m);
        result.ExcessImputedRentDeduction.ShouldBe(718.67m);
        result.OwnHomeIncome.ShouldBe(281.33m);
        result.TaxableIncome.ShouldBe(40_281.33m);
    }

    [Fact]
    public void Without_interest_the_whole_imputed_rent_counts_for_the_excess_deduction() =>
        TwoRates.Calculate(
                new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m },
                new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m), ExcessImputedRentDeduction = 0.5m })
            .OwnHomeIncome.ShouldBe(700m);

    [Fact]
    public void There_is_no_excess_deduction_when_the_interest_is_higher() =>
        TwoRates.Calculate(
                new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m, DeductibleInterest = 12_000m },
                Dutch2026.OwnHome)
            .ExcessImputedRentDeduction.ShouldBe(0m);

    [Fact]
    public void A_deduction_saves_at_most_the_maximum_rate()
    {
        var withHome = TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 60_000m, DeductibleInterest = 10_000m },
            new OwnHomeTax { MaximumDeductionRate = 0.4m });
        var withoutHome = TwoRates.Calculate(new IncomeTaxItems { OwnIncome = 60_000m });

        withHome.TaxableIncome.ShouldBe(50_000m);
        withHome.DeductionCapSurcharge.ShouldBe(1_000m);
        withHome.TaxBeforeCredits.ShouldBe(16_000m);
        (withoutHome.Tax - withHome.Tax).ShouldBe(4_000m);
    }

    [Fact]
    public void Only_the_part_of_a_deduction_in_a_bracket_above_the_maximum_pays_back()
    {
        var result = TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 55_000m, DeductibleInterest = 10_000m },
            new OwnHomeTax { MaximumDeductionRate = 0.4m });

        result.DeductionCapSurcharge.ShouldBe(500m);
        result.TaxBeforeCredits.ShouldBe(14_000m);
    }

    [Fact]
    public void A_maximum_above_every_rate_changes_nothing() =>
        TwoRates.Calculate(
                new IncomeTaxItems { OwnIncome = 60_000m, DeductibleInterest = 10_000m },
                new OwnHomeTax { MaximumDeductionRate = 0.6m })
            .DeductionCapSurcharge.ShouldBe(0m);

    [Fact]
    public void Without_a_maximum_a_deduction_saves_the_full_rate()
    {
        var result = TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 60_000m, DeductibleInterest = 10_000m },
            new OwnHomeTax());

        result.DeductionCapSurcharge.ShouldBe(0m);
        result.Tax.ShouldBe(15_000m);
    }

    [Fact]
    public void The_maximum_does_not_apply_to_other_deductions() =>
        TwoRates.Calculate(
                new IncomeTaxItems { OwnIncome = 60_000m, Deductions = 10_000m },
                new OwnHomeTax { MaximumDeductionRate = 0.4m })
            .Tax.ShouldBe(15_000m);

    [Fact]
    public void The_maximum_does_not_apply_to_a_positive_income_from_the_home() =>
        TwoRates.Calculate(
                new IncomeTaxItems { OwnIncome = 60_000m, HomeValue = 400_000m },
                new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m), MaximumDeductionRate = 0.4m })
            .DeductionCapSurcharge.ShouldBe(0m);

    [Fact]
    public void The_home_deduction_takes_the_top_of_the_income_left_after_other_deductions() =>
        TwoRates.Calculate(
                new IncomeTaxItems { OwnIncome = 70_000m, Deductions = 10_000m, DeductibleInterest = 10_000m },
                new OwnHomeTax { MaximumDeductionRate = 0.4m })
            .DeductionCapSurcharge.ShouldBe(1_000m);

    [Fact]
    public void The_index_raises_the_thresholds_of_the_imputed_rent() =>
        TwoRates.Calculate(new IncomeTaxItems { HomeValue = 2_800_000m }, Dutch2026.OwnHome, index: 2m)
            .ImputedRent.ShouldBe(11_800m);

    [Fact]
    public void Under_the_2026_rules_12000_of_interest_saves_4659_55_at_an_income_of_50000()
    {
        var withHome = Dutch2026.IncomeTax.Calculate(
            new IncomeTaxItems { OwnIncome = 50_000m, HomeValue = 400_000m, DeductibleInterest = 12_000m },
            Dutch2026.OwnHome);
        var withoutHome = Dutch2026.IncomeTax.Calculate(new IncomeTaxItems { OwnIncome = 50_000m }, Dutch2026.OwnHome);

        withHome.OwnHomeIncome.ShouldBe(-10_600m);
        withHome.DeductionCapSurcharge.ShouldBe(0m);
        withHome.Tax.ShouldBe(6_200.03892m);
        withoutHome.Tax.ShouldBe(10_859.58692m);

        // More than the 37.56 % of the second bracket, because the algemene heffingskorting rises as the income falls.
        (withoutHome.Tax - withHome.Tax).ShouldBe(4_659.548m);
    }

    [Fact]
    public void Under_the_2026_rules_the_same_interest_saves_exactly_37_56_percent_at_an_income_of_100000()
    {
        var withHome = Dutch2026.IncomeTax.Calculate(
            new IncomeTaxItems { OwnIncome = 100_000m, HomeValue = 400_000m, DeductibleInterest = 12_000m },
            Dutch2026.OwnHome);
        var withoutHome = Dutch2026.IncomeTax.Calculate(new IncomeTaxItems { OwnIncome = 100_000m }, Dutch2026.OwnHome);

        withHome.DeductionCapSurcharge.ShouldBe(1_265.64m);
        withHome.Tax.ShouldBe(33_307.6718m);
        (withoutHome.Tax - withHome.Tax).ShouldBe(0.3756m * 10_600m);
    }

    [Fact]
    public void An_indexed_calculation_on_indexed_amounts_comes_to_as_much_more() =>
        Dutch2026.IncomeTax.Calculate(
                new IncomeTaxItems { OwnIncome = 55_000m, HomeValue = 440_000m, DeductibleInterest = 13_200m },
                Dutch2026.OwnHome,
                index: 1.1m)
            .Tax.ShouldBeApproximately(1.1m * 6_200.03892m);

    [Fact]
    public void The_imputed_rent_counts_for_the_months_the_home_was_the_own_home()
    {
        var result = TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m, OwnHomeMonths = 6 },
            new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m) });

        result.ImputedRent.ShouldBe(700m);
        result.TaxableIncome.ShouldBe(40_700m);
        result.Tax.ShouldBe(12_210m);
    }

    [Fact]
    public void Twelve_months_count_the_whole_year() =>
        TwoRates.Calculate(
                new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m, OwnHomeMonths = 12 },
                new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m) })
            .ShouldBe(TwoRates.Calculate(
                new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m },
                new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m) }));

    [Fact]
    public void Without_months_as_the_own_home_there_is_no_imputed_rent_but_the_interest_is_still_deducted()
    {
        var result = TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m, DeductibleInterest = 5_000m, OwnHomeMonths = 0 },
            new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m) });

        result.ImputedRent.ShouldBe(0m);
        result.OwnHomeIncome.ShouldBe(-5_000m);
    }

    [Fact]
    public void The_brackets_of_the_imputed_rent_apply_to_the_whole_value_before_the_months_count() =>
        TwoRates.Calculate(
                new IncomeTaxItems { HomeValue = 2_000_000m, OwnHomeMonths = 6 },
                new OwnHomeTax { ImputedRent = Dutch2026.ImputedRent })
            .ImputedRent.ShouldBe(10_000m);

    [Fact]
    public void The_excess_deduction_works_on_the_imputed_rent_of_the_months()
    {
        var result = TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m, DeductibleInterest = 200m, OwnHomeMonths = 6 },
            Dutch2026.OwnHome);

        result.ImputedRent.ShouldBe(700m);
        result.ExcessImputedRentDeduction.ShouldBe(359.335m);
        result.OwnHomeIncome.ShouldBe(140.665m);
    }

    [Theory]
    [MemberData(nameof(MonthsOutOfRange))]
    public void Rejects_months_as_the_own_home_outside_0_to_12(int months) =>
        Should.Throw<ArgumentOutOfRangeException>(() => TwoRates.Calculate(
            new IncomeTaxItems { OwnIncome = 40_000m, HomeValue = 400_000m, OwnHomeMonths = months },
            new OwnHomeTax { ImputedRent = Brackets.Flat(0.0035m) }));
}
