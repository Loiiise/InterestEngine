namespace InterestEngine.Data.Tests;

// The rules as plain values: ToTaxSystem builds the engines' system from a copy of them and checks it, and Copy gives
// rules of their own to edit.
public class TaxSystemDataTests
{
    public static TheoryData<decimal> OutsideZeroToOne => [-0.01m, 1.01m];

    [Fact]
    public void New_data_is_a_blank_system()
    {
        var system = new TaxSystemData().ToTaxSystem();

        system.ShouldBe(new TaxSystem());
        system.PensionDeductionLimit.ShouldBeNull();
        system.AmountsIndexation.ShouldBe(Indexation.Inflation);
    }

    [Fact]
    public void Every_rule_is_built_as_it_is_given()
    {
        var system = Full().ToTaxSystem();

        system.IncomeTax.ShouldBe([new IncomeTax
        {
            UntilYear = 2030,
            Brackets = [new(0m, 0.3m), new(40_000m, 0.45m)],
            Credits = [new TaxCredit { Basis = TaxCreditBasis.OwnIncome, Amount = 1_000m, Brackets = [new(0m, 0.05m), new(20_000m, -0.02m)] }],
            Contributions = [new SocialContribution { Brackets = [new(0m, 0.1m), new(60_000m, 0m)], DeductibleShare = 0.5m }],
            IncomeDeductions = [new IncomeDeduction { Amount = 1_230m, Brackets = [new(0m, 0.1m), new(50_000m, 0m)] }],
        }]);
        system.IncomeTaxFromStatePensionAge.ShouldBe([new IncomeTax { FromYear = 2040, Brackets = Brackets.Flat(0.2m) }]);
        system.OwnHome.ShouldBe([new OwnHomeTax
        {
            FromYear = 2027,
            ImputedRent = [new(0m, 0.0035m), new(1_000_000m, 0.02m)],
            ExcessImputedRentDeduction = 0.5m,
            MaximumDeductionRate = 0.37m,
        }]);
        system.Savings.ShouldBe([new CapitalTax
        {
            UntilYear = 2028,
            Base = CapitalTaxBase.DeemedReturn,
            Allowance = 50_000m,
            DeemedReturn = Brackets.Flat(0.01m),
            CounterEvidence = true,
            Brackets = Brackets.Flat(0.36m),
        }]);
        system.Investments.ShouldBe([new CapitalTax
        {
            Base = CapitalTaxBase.ActualReturn,
            Allowance = 2_000m,
            Brackets = Brackets.Flat(0.3m),
            CarryForwardLosses = true,
            LossThreshold = 500m,
        }]);
        system.RealEstate.ShouldBe([new CapitalTax { Base = CapitalTaxBase.RealizedGain, Brackets = Brackets.Flat(0.25m) }]);
        system.Debts.ShouldBe([new DebtDeduction { UntilYear = 2028, Threshold = 3_000m, DeemedReturn = 0.025m }]);
        system.AmountsIndexation.ShouldBe(new Indexation { AnnualIncrease = 0.01m, InflationLinkage = 0.5m });
    }

    [Fact]
    public void The_formula_becomes_the_deduction_limit()
    {
        var data = new TaxSystemData { PensionDeductionLimit = new PensionDeductionData { Rate = 0.2m, Franchise = 10_000m } };

        data.ToTaxSystem().ShouldHaveTheLimitOf(data.PensionDeductionLimit.Calculate);
    }

    [Fact]
    public void Changing_the_data_afterwards_leaves_the_system_as_it_was()
    {
        var data = Full();
        data.PensionDeductionLimit = new PensionDeductionData { Rate = 0.2m };
        var system = data.ToTaxSystem();

        data.IncomeTax[0].Brackets[1].Rate = 0.9m;
        data.IncomeTax.Add(new IncomeTaxData { FromYear = 2031, Brackets = [new BracketData { Rate = 0.5m }] });
        data.PensionDeductionLimit.Rate = 0.9m;
        data.AmountsIndexation.InflationLinkage = 0m;

        system.ShouldHaveTheRulesOf(Build(Full(), new PensionDeductionData { Rate = 0.2m }));
    }

    [Fact]
    public void Every_call_builds_a_system_of_its_own_with_the_same_rules()
    {
        var data = Full();

        var first = data.ToTaxSystem();
        var second = data.ToTaxSystem();

        first.ShouldNotBeSameAs(second);
        first.ShouldBe(second);
    }

