namespace InterestEngine.Mortgage.Tests;

// The home value is reported every month, taxed or not, so every mortgage here is untaxed: interest-only, €300,000 at 6 %
// a year, which owes the same every month, on a home worth €400,000. The value moves at the start of every year after the
// first, so inflation of exactly 1 % a month raises a value that follows it by 1.01^12 at the start of year 2.
public class HomeValueTests
{
    private const decimal Borrowed = 300_000m;
    private const decimal Value = 400_000m;

    public static TheoryData<decimal> Inflations => [0m, 0.02m, Mortgages.OnePercentAMonth, 0.25m];

    [Fact]
    public void Without_a_home_value_the_value_is_0_and_the_equity_is_minus_the_debt() =>
        new MortgageCalculator(InterestOnly()).CalculatePeriods(Borrowed, 13)
            .ShouldAllBe(result =>
                result.HomeValue == default(Amount) && result.Equity == new Amount(-300_000m, -300_000m));

    [Fact]
    public void An_untaxed_mortgage_reports_its_home_value_every_month() =>
        new MortgageCalculator(InterestOnly(Value)).CalculatePeriods(Borrowed, 12)
            .ShouldAllBe(result => result.HomeValue == new Amount(400_000m, 400_000m));

    [Fact]
    public void The_home_value_is_deflated_at_the_end_of_the_month()
    {
        var results = new MortgageCalculator(InterestOnly(Value) with
            {
                AnnualInflationRate = Rate.Fixed(Mortgages.OnePercentAMonth),
            })
            .CalculatePeriods(Borrowed, 12);

        foreach (var result in results)
        {
            result.HomeValue.Nominal.ShouldBe(400_000m);
            result.HomeValue.Real.ShouldBeApproximately(400_000m / result.PriceIndex);
        }
    }

    [Fact]
    public void The_home_value_follows_inflation_unless_set()
    {
        var results = new MortgageCalculator(InterestOnly(Value) with
            {
                AnnualInflationRate = Rate.Fixed(Mortgages.OnePercentAMonth),
            })
            .CalculatePeriods(Borrowed, 25);

        results[11].HomeValue.Nominal.ShouldBe(400_000m);
        results[12].HomeValue.Nominal.ShouldBeApproximately(400_000m * DecimalMath.Pow(1.01m, 12));
        results[24].HomeValue.Nominal.ShouldBeApproximately(400_000m * DecimalMath.Pow(1.01m, 24));
    }

    [Fact]
    public void Without_indexation_the_home_value_stays_the_same() =>
        new MortgageCalculator(InterestOnly(Value, Indexation.None) with { AnnualInflationRate = Rate.Fixed(0.1m) })
            .CalculatePeriods(Borrowed, 25)
            .ShouldAllBe(result => result.HomeValue.Nominal == 400_000m);

    [Theory]
    [MemberData(nameof(Inflations))]
    public void The_home_value_can_grow_without_following_inflation(decimal inflation)
    {
        var results = new MortgageCalculator(InterestOnly(Value, new Indexation { AnnualIncrease = 0.03m }) with
            {
                AnnualInflationRate = Rate.Fixed(inflation),
            })
            .CalculatePeriods(Borrowed, 25);

        results[11].HomeValue.Nominal.ShouldBe(400_000m);
        results[12].HomeValue.Nominal.ShouldBe(412_000m);
        results[24].HomeValue.Nominal.ShouldBe(424_360m);
    }

    [Fact]
    public void The_home_value_can_follow_part_of_inflation() =>
        new MortgageCalculator(InterestOnly(Value, new Indexation { InflationLinkage = 0.5m }) with
            {
                AnnualInflationRate = Rate.Fixed(Mortgages.OnePercentAMonth),
            })
            .CalculatePeriods(Borrowed, 13)[12].HomeValue.Nominal
            .ShouldBeApproximately(400_000m * (1m + 0.5m * Mortgages.OnePercentAMonth));

    [Fact]
    public void The_home_value_can_grow_faster_than_inflation()
    {
        var results = new MortgageCalculator(InterestOnly(Value, new Indexation { AnnualIncrease = 0.03m, InflationLinkage = 1m }) with
            {
                AnnualInflationRate = Rate.Fixed(Mortgages.OnePercentAMonth),
            })
            .CalculatePeriods(Borrowed, 25);

        results[12].HomeValue.Nominal.ShouldBeApproximately(400_000m * 1.03m * DecimalMath.Pow(1.01m, 12));
        results[24].HomeValue.Nominal.ShouldBeApproximately(400_000m * 1.03m * 1.03m * DecimalMath.Pow(1.01m, 24));
    }

    [Fact]
    public void The_home_value_can_fall()
    {
        var results = new MortgageCalculator(InterestOnly(Value, new Indexation { AnnualIncrease = -0.05m }) with
            {
                AnnualInflationRate = Rate.Fixed(0.02m),
            })
            .CalculatePeriods(Borrowed, 25);

        results[12].HomeValue.Nominal.ShouldBe(380_000m);
        results[24].HomeValue.Nominal.ShouldBe(361_000m);
    }

    [Fact]
    public void Deflation_lowers_a_home_value_that_follows_inflation() =>
        new MortgageCalculator(InterestOnly(Value) with { AnnualInflationRate = Rate.Fixed(-0.1m) })
            .CalculatePeriods(Borrowed, 13)[12].HomeValue.Nominal
            .ShouldBeApproximately(360_000m);

