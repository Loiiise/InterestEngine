namespace InterestEngine.Tax.Tests;

// A tax system is checked when an engine is created: every rule on its own, and the rules of a timeline that may not
// overlap against each other.
public class TaxSystemValidationTests
{
    private static readonly IncomeTax AnyIncomeTax = new() { Brackets = Brackets.Flat(0.3m) };

    private static readonly CapitalTax AnyWealthTax = new() { Base = CapitalTaxBase.Wealth, Brackets = Brackets.Flat(0.01m) };

    public static TheoryData<decimal> RatesOutsideZeroToOne => [-0.01m, 1.01m];

    public static TheoryData<CapitalTaxBase> BasesWithoutADeemedReturn =>
        [CapitalTaxBase.Wealth, CapitalTaxBase.ActualReturn, CapitalTaxBase.RealizedGain];

    public static TheoryData<CapitalTaxBase> BasesWithoutLosses => [CapitalTaxBase.Wealth, CapitalTaxBase.DeemedReturn];

    public static TheoryData<CapitalTaxBase> Bases => [.. Enum.GetValues<CapitalTaxBase>()];

    [Fact]
    public void A_new_system_is_valid() => Should.NotThrow(() => new TaxSystem().Validate());

    [Fact]
    public void A_system_with_every_kind_of_rule_is_valid() =>
        Should.NotThrow(() => (Dutch2026.System with
        {
            Investments = [Dutch2026.Box3OtherAssets with { UntilYear = 2028 }, Dutch2026.ActualReturn2029 with { FromYear = 2029 }],
            RealEstate = [Dutch2026.CapitalGains2029],
            PensionDeductionLimit = context => 0.3m * context.PreviousYearIncome,
        }).Validate());

