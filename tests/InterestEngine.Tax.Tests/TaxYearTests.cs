namespace InterestEngine.Tax.Tests;

// A tax year holds what every engine that settles an income tax needs for a year: its number and calendar year, how far
// the tax amounts and the incomes have grown, the own income of the year and of the year before, the rules that apply,
// and the deduction limit for pension contributions. Inflation of 25 % and 20 % keeps the indexed amounts round.
public class TaxYearTests
{
    private static readonly IncomeTax FortyPercent = new() { Brackets = Brackets.Flat(0.4m) };
    private static readonly IncomeTax TwentyPercent = new() { Brackets = Brackets.Flat(0.2m) };
    private static readonly IncomeTax TwoRates = new() { Brackets = [new(0m, 0.3m), new(50_000m, 0.5m)] };

    // A contribution and the part of it that a limit of 4,000 deducts.
    public static TheoryData<decimal, decimal> ContributionsAgainstALimitOf4000 => new()
    {
        { 0m, 0m },
        { 3_000m, 3_000m },
        { 4_000m, 4_000m },
        { 5_000m, 4_000m },
    };

    [Fact]
    public void The_first_year_is_year_1_in_the_start_year_with_the_amounts_as_given()
    {
        var year = Of(new TaxSystem()).FirstTaxYear();

        year.Number.ShouldBe(1);
        year.CalendarYear.ShouldBe(2026);
        year.AmountsIndex.ShouldBe(1m);
    }

    [Fact]
    public void The_own_income_adds_up_the_incomes_that_apply_in_the_calendar_year()
    {
        var taxation = Of(
            new TaxSystem(),
            new Income { Amount = 40_000m },
            new Income { FromYear = 2027, Amount = 10_000m },
            new Income { UntilYear = 2025, Amount = 5_000m });

        var first = taxation.FirstTaxYear();

        first.OwnIncome.ShouldBe(40_000m);
        taxation.NextTaxYear(first, 0m).OwnIncome.ShouldBe(50_000m);
    }

    [Fact]
    public void Without_incomes_the_own_income_is_0() => Of(new TaxSystem()).FirstTaxYear().OwnIncome.ShouldBe(0m);

    [Fact]
    public void In_the_first_year_its_own_income_stands_in_for_last_years() =>
        Of(new TaxSystem(), new Income { Amount = 40_000m }).FirstTaxYear().PreviousYearIncome.ShouldBe(40_000m);

    [Fact]
    public void The_next_year_counts_on_and_takes_last_years_own_income()
    {
        var taxation = Of(new TaxSystem(), new Income { Amount = 40_000m });

        var second = taxation.NextTaxYear(taxation.FirstTaxYear(), 0.25m);

        second.Number.ShouldBe(2);
        second.CalendarYear.ShouldBe(2027);
        second.PreviousYearIncome.ShouldBe(40_000m);
    }

    [Fact]
    public void Every_income_follows_its_own_indexation()
    {
        var taxation = Of(
            new TaxSystem(),
            new Income { Amount = 40_000m },
            new Income { Amount = 10_000m, Indexation = Indexation.None },
            new Income { Amount = 1_000m, Indexation = new Indexation { AnnualIncrease = 0.1m } });

        var second = taxation.NextTaxYear(taxation.FirstTaxYear(), 0.25m);
        var third = taxation.NextTaxYear(second, 0.2m);

        second.OwnIncome.ShouldBe(61_100m);
        third.OwnIncome.ShouldBe(71_210m);
        third.PreviousYearIncome.ShouldBe(61_100m);
    }

    [Fact]
    public void The_tax_amounts_follow_the_indexation_of_the_system()
    {
        var taxation = Of(new TaxSystem());

        var second = taxation.NextTaxYear(taxation.FirstTaxYear(), 0.25m);

        second.AmountsIndex.ShouldBe(1.25m);
        taxation.NextTaxYear(second, 0.2m).AmountsIndex.ShouldBe(1.5m);
    }

    [Fact]
    public void Tax_amounts_without_indexation_stay_as_they_are()
    {
        var taxation = Of(new TaxSystem { AmountsIndexation = Indexation.None });

        taxation.NextTaxYear(taxation.FirstTaxYear(), 0.25m).AmountsIndex.ShouldBe(1m);
    }

