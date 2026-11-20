namespace InterestEngine.Tax.Tests;

// A credit is an amount, changed by brackets as the income rises, and never below 0. The Dutch credits of 2026 give real
// examples.
public class TaxCreditTests
{
    // The taxable income and the algemene heffingskorting at it.
    public static TheoryData<decimal, decimal> GeneralCredits => new()
    {
        { -1_000m, 3_115m },
        { 0m, 3_115m },
        { 29_736m, 3_115m },
        { 39_400m, 2_496.69728m },
        { 50_000m, 1_818.50928m },
        { 78_426m, 0m },
        { 100_000m, 0m },
    };

    // The income from work and the arbeidskorting at it.
    public static TheoryData<decimal, decimal> LabourCredits => new()
    {
        { 0m, 0m },
        { 11_965m, 995.9666m },
        { 25_845m, 5_300.0158m },
        { 45_592m, 5_685.0823m },
        { 50_000m, 5_398.1215m },
        { 100_000m, 2_143.1215m },
        { 140_000m, 0m },
    };

    [Fact]
    public void The_basis_is_the_taxable_income_unless_set() =>
        new TaxCredit().Basis.ShouldBe(TaxCreditBasis.TaxableIncome);

    [Fact]
    public void A_credit_has_no_brackets_unless_set() => new TaxCredit().Brackets.ShouldBe(Brackets.Empty);

    [Fact]
    public void Without_brackets_the_credit_is_its_amount_at_every_income()
    {
        var credit = new TaxCredit { Amount = 1_000m };

        credit.Calculate(0m).ShouldBe(1_000m);
        credit.Calculate(1_000_000m).ShouldBe(1_000m);
    }

    [Fact]
    public void Brackets_can_build_a_credit_up()
    {
        var credit = new TaxCredit { Brackets = [new(0m, 0.1m), new(10_000m, 0m)] };

        credit.Calculate(5_000m).ShouldBe(500m);
        credit.Calculate(20_000m).ShouldBe(1_000m);
    }

    [Theory]
    [MemberData(nameof(GeneralCredits))]
    public void The_general_credit_phases_out_above_29736(decimal income, decimal credit) =>
        Dutch2026.GeneralCredit.Calculate(income).ShouldBe(credit);

    [Theory]
    [MemberData(nameof(LabourCredits))]
    public void The_labour_credit_builds_up_and_phases_out(decimal income, decimal credit) =>
        Dutch2026.LabourCredit.Calculate(income).ShouldBe(credit);

    [Fact]
    public void A_credit_is_never_below_0() =>
        new TaxCredit { Amount = 100m, Brackets = [new(0m, -1m)] }.Calculate(1_000m).ShouldBe(0m);

    [Fact]
    public void The_index_raises_the_amount_and_the_thresholds() =>
        Dutch2026.GeneralCredit.Calculate(78_800m, index: 2m).ShouldBe(4_993.39456m);
}