    [Fact]
    public void The_home_value_changes_only_at_the_start_of_a_year()
    {
        var results = new MortgageCalculator(InterestOnly(Value, new Indexation { AnnualIncrease = 0.03m }))
            .CalculatePeriods(Borrowed, 36);

        results.Take(12).ShouldAllBe(result => result.HomeValue.Nominal == 400_000m);
        results.Skip(12).Take(12).ShouldAllBe(result => result.HomeValue.Nominal == 412_000m);
        results.Skip(24).ShouldAllBe(result => result.HomeValue.Nominal == 424_360m);
    }

    [Fact]
    public void The_home_value_follows_the_inflation_passed_in()
    {
        // The options have no inflation of their own; the inflation of the first year is passed in every month.
        var inputs = Enumerable.Repeat(new PeriodInput { InflationRate = Rate.Fixed(Mortgages.OnePercentAMonth) }, 12)
            .Append(new PeriodInput())
            .ToList();

        new MortgageCalculator(InterestOnly(Value)).CalculatePeriods(Borrowed, inputs)[12].HomeValue.Nominal
            .ShouldBeApproximately(400_000m * DecimalMath.Pow(1.01m, 12));
    }

    [Fact]
    public void The_equity_is_what_the_home_is_worth_above_the_debt()
    {
        var simulation = new MortgageCalculator(InterestOnly(Value)).StartSimulation(Borrowed);

        simulation.Next().Equity.ShouldBe(new Amount(100_000m, 100_000m));
        simulation.Adjust(-50_000m);
        simulation.Next().Equity.ShouldBe(new Amount(150_000m, 150_000m));
    }

    [Fact]
    public void The_equity_is_below_zero_when_the_home_is_worth_less_than_the_debt() =>
        new MortgageCalculator(InterestOnly(310_000m, new Indexation { AnnualIncrease = -0.05m }))
            .CalculatePeriods(Borrowed, 13)[12].Equity
            .ShouldBe(new Amount(-5_500m, -5_500m));

    [Fact]
    public void The_home_value_stays_once_the_mortgage_is_paid_off()
    {
        var options = Mortgages.Options(MortgageRepaymentType.Linear, 0.06m, termInMonths: 12) with
        {
            HomeValue = Value,
            HomeValueIndexation = new Indexation { AnnualIncrease = 0.03m },
        };

        var results = new MortgageCalculator(options).CalculatePeriods(12_000m, 13);

        results[11].Equity.Nominal.ShouldBe(400_000m);
        results[12].HomeValue.Nominal.ShouldBe(412_000m);
        results[12].Equity.Nominal.ShouldBe(412_000m);
    }

    [Fact]
    public void A_taxation_changes_neither_the_home_value_nor_the_equity()
    {
        var untaxed = InterestOnly(Value, new Indexation { AnnualIncrease = 0.03m });
        var taxed = untaxed.TaxedWith(Taxes.Flat(0.4m, imputedRent: 0.005m), homeValue: Value);

        var results = new MortgageCalculator(taxed).CalculatePeriods(Borrowed, 25);

        results.Select(result => (result.HomeValue, result.Equity)).ShouldBe(
            new MortgageCalculator(untaxed).CalculatePeriods(Borrowed, 25).Select(result => (result.HomeValue, result.Equity)));
        results[24].HomeValue.Nominal.ShouldBe(424_360m);
    }

    [Fact]
    public void Growth_without_inflation_is_the_same_in_every_scenario_and_random_run()
    {
        var options = InterestOnly(Value, new Indexation { AnnualIncrease = 0.03m }) with
        {
            AnnualInflationRate = Rate.Range(0.01m, 0.05m),
        };

        var result = new ScenarioMortgageCalculator(options, new SystemRandomSource(seed: 3), new RandomScenarioOptions { Runs = 5 })
            .CalculateFinal(Borrowed, 13);

        result.Minimum.HomeValue.Nominal.ShouldBe(412_000m);
        result.Maximum.HomeValue.Nominal.ShouldBe(412_000m);
        result.Average.HomeValue.Nominal.ShouldBe(412_000m);
        result.RandomRuns.ShouldAllBe(run => run.HomeValue.Nominal == 412_000m);
    }

    [Fact]
    public void A_home_value_that_follows_inflation_follows_the_inflation_of_every_scenario_and_random_run()
    {
        var options = InterestOnly(Value) with { AnnualInflationRate = Rate.Range(0.01m, 0.05m) };

        var results = new ScenarioMortgageCalculator(options, new SystemRandomSource(seed: 3), new RandomScenarioOptions { Runs = 5 })
            .CalculatePeriods(Borrowed, 13);

        // The minimum scenario has the highest inflation and the maximum the lowest.
        results[12].Minimum.HomeValue.Nominal.ShouldBeApproximately(420_000m);
        results[12].Maximum.HomeValue.Nominal.ShouldBeApproximately(404_000m);
        results[12].Average.HomeValue.Nominal.ShouldBeApproximately(412_000m);
        for (var run = 0; run < 5; run++)
        {
            results[12].RandomRuns[run].HomeValue.Nominal
                .ShouldBeApproximately(400_000m * results[11].RandomRuns[run].PriceIndex);
        }
    }

    /// <summary>The untaxed interest-only mortgage of the tests, on a home of a value that follows an indexation.</summary>
    /// <param name="homeValue">The home value in the first year; none unless set.</param>
    /// <param name="indexation">How the home value changes; inflation unless set.</param>
    private static MortgageOptions InterestOnly(decimal homeValue = 0m, Indexation? indexation = null) =>
        Mortgages.Options(MortgageRepaymentType.InterestOnly, 0.06m) with
        {
            HomeValue = homeValue,
            HomeValueIndexation = indexation ?? Indexation.Inflation,
        };
}