    [Fact]
    public void Reports_the_name_of_the_parameter() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
                new TaxSystem { IncomeTax = [AnyIncomeTax with { Brackets = Brackets.Flat(2m) }] }.Validate("options"))
            .ParamName.ShouldBe("options");

    [Fact]
    public void Rejects_a_missing_list()
    {
        Should.Throw<ArgumentException>(() => new TaxSystem { IncomeTax = null! }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { IncomeTaxFromStatePensionAge = null! }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { OwnHome = null! }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { Savings = null! }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { Investments = null! }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { RealEstate = null! }.Validate());
    }

    [Fact]
    public void Rejects_a_missing_rule()
    {
        Should.Throw<ArgumentException>(() => new TaxSystem { IncomeTax = [null!] }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { OwnHome = [null!] }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { Investments = [null!] }.Validate());
    }

    [Fact]
    public void Rejects_missing_brackets_or_credits()
    {
        Should.Throw<ArgumentException>(() => new TaxSystem { IncomeTax = [AnyIncomeTax with { Brackets = null! }] }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { IncomeTax = [AnyIncomeTax with { Credits = null! }] }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { IncomeTax = [AnyIncomeTax with { Credits = [null!] }] }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { Investments = [AnyWealthTax with { Brackets = null! }] }.Validate());
    }

    [Fact]
    public void Rejects_income_tax_rules_that_overlap()
    {
        Should.Throw<ArgumentException>(() => new TaxSystem { IncomeTax = [AnyIncomeTax, AnyIncomeTax] }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            IncomeTax = [AnyIncomeTax with { UntilYear = 2028 }, AnyIncomeTax with { FromYear = 2028 }],
        }.Validate());
    }

    [Fact]
    public void Accepts_income_tax_rules_that_follow_each_other() =>
        Should.NotThrow(() => new TaxSystem
        {
            IncomeTax = [AnyIncomeTax with { FromYear = 2029 }, AnyIncomeTax with { UntilYear = 2028 }],
        }.Validate());

    [Fact]
    public void Rejects_rules_for_the_state_pension_age_that_overlap() =>
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            IncomeTaxFromStatePensionAge = [AnyIncomeTax with { UntilYear = 2030 }, AnyIncomeTax with { FromYear = 2030 }],
        }.Validate());

    [Fact]
    public void Rejects_own_home_rules_that_overlap() =>
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            OwnHome = [new OwnHomeTax { UntilYear = 2040 }, new OwnHomeTax { FromYear = 2040 }],
        }.Validate());

    [Fact]
    public void Accepts_capital_taxes_that_overlap() =>
        Should.NotThrow(() => new TaxSystem { Investments = [AnyWealthTax, AnyWealthTax, Dutch2026.ActualReturn2029] }.Validate());

    [Fact]
    public void Rejects_a_rule_whose_first_year_comes_after_its_last()
    {
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            IncomeTax = [AnyIncomeTax with { FromYear = 2028, UntilYear = 2027 }],
        }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            Savings = [AnyWealthTax with { FromYear = 2028, UntilYear = 2027 }],
        }.Validate());
    }

    [Fact]
    public void Rejects_a_year_below_1()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem { IncomeTax = [AnyIncomeTax with { FromYear = 0 }] }.Validate());
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem { OwnHome = [new OwnHomeTax { UntilYear = 0 }] }.Validate());
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem { RealEstate = [AnyWealthTax with { FromYear = -1 }] }.Validate());
    }

    [Theory]
    [MemberData(nameof(RatesOutsideZeroToOne))]
    public void Rejects_an_income_tax_rate_outside_0_to_1(decimal rate) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            IncomeTax = [AnyIncomeTax with { Brackets = [new(0m, 0.3m), new(50_000m, rate)] }],
        }.Validate());

    [Theory]
    [MemberData(nameof(RatesOutsideZeroToOne))]
    public void Rejects_a_capital_tax_rate_outside_0_to_1(decimal rate) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            Savings = [AnyWealthTax with { Brackets = Brackets.Flat(rate) }],
        }.Validate());

    [Fact]
    public void Accepts_the_rates_0_and_1() =>
        Should.NotThrow(() => new TaxSystem
        {
            IncomeTax = [AnyIncomeTax with { Brackets = [new(0m, 0m), new(1_000_000m, 1m)] }],
        }.Validate());

    [Fact]
    public void Accepts_negative_rates_in_a_credit() =>
        Should.NotThrow(() => new TaxSystem { IncomeTax = [Dutch2026.IncomeTax] }.Validate());

    [Fact]
    public void Rejects_a_negative_credit_amount() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            IncomeTax = [AnyIncomeTax with { Credits = [new TaxCredit { Amount = -1m }] }],
        }.Validate());

    [Fact]
    public void Rejects_an_undefined_credit_basis() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            IncomeTax = [AnyIncomeTax with { Credits = [new TaxCredit { Basis = (TaxCreditBasis)42 }] }],
        }.Validate());

    [Fact]
    public void Rejects_a_negative_imputed_rent() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            OwnHome = [new OwnHomeTax { ImputedRent = Brackets.Flat(-0.0035m) }],
        }.Validate());

    [Fact]
    public void Rejects_missing_imputed_rent_brackets() =>
        Should.Throw<ArgumentException>(() => new TaxSystem { OwnHome = [new OwnHomeTax { ImputedRent = null! }] }.Validate());

    [Theory]
    [MemberData(nameof(RatesOutsideZeroToOne))]
    public void Rejects_an_excess_imputed_rent_deduction_outside_0_to_1(decimal share) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            OwnHome = [new OwnHomeTax { ExcessImputedRentDeduction = share }],
        }.Validate());

    [Theory]
    [MemberData(nameof(RatesOutsideZeroToOne))]
    public void Rejects_a_maximum_deduction_rate_outside_0_to_1(decimal rate) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            OwnHome = [new OwnHomeTax { MaximumDeductionRate = rate }],
        }.Validate());

    [Fact]
    public void Rejects_an_undefined_capital_tax_base() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            Investments = [AnyWealthTax with { Base = (CapitalTaxBase)42 }],
        }.Validate());

    [Fact]
    public void Rejects_a_negative_allowance() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            Investments = [AnyWealthTax with { Allowance = -1m }],
        }.Validate());

    [Fact]
    public void Rejects_a_negative_loss_threshold() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            Investments = [Dutch2026.ActualReturn2029 with { LossThreshold = -1m }],
        }.Validate());

    [Fact]
    public void Rejects_a_negative_deemed_return() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            Investments = [Dutch2026.Box3OtherAssets with { DeemedReturn = Brackets.Flat(-0.01m) }],
        }.Validate());

    [Fact]
    public void Rejects_a_tax_on_a_deemed_return_without_one() =>
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            Investments = [Dutch2026.Box3OtherAssets with { DeemedReturn = Brackets.Empty }],
        }.Validate());

    [Fact]
    public void Rejects_missing_deemed_return_brackets() =>
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            Investments = [Dutch2026.Box3OtherAssets with { DeemedReturn = null! }],
        }.Validate());

    [Theory]
    [MemberData(nameof(BasesWithoutADeemedReturn))]
    public void Rejects_a_deemed_return_on_another_base(CapitalTaxBase taxBase) =>
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            Investments = [ValidRule(taxBase) with { DeemedReturn = Brackets.Flat(0.06m) }],
        }.Validate());

    [Theory]
    [MemberData(nameof(BasesWithoutADeemedReturn))]
    public void Rejects_counter_evidence_on_another_base(CapitalTaxBase taxBase) =>
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            Investments = [ValidRule(taxBase) with { CounterEvidence = true }],
        }.Validate());

    [Theory]
    [MemberData(nameof(BasesWithoutLosses))]
    public void Rejects_carrying_losses_forward_on_a_base_without_losses(CapitalTaxBase taxBase) =>
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            Investments = [ValidRule(taxBase) with { CarryForwardLosses = true }],
        }.Validate());

    [Theory]
    [MemberData(nameof(BasesWithoutLosses))]
    public void Rejects_a_loss_threshold_on_a_base_without_losses(CapitalTaxBase taxBase) =>
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            Investments = [ValidRule(taxBase) with { LossThreshold = 500m }],
        }.Validate());

    [Fact]
    public void A_system_with_debt_rules_is_valid() =>
        Should.NotThrow(() => (Dutch2026.System with
        {
            Debts = [Dutch2026.Box3Debts with { UntilYear = 2028 }, Dutch2026.Debts2029 with { FromYear = 2029 }],
        }).Validate());

    [Fact]
    public void Accepts_a_debt_rule_without_threshold_or_deemed_return() =>
        Should.NotThrow(() => new TaxSystem { Debts = [new DebtDeduction()] }.Validate());

    [Fact]
    public void Rejects_a_missing_debt_list_or_rule()
    {
        Should.Throw<ArgumentException>(() => new TaxSystem { Debts = null! }.Validate());
        Should.Throw<ArgumentException>(() => new TaxSystem { Debts = [null!] }.Validate());
    }

    [Fact]
    public void Rejects_debt_rules_that_overlap() =>
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            Debts = [Dutch2026.Box3Debts with { UntilYear = 2028 }, Dutch2026.Debts2029 with { FromYear = 2028 }],
        }.Validate());

    [Fact]
    public void Rejects_a_debt_rule_whose_years_are_wrong()
    {
        Should.Throw<ArgumentException>(() => new TaxSystem
        {
            Debts = [Dutch2026.Box3Debts with { FromYear = 2028, UntilYear = 2027 }],
        }.Validate());
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            Debts = [Dutch2026.Box3Debts with { FromYear = 0 }],
        }.Validate());
    }

    [Fact]
    public void Rejects_a_negative_debt_threshold() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
            {
                Debts = [Dutch2026.Box3Debts with { Threshold = -1m }],
            }.Validate("options"))
            .ParamName.ShouldBe("options");

    [Fact]
    public void Rejects_a_negative_deemed_return_on_debts() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            Debts = [Dutch2026.Box3Debts with { DeemedReturn = -0.01m }],
        }.Validate());

    [Theory]
    [MemberData(nameof(Bases))]
    public void The_valid_rules_of_these_tests_are_valid(CapitalTaxBase taxBase) =>
        Should.NotThrow(() => new TaxSystem { Investments = [ValidRule(taxBase)] }.Validate());

    [Fact]
    public void A_system_with_contributions_and_income_deductions_is_valid() =>
        Should.NotThrow(() => WithIncomeTax(AnyIncomeTax with
        {
            Contributions = [new SocialContribution { Brackets = [new(0m, 0.1m), new(50_000m, 0m)], DeductibleShare = 1m }],
            IncomeDeductions = [new IncomeDeduction { Amount = 1_230m, Brackets = [new(0m, 0m), new(10_000m, -0.1m)] }],
        }).Validate());

    [Fact]
    public void Rejects_missing_contributions_or_income_deductions()
    {
        Should.Throw<ArgumentException>(() => WithIncomeTax(AnyIncomeTax with { Contributions = null! }).Validate());
        Should.Throw<ArgumentException>(() => WithIncomeTax(AnyIncomeTax with { Contributions = [null!] }).Validate());
        Should.Throw<ArgumentException>(() =>
            WithIncomeTax(AnyIncomeTax with { Contributions = [new SocialContribution { Brackets = null! }] }).Validate());
        Should.Throw<ArgumentException>(() => WithIncomeTax(AnyIncomeTax with { IncomeDeductions = null! }).Validate());
        Should.Throw<ArgumentException>(() => WithIncomeTax(AnyIncomeTax with { IncomeDeductions = [null!] }).Validate());
        Should.Throw<ArgumentException>(() =>
            WithIncomeTax(AnyIncomeTax with { IncomeDeductions = [new IncomeDeduction { Brackets = null! }] }).Validate());
    }

    [Theory]
    [MemberData(nameof(RatesOutsideZeroToOne))]
    public void Rejects_a_contribution_rate_outside_0_to_1(decimal rate) =>
        Should.Throw<ArgumentOutOfRangeException>(() => WithIncomeTax(AnyIncomeTax with
            {
                Contributions = [new SocialContribution { Brackets = Brackets.Flat(rate) }],
            }).Validate("options"))
            .ParamName.ShouldBe("options");

    [Theory]
    [MemberData(nameof(RatesOutsideZeroToOne))]
    public void Rejects_a_deductible_share_outside_0_to_1(decimal share) =>
        Should.Throw<ArgumentOutOfRangeException>(() => WithIncomeTax(AnyIncomeTax with
        {
            Contributions = [new SocialContribution { Brackets = Brackets.Flat(0.1m), DeductibleShare = share }],
        }).Validate());

    [Fact]
    public void Rejects_a_negative_income_deduction() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            WithIncomeTax(AnyIncomeTax with { IncomeDeductions = [new IncomeDeduction { Amount = -1m }] }).Validate());

    [Fact]
    public void Checks_the_contributions_from_the_state_pension_age_as_well() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new TaxSystem
        {
            IncomeTaxFromStatePensionAge = [AnyIncomeTax with { Contributions = [new SocialContribution { Brackets = Brackets.Flat(2m) }] }],
        }.Validate());

    /// <summary>A system with one income tax rule and nothing else.</summary>
    private static TaxSystem WithIncomeTax(IncomeTax rule) => new() { IncomeTax = [rule] };

    /// <summary>A valid rule for a base, so a test can change one setting and nothing else is wrong.</summary>
    private static CapitalTax ValidRule(CapitalTaxBase taxBase) => taxBase switch
    {
        CapitalTaxBase.DeemedReturn => Dutch2026.Box3OtherAssets,
        CapitalTaxBase.ActualReturn => Dutch2026.ActualReturn2029,
        CapitalTaxBase.RealizedGain => Dutch2026.CapitalGains2029,
        _ => AnyWealthTax,
    };
}
