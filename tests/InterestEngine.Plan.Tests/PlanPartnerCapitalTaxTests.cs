namespace InterestEngine.Plan.Tests;

// With a fiscal partner, the taxes on capital are those of the household's capital split equally between the partners, each
// with their own allowance and brackets: every amount of the capital taxes counts twice, the allowance, the brackets, the
// loss threshold and the debt threshold. That holds for the pots, cash and the homes that aren't the own home, and their
// debts. A tax of 1 % on wealth keeps the hand-checked values round.
public class PlanPartnerCapitalTaxTests
{
    private static readonly TaxSystem WealthAbove50000 =
        new() { Savings = [PlanTaxes.Wealth(0.01m, allowance: 50_000m)], RealEstate = [PlanTaxes.Wealth(0.01m, 50_000m)] };

    [Fact]
    public void With_a_partner_a_pot_has_twice_the_allowance()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 150_000m).Taxed(AssetClass.Savings);

        Calculate(Single(WealthAbove50000) with { Accounts = [savings] }, 0m, 12)[11]
            .CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(1_000m);
        Calculate(Partners(WealthAbove50000) with { Accounts = [savings] }, 0m, 12)[11]
            .CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void With_a_partner_the_brackets_of_a_capital_tax_are_twice_as_wide()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 300_000m).Taxed(AssetClass.Savings);
        var system = new TaxSystem
        {
            Savings = [new CapitalTax { Base = CapitalTaxBase.Wealth, Brackets = [new(0m, 0.01m), new(100_000m, 0.02m)] }],
        };

        // 200,000 at 1 % and 100,000 at 2 %, where one taxpayer pays 1 % on 100,000 and 2 % on 200,000.
        Calculate(Partners(system) with { Accounts = [savings] }, 0m, 12)[11]
            .CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(4_000m);
    }

    [Fact]
    public void With_a_partner_the_brackets_of_a_deemed_return_are_twice_as_wide()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 300_000m).Taxed(AssetClass.Savings);
        var system = new TaxSystem
        {
            Savings =
            [
                new CapitalTax
                {
                    Base = CapitalTaxBase.DeemedReturn,
                    DeemedReturn = [new(0m, 0.01m), new(100_000m, 0.05m)],
                    Brackets = Brackets.Flat(0.5m),
                },
            ],
        };

        // A deemed return of 1 % on 200,000 and 5 % on 100,000: 7,000, taxed at 50 %.
        Calculate(Partners(system) with { Accounts = [savings] }, 0m, 12)[11]
            .CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(3_500m);
    }

    [Fact]
    public void With_a_partner_the_loss_threshold_is_twice_as_high()
    {
        // A loss of 1,000 in the first year, of which only what exceeds the threshold of 800 is carried forward.
        var investments = Plans.Pot("Beleggen", -0.01m, 100_000m).Taxed(AssetClass.Investments);
        var system = new TaxSystem
        {
            Investments =
            [
                new CapitalTax
                {
                    Base = CapitalTaxBase.ActualReturn,
                    Brackets = Brackets.Flat(0.3m),
                    CarryForwardLosses = true,
                    LossThreshold = 400m,
                },
            ],
        };

        var result = Calculate(Partners(system) with { Accounts = [investments] }, 0m, 12)[11];

        result.CapitalTax.ShouldNotBeNull().LossesCarriedForward.Nominal.ShouldBeApproximately(200m, 1_000m);
    }

    // Debts of 20,000 above a threshold of 5,000 for one taxpayer, and of 10,000 for two.
    [Fact]
    public void With_a_partner_the_debt_threshold_is_twice_as_high()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 100_000m).Taxed(AssetClass.Savings);
        var loan = Plans.Pot("Lening", startingBalance: -20_000m);
        var system = new TaxSystem
        {
            Savings = [PlanTaxes.Wealth(0.01m)],
            Debts = [new DebtDeduction { Threshold = 5_000m }],
        };

        Calculate(Single(system) with { Accounts = [savings, loan] }, 0m, 12)[11]
            .CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(850m);
        Calculate(Partners(system) with { Accounts = [savings, loan] }, 0m, 12)[11]
            .CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(900m);
    }

    [Fact]
    public void With_a_partner_cash_has_twice_the_allowance()
    {
        var result = Calculate(
            Partners(WealthAbove50000) with { Cash = new CashOptions { AssetClass = AssetClass.Savings } },
            150_000m,
            12)[11];

        result.CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(500m);
        result.Taxes.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void With_a_partner_a_home_that_is_not_the_own_home_has_twice_the_allowance()
    {
        var home = Plans.Home("Pand", 200_000m) with { IsOwnHome = false };

        Calculate(Single(WealthAbove50000) with { Homes = [home] }, 10_000m, 12)[11].Taxes.Nominal.ShouldBe(1_500m);
        Calculate(Partners(WealthAbove50000) with { Homes = [home] }, 10_000m, 12)[11].Taxes.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void A_partner_changes_nothing_in_a_capital_tax_without_amounts()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 100_000m).Taxed(AssetClass.Savings);
        var system = new TaxSystem { Savings = [PlanTaxes.Wealth(0.01m)] };

        Calculate(Partners(system) with { Accounts = [savings] }, 0m, 12)[11]
            .CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBe(1_000m);
    }

    public static TheoryData<AssetClass, decimal> Pots =>
        Grid.Of([AssetClass.Savings, AssetClass.Investments], [-0.05m, 0.03m, 0.09m]);

    [Theory]
    [MemberData(nameof(Pots))]
    public void Under_the_dutch_taxes_a_partner_pays_what_two_people_with_half_the_pot_each_would(
        AssetClass assetClass,
        decimal rate)
    {
        // Six years cross the change of box 3 in 2029, and the return of 9 % on 2,000,000 passes the upper bracket of one
        // taxpayer, not of two.
        var household = Plans.Pot("Vermogen", rate, 2_000_000m).Taxed(assetClass);
        var half = household with { StartingBalance = 1_000_000m };
        var options = new PlanOptions
        {
            AnnualInflationRate = Rate.Fixed(0.02m),
            Taxation = PlanTaxes.Of(TaxSystemPresets.For(Country.Netherlands, 2026), 60_000m),
        };

        var together = Calculate(
            options with { FiscalPartner = PlanTaxes.Of(TaxSystemPresets.For(Country.Netherlands, 2026), 40_000m), Accounts = [household] },
            0m,
            72);
        var alone = Calculate(options with { Accounts = [half] }, 0m, 72);

        for (var month = 12; month <= 72; month += 12)
        {
            together[month - 1].CapitalTax.ShouldNotBeNull().Tax.Nominal.ShouldBeApproximately(
                2m * alone[month - 1].CapitalTax.ShouldNotBeNull().Tax.Nominal,
                10_000_000m);
        }
    }

    /// <summary>A plan taxed under a system from 2026 for one taxpayer with an income of 50,000.</summary>
    private static PlanOptions Single(TaxSystem system) => new() { Taxation = PlanTaxes.Of(system) };

    /// <summary>A plan taxed under a system from 2026 for two fiscal partners, earning 50,000 and 30,000.</summary>
    private static PlanOptions Partners(TaxSystem system) =>
        Single(system) with { FiscalPartner = PlanTaxes.Of(system, 30_000m) };

    private static IReadOnlyList<PlanPeriodResult> Calculate(PlanOptions options, decimal startingAmount, int months) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