    [Fact]
    public void The_rules_of_the_calendar_year_apply()
    {
        var ownHome = new OwnHomeTax { FromYear = 2027, ImputedRent = Brackets.Flat(0.01m) };
        var taxation = Of(new TaxSystem
        {
            IncomeTax = [FortyPercent with { UntilYear = 2026 }, TwoRates with { FromYear = 2027 }],
            OwnHome = [ownHome],
        });

        var first = taxation.FirstTaxYear();
        var second = taxation.NextTaxYear(first, 0m);

        first.IncomeTax.ShouldBe(FortyPercent with { UntilYear = 2026 });
        first.OwnHome.ShouldBeNull();
        second.IncomeTax.ShouldBe(TwoRates with { FromYear = 2027 });
        second.OwnHome.ShouldBe(ownHome);
    }

    [Fact]
    public void From_the_state_pension_year_the_income_tax_for_that_age_applies()
    {
        var taxation = Of(new TaxSystem { IncomeTax = [FortyPercent], IncomeTaxFromStatePensionAge = [TwentyPercent] })
            with { StatePensionYear = 2027 };

        var first = taxation.FirstTaxYear();

        first.IncomeTax.ShouldBe(FortyPercent);
        taxation.NextTaxYear(first, 0m).IncomeTax.ShouldBe(TwentyPercent);
    }

    [Fact]
    public void A_year_without_an_income_tax_has_no_rule_and_taxes_nothing()
    {
        var year = Of(new TaxSystem(), new Income { Amount = 50_000m }).FirstTaxYear();

        year.IncomeTax.ShouldBeNull();
        year.IncomeTaxOn(new IncomeTaxItems { OwnIncome = year.OwnIncome }).ShouldBe(default(IncomeTaxResult));
    }

    [Fact]
    public void The_income_tax_is_calculated_under_the_rules_of_the_year()
    {
        var year = Of(new TaxSystem { IncomeTax = [FortyPercent] }, new Income { Amount = 50_000m }).FirstTaxYear();

        var result = year.IncomeTaxOn(new IncomeTaxItems { OwnIncome = year.OwnIncome, Deductions = 5_000m });

        result.TaxableIncome.ShouldBe(45_000m);
        result.Tax.ShouldBe(18_000m);
    }

    [Fact]
    public void The_income_tax_raises_the_brackets_with_the_tax_amounts()
    {
        var taxation = Of(new TaxSystem { IncomeTax = [TwoRates] }, new Income { Amount = 48_000m });

        var second = taxation.NextTaxYear(taxation.FirstTaxYear(), 0.25m);

        // The second bracket starts at 62,500 now, above the income of 60,000.
        second.IncomeTaxOn(new IncomeTaxItems { OwnIncome = second.OwnIncome }).Tax.ShouldBe(18_000m);
    }

    [Fact]
    public void The_income_tax_applies_the_own_home_rules_of_the_year()
    {
        var year = Of(
                new TaxSystem
                {
                    IncomeTax = [FortyPercent],
                    OwnHome = [new OwnHomeTax { ImputedRent = Brackets.Flat(0.01m) }],
                },
                new Income { Amount = 50_000m })
            .FirstTaxYear();

        year.IncomeTaxOn(new IncomeTaxItems { OwnIncome = year.OwnIncome, HomeValue = 300_000m }).Tax.ShouldBe(21_200m);
        year.IncomeTaxOn(new IncomeTaxItems
            {
                OwnIncome = year.OwnIncome,
                HomeValue = 300_000m,
                DeductibleInterest = 8_000m,
            })
            .Tax.ShouldBe(18_000m);
    }

    [Fact]
    public void Without_a_deduction_limit_every_contribution_is_deductible()
    {
        var year = Of(new TaxSystem(), new Income { Amount = 50_000m }).FirstTaxYear();

        year.PensionDeductionLimit.ShouldBeNull();
        year.DeductibleContributions(1_000_000m).ShouldBe(1_000_000m);
    }

    [Fact]
    public void The_deduction_limit_is_the_formula_of_the_system()
    {
        var taxation = Of(
                new TaxSystem { PensionDeductionLimit = context => 0.1m * context.PreviousYearIncome - context.PensionAccrual },
                new Income { Amount = 50_000m })
            with { PensionAccrual = 1_000m };

        taxation.FirstTaxYear().PensionDeductionLimit.ShouldBe(4_000m);
    }

