namespace InterestEngine.Plan.Tests;

// A plan with a fiscal partner is checked when the calculator is created: the partner needs the plan's taxation, under the
// same system and start year, and is a valid taxation; a pension of the partner needs a partner. Every test changes one
// thing in a plan with a partner that takes both net incomes from the taxation, taxes cash and savings, and contributes the
// most that can be deducted to a pension of each partner.
public class PlanPartnerValidationTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen", startingBalance: 5_000m).Taxed(AssetClass.Savings);
    private static readonly PensionAccount Pension =
        Plans.Pension("Lijfrente", 0.05m, accumulationYears: 20, payoutYears: 15);

    private static readonly PensionAccount PartnerPension =
        Plans.Pension("Lijfrente partner", 0.05m, accumulationYears: 20, payoutYears: 15).ForPartner();

    private static readonly TaxSystem System = PlanTaxes.Flat(0.4m) with
    {
        PensionDeductionLimit = _ => 4_000m,
        Savings = [PlanTaxes.Wealth(0.01m)],
    };

    [Fact]
    public void Accepts_a_plan_with_a_partner() => Should.NotThrow(() => new PlanCalculator(Full()));

    [Fact]
    public void Accepts_a_plan_with_a_partner_through_the_scenario_calculator() =>
        Should.NotThrow(() => new ScenarioPlanCalculator(Full()));

    [Fact]
    public void Accepts_a_partner_without_a_pension_of_their_own() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            Accounts = [Savings, Pension],
            Allocation = [PlanTaxes.MaxOut(Pension)],
        }));

    [Fact]
    public void Accepts_a_partner_under_a_system_equal_to_the_plans() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            FiscalPartner = PlanTaxes.Of(System with { }, 30_000m),
        }));

    [Fact]
    public void Accepts_a_partner_with_a_situation_of_their_own() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            FiscalPartner = PlanTaxes.Of(System, 30_000m) with { StatePensionYear = 2040, PensionAccrual = 1_000m },
        }));

    [Fact]
    public void Rejects_a_partner_in_an_untaxed_plan() =>
        Reject<ArgumentException>(new PlanOptions { FiscalPartner = PlanTaxes.Of(System, 30_000m) });

    [Fact]
    public void Rejects_a_partner_under_another_system() =>
        Reject<ArgumentException>(Full() with
        {
            FiscalPartner = PlanTaxes.Of(System with { IncomeTax = [PlanTaxes.FlatIncomeTax(0.3m)] }, 30_000m),
        });

    [Fact]
    public void Rejects_a_partner_with_another_start_year() =>
        Reject<ArgumentException>(Full() with { FiscalPartner = PlanTaxes.Of(System, 30_000m) with { StartYear = 2027 } });

    [Fact]
    public void Rejects_a_partner_without_a_system() =>
        Reject<ArgumentException>(Full() with { FiscalPartner = PlanTaxes.Of(System, 30_000m) with { System = null! } });

    [Fact]
    public void Rejects_a_partner_with_a_negative_income() =>
        Reject<ArgumentOutOfRangeException>(Full() with { FiscalPartner = PlanTaxes.Of(System, -1m) });

    [Fact]
    public void Rejects_a_partner_with_a_state_pension_year_below_1() =>
        Reject<ArgumentOutOfRangeException>(Full() with
        {
            FiscalPartner = PlanTaxes.Of(System, 30_000m) with { StatePensionYear = 0 },
        });

    [Fact]
    public void Rejects_a_partner_with_a_negative_pension_accrual() =>
        Reject<ArgumentOutOfRangeException>(Full() with
        {
            FiscalPartner = PlanTaxes.Of(System, 30_000m) with { PensionAccrual = -1m },
        });

    [Fact]
    public void Rejects_a_pension_of_the_partner_in_a_taxed_plan_without_a_partner() =>
        Reject<ArgumentException>(Full() with { FiscalPartner = null });

    [Fact]
    public void Rejects_a_pension_of_the_partner_in_an_untaxed_plan() =>
        Reject<ArgumentException>(new PlanOptions
        {
            Accounts = [PartnerPension],
            Allocation = [PlanTaxes.Contribute(PartnerPension, 1_000m)],
        });

    [Fact]
    public void Rejects_a_contribution_without_an_amount_to_the_partners_pension_under_a_system_without_a_deduction_limit()
    {
        var system = System with { PensionDeductionLimit = null };

        Reject<ArgumentException>(Full() with
        {
            Taxation = PlanTaxes.Of(system),
            FiscalPartner = PlanTaxes.Of(system, 30_000m),
            Allocation = [PlanTaxes.Contribute(Pension, 1_000m), PlanTaxes.MaxOut(PartnerPension)],
        });
    }

    /// <summary>
    /// A valid plan with a partner: both net incomes from the taxation, cash and savings taxed, and the most that can be
    /// deducted contributed to a pension of each partner.
    /// </summary>
    private static PlanOptions Full() => new()
    {
        Taxation = PlanTaxes.Of(System),
        FiscalPartner = PlanTaxes.Of(System, 30_000m),
        Cash = new CashOptions { AssetClass = AssetClass.Savings },
        CashFlow = new CashFlow { NetIncomeFromTaxation = true },
        Accounts = [Savings, Pension, PartnerPension],
        Allocation = [PlanTaxes.MaxOut(Pension), PlanTaxes.MaxOut(PartnerPension)],
    };

    private static void Reject<TException>(PlanOptions options)
        where TException : Exception =>
        Should.Throw<TException>(() => new PlanCalculator(options));
}