    [Fact]
    public void Brackets_that_dont_start_at_zero_or_dont_rise_are_rejected()
    {
        Should.Throw<ArgumentException>(() => WithIncomeTaxBrackets(new BracketData { From = 100m, Rate = 0.3m }).ToTaxSystem());
        Should.Throw<ArgumentException>(() => WithIncomeTaxBrackets(
            new BracketData { Rate = 0.3m },
            new BracketData { From = 40_000m, Rate = 0.4m },
            new BracketData { From = 40_000m, Rate = 0.5m }).ToTaxSystem());
    }

    [Fact]
    public void A_system_that_breaks_a_rule_of_the_engines_is_rejected()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => WithIncomeTaxBrackets(new BracketData { Rate = 1.5m }).ToTaxSystem());
        Should.Throw<ArgumentException>(() => new TaxSystemData
        {
            IncomeTax = [Flat(0.3m), Flat(0.4m)],
        }.ToTaxSystem());
        Should.Throw<ArgumentException>(() => new TaxSystemData
        {
            Savings = [new CapitalTaxData { Base = CapitalTaxBase.Wealth, CounterEvidence = true, Brackets = [new BracketData { Rate = 0.01m }] }],
        }.ToTaxSystem());
    }

    [Fact]
    public void A_missing_list_or_rule_is_rejected()
    {
        Should.Throw<ArgumentException>(() => new TaxSystemData { IncomeTax = null! }.ToTaxSystem());
        Should.Throw<ArgumentException>(() => new TaxSystemData { Debts = null! }.ToTaxSystem());
        Should.Throw<ArgumentException>(() => new TaxSystemData { OwnHome = [null!] }.ToTaxSystem());
        Should.Throw<ArgumentException>(() => new TaxSystemData { IncomeTax = [new IncomeTaxData { Brackets = null! }] }.ToTaxSystem());
        Should.Throw<ArgumentException>(() => new TaxSystemData { AmountsIndexation = null! }.ToTaxSystem());
    }

    [Theory]
    [InlineData(-1, 0, 0, 0, 0, 0)]
    [InlineData(0, -0.01, 0, 0, 0, 0)]
    [InlineData(0, 1.01, 0, 0, 0, 0)]
    [InlineData(0, 0, -1, 0, 0, 0)]
    [InlineData(0, 0, 0, -1, 0, 0)]
    [InlineData(0, 0, 0, 0, -1, 0)]
    [InlineData(0, 0, 0, 0, 0, -1)]
    public void A_formula_with_a_value_out_of_range_is_rejected(
        decimal amount, decimal rate, decimal incomeCap, decimal franchise, decimal accrualFactor, decimal minimum) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystemData
        {
            PensionDeductionLimit = new PensionDeductionData
            {
                Amount = amount,
                Rate = rate,
                IncomeCap = incomeCap,
                Franchise = franchise,
                AccrualFactor = accrualFactor,
                Minimum = minimum,
            },
        }.ToTaxSystem());

    [Fact]
    public void A_formula_whose_maximum_is_below_its_minimum_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystemData
        {
            PensionDeductionLimit = new PensionDeductionData { Minimum = 1_000m, Maximum = 500m },
        }.ToTaxSystem());

    [Fact]
    public void A_formula_with_an_undefined_basis_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystemData
        {
            PensionDeductionLimit = new PensionDeductionData { Basis = (PensionDeductionBasis)9 },
        }.ToTaxSystem());

    [Theory]
    [MemberData(nameof(OutsideZeroToOne))]
    public void An_indexation_out_of_range_is_rejected(decimal linkage) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystemData
        {
            AmountsIndexation = new IndexationData { InflationLinkage = linkage },
        }.ToTaxSystem());

    [Fact]
    public void A_copy_has_the_same_rules_and_names()
    {
        var data = Full();

        var copy = data.Copy();

        copy.ShouldNotBeSameAs(data);
        copy.ToTaxSystem().ShouldBe(data.ToTaxSystem());
        copy.IncomeTax[0].Credits[0].Name.ShouldBe("Credit");
        copy.IncomeTax[0].Contributions[0].Name.ShouldBe("Contribution");
        copy.IncomeTax[0].IncomeDeductions[0].Name.ShouldBe("Deduction");
    }

    [Fact]
    public void Changing_a_copy_leaves_the_original_as_it_was()
    {
        var data = Full();
        data.PensionDeductionLimit = new PensionDeductionData { Rate = 0.2m };
        var copy = data.Copy();

        copy.IncomeTax[0].Brackets[0].Rate = 0.9m;
        copy.IncomeTax[0].Credits[0].Name = "Changed";
        copy.IncomeTax[0].Contributions[0].Brackets.Clear();
        copy.Savings.Clear();
        copy.OwnHome[0].ImputedRent[1].From = 2_000_000m;
        copy.PensionDeductionLimit!.Rate = 0.9m;
        copy.AmountsIndexation.AnnualIncrease = 0.05m;

        data.IncomeTax[0].Brackets[0].Rate.ShouldBe(0.3m);
        data.IncomeTax[0].Credits[0].Name.ShouldBe("Credit");
        data.IncomeTax[0].Contributions[0].Brackets.Count.ShouldBe(2);
        data.Savings.Count.ShouldBe(1);
        data.OwnHome[0].ImputedRent[1].From.ShouldBe(1_000_000m);
        data.PensionDeductionLimit.Rate.ShouldBe(0.2m);
        data.AmountsIndexation.AnnualIncrease.ShouldBe(0.01m);
    }

    [Fact]
    public void A_copy_keeps_a_missing_formula_missing() => new TaxSystemData().Copy().PensionDeductionLimit.ShouldBeNull();

    /// <summary>Data with one rule of every kind, each with values of its own.</summary>
    private static TaxSystemData Full() => new()
    {
        IncomeTax =
        [
            new IncomeTaxData
            {
                UntilYear = 2030,
                Brackets = [new BracketData { Rate = 0.3m }, new BracketData { From = 40_000m, Rate = 0.45m }],
                Credits =
                [
                    new TaxCreditData
                    {
                        Name = "Credit",
                        Basis = TaxCreditBasis.OwnIncome,
                        Amount = 1_000m,
                        Brackets = [new BracketData { Rate = 0.05m }, new BracketData { From = 20_000m, Rate = -0.02m }],
                    },
                ],
                Contributions =
                [
                    new SocialContributionData
                    {
                        Name = "Contribution",
                        Brackets = [new BracketData { Rate = 0.1m }, new BracketData { From = 60_000m, Rate = 0m }],
                        DeductibleShare = 0.5m,
                    },
                ],
                IncomeDeductions =
                [
                    new IncomeDeductionData
                    {
                        Name = "Deduction",
                        Amount = 1_230m,
                        Brackets = [new BracketData { Rate = 0.1m }, new BracketData { From = 50_000m, Rate = 0m }],
                    },
                ],
            },
        ],
        IncomeTaxFromStatePensionAge = [new IncomeTaxData { FromYear = 2040, Brackets = [new BracketData { Rate = 0.2m }] }],
        OwnHome =
        [
            new OwnHomeData
            {
                FromYear = 2027,
                ImputedRent = [new BracketData { Rate = 0.0035m }, new BracketData { From = 1_000_000m, Rate = 0.02m }],
                ExcessImputedRentDeduction = 0.5m,
                MaximumDeductionRate = 0.37m,
            },
        ],
        Savings =
        [
            new CapitalTaxData
            {
                UntilYear = 2028,
                Base = CapitalTaxBase.DeemedReturn,
                Allowance = 50_000m,
                DeemedReturn = [new BracketData { Rate = 0.01m }],
                CounterEvidence = true,
                Brackets = [new BracketData { Rate = 0.36m }],
            },
        ],
        Investments =
        [
            new CapitalTaxData
            {
                Base = CapitalTaxBase.ActualReturn,
                Allowance = 2_000m,
                Brackets = [new BracketData { Rate = 0.3m }],
                CarryForwardLosses = true,
                LossThreshold = 500m,
            },
        ],
        RealEstate = [new CapitalTaxData { Base = CapitalTaxBase.RealizedGain, Brackets = [new BracketData { Rate = 0.25m }] }],
        Debts = [new DebtDeductionData { UntilYear = 2028, Threshold = 3_000m, DeemedReturn = 0.025m }],
        AmountsIndexation = new IndexationData { AnnualIncrease = 0.01m, InflationLinkage = 0.5m },
    };

    /// <summary>The system some data builds, with the limit of a formula built apart.</summary>
    private static TaxSystem Build(TaxSystemData data, PensionDeductionData limit) =>
        data.ToTaxSystem() with { PensionDeductionLimit = limit.Calculate };

    private static IncomeTaxData Flat(decimal rate) => new() { Brackets = [new BracketData { Rate = rate }] };

    private static TaxSystemData WithIncomeTaxBrackets(params BracketData[] brackets) =>
        new() { IncomeTax = [new IncomeTaxData { Brackets = [.. brackets] }] };
}