    [Fact]
    public void The_formula_gets_the_figures_of_the_year_in_money_of_the_first_year()
    {
        List<DeductionLimitContext> seen = [];
        var taxation = Of(
                new TaxSystem
                {
                    PensionDeductionLimit = context =>
                    {
                        seen.Add(context);
                        return 0m;
                    },
                },
                new Income { Amount = 40_000m })
            with { PensionAccrual = 1_000m };

        var first = taxation.FirstTaxYear();
        seen[^1].ShouldBe(new DeductionLimitContext(2026, 40_000m, 40_000m, 1_000m));

        // This year's income of 50,000 and last year's 40,000, both against this year's tax amounts.
        taxation.NextTaxYear(first, 0.25m);
        seen[^1].ShouldBe(new DeductionLimitContext(2027, 40_000m, 32_000m, 1_000m));
    }

    [Fact]
    public void The_limit_is_raised_with_the_tax_amounts()
    {
        var taxation = Of(new TaxSystem { PensionDeductionLimit = _ => 4_000m });

        taxation.NextTaxYear(taxation.FirstTaxYear(), 0.25m).PensionDeductionLimit.ShouldBe(5_000m);
    }

    [Fact]
    public void A_negative_limit_counts_as_0()
    {
        var year = Of(new TaxSystem { PensionDeductionLimit = _ => -500m }).FirstTaxYear();

        year.PensionDeductionLimit.ShouldBe(0m);
        year.DeductibleContributions(1_000m).ShouldBe(0m);
    }

    [Theory]
    [MemberData(nameof(ContributionsAgainstALimitOf4000))]
    public void Contributions_are_deductible_up_to_the_limit(decimal contributions, decimal deductible) =>
        Of(new TaxSystem { PensionDeductionLimit = _ => 4_000m })
            .FirstTaxYear()
            .DeductibleContributions(contributions)
            .ShouldBe(deductible);

    [Fact]
    public void A_limit_too_large_to_raise_deducts_every_contribution()
    {
        var taxation = Of(new TaxSystem { PensionDeductionLimit = _ => decimal.MaxValue });

        var second = taxation.NextTaxYear(taxation.FirstTaxYear(), 0.25m);

        second.PensionDeductionLimit.ShouldBe(decimal.MaxValue);
        second.DeductibleContributions(1_000_000_000m).ShouldBe(1_000_000_000m);
    }

    [Fact]
    public void An_exception_of_the_formula_comes_through() =>
        Should.Throw<InvalidOperationException>(() =>
            Of(new TaxSystem { PensionDeductionLimit = _ => throw new InvalidOperationException() }).FirstTaxYear());

    [Fact]
    public void Rejects_negative_contributions() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Of(new TaxSystem()).FirstTaxYear().DeductibleContributions(-1m));

    [Fact]
    public void Rejects_a_missing_year_before_the_next() =>
        Should.Throw<ArgumentNullException>(() => Of(new TaxSystem()).NextTaxYear(null!, 0m));

    [Fact]
    public void Rejects_a_year_of_a_taxation_with_other_incomes()
    {
        var year = Of(new TaxSystem(), new Income { Amount = 40_000m }).FirstTaxYear();

        Should.Throw<ArgumentException>(() => Of(new TaxSystem()).NextTaxYear(year, 0m));
    }

    [Fact]
    public void Two_years_with_the_same_figures_are_equal()
    {
        var taxation = Of(new TaxSystem { IncomeTax = [FortyPercent] }, new Income { Amount = 40_000m });

        taxation.FirstTaxYear().ShouldBe(taxation.FirstTaxYear());
        taxation.FirstTaxYear().GetHashCode().ShouldBe(taxation.FirstTaxYear().GetHashCode());
    }

    [Fact]
    public void Years_with_other_figures_differ()
    {
        var taxation = Of(new TaxSystem(), new Income { Amount = 40_000m });
        var first = taxation.FirstTaxYear();

        taxation.NextTaxYear(first, 0m).ShouldNotBe(first);
    }

    /// <summary>A taxation from 2026 under a system, with some incomes.</summary>
    private static Taxation Of(TaxSystem system, params Income[] incomes) =>
        new() { System = system, StartYear = 2026, Income = incomes };
}
