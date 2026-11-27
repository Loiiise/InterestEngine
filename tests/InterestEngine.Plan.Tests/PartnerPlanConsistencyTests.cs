namespace InterestEngine.Plan.Tests;

// Generated runs of a plan for two fiscal partners under the Dutch taxes from 2026: both gross salaries come in net, rent until
// a home is bought, and living costs; taxed cash, savings and investments, and a pension for each partner; a savings goal,
// then the purchase of a home with a mortgage; and from the purchase on, contributions of the most that can be deducted to
// both pensions. Six years cross the change of box 3 in 2029; the partner reaches the state pension age in 2030, and both
// pensions pay out in the last two years. Together they earn 80,000: the first 60,000 and the partner 20,000, or the
// reverse, and the own home counts for whoever earns 60,000.
public class PartnerPlanConsistencyTests
{
    private const int Months = 72;

    /// <summary>The magnitude of the figures, for comparing them to 20 significant digits.</summary>
    private const decimal Scale = 1_000_000m;

    private const decimal StartingAmount = 1_000m;

    private static readonly PotAccount Savings = Plans.Pot("Sparen", 0.015m, 40_000m).Taxed(AssetClass.Savings);
    private static readonly PotAccount Investments = Plans.Pot("Beleggen", 0.06m, 30_000m).Taxed(AssetClass.Investments);
    private static readonly PensionAccount Pension =
        Plans.Pension("Lijfrente", 0.05m, accumulationYears: 4, payoutYears: 2, startingBalance: 2_000m);

    private static readonly PensionAccount PartnerPension =
        Plans.Pension("Lijfrente partner", 0.04m, accumulationYears: 4, payoutYears: 2).ForPartner();

    private static readonly MortgageAccount Bank =
        Plans.Mortgage("Bank", repaymentType: MortgageRepaymentType.Annuity, annualInterestRate: 0.042m);

    private static readonly Goal Saved = new() { Name = "Spaardoel", Accounts = [Savings], Amount = 50_000m };

    private static readonly HomePurchase Purchase = new()
    {
        Name = "Huis gekocht",
        Home = new Home { Name = "Huis", Value = 400_000m, YearlyCostShare = 0.01m, Mortgages = [Bank] },
        DownPaymentShare = 0.05m,
        CostsShare = 0.04m,
        PaidFrom = [Savings, Investments],
        NotBefore = Moment.At(Saved),
    };

    private static readonly PotAccount[] Pots = [Savings, Investments];

    public static TheoryData<decimal, decimal> Runs => Grid.Of([60_000m, 20_000m], [0m, 0.02m]);

    public static TheoryData<decimal> Incomes => [60_000m, 20_000m];

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(decimal income, decimal inflation)
    {
        var calculator = Calculator(income, inflation);

        calculator.CalculateFinal(StartingAmount, Months).ShouldBe(calculator.CalculatePeriods(StartingAmount, Months)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(decimal income, decimal inflation)
    {
        var calculator = Calculator(income, inflation);
        var simulation = calculator.StartSimulation(StartingAmount);

        for (var month = 0; month < Months; month++)
        {
            simulation.Next();
        }

        simulation.Results.ShouldBe(calculator.CalculatePeriods(StartingAmount, Months));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_month_follows_from_the_previous_one_after_its_taxes(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);
        var opening = StartingAmount + Savings.StartingBalance + Investments.StartingBalance + Pension.StartingBalance;

        PlanPeriodResult? previous = null;
        foreach (var result in results)
        {
            result.OpeningBalance.ShouldBe(previous?.ClosingBalance ?? new Amount(opening, opening));
            result.Adjustment.Nominal.ShouldBeApproximately(
                result.Income.Nominal - result.Expenses.Nominal - result.Taxes.Nominal,
                Scale);
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal,
                Scale);
            previous = result;
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Both_income_taxes_are_reported_at_the_end_of_a_year_only(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);

        for (var month = 1; month <= Months; month++)
        {
            var endOfYear = month % 12 == 0;
            (results[month - 1].IncomeTax is not null).ShouldBe(endOfYear, $"month {month}");
            (results[month - 1].PartnerIncomeTax is not null).ShouldBe(endOfYear, $"month {month}");
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_taxes_of_a_year_are_both_settlements_and_the_taxes_on_capital(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);

        for (var month = 12; month <= Months; month += 12)
        {
            var result = results[month - 1];
            var first = result.IncomeTaxOf();
            var partner = result.PartnerIncomeTaxOf();

            first.Settlement.Nominal.ShouldBeApproximately(first.Tax.Nominal - first.TaxOnOwnIncome.Nominal, Scale);
            partner.Settlement.Nominal.ShouldBeApproximately(partner.Tax.Nominal - partner.TaxOnOwnIncome.Nominal, Scale);
            result.Taxes.Nominal.ShouldBeApproximately(
                first.Settlement.Nominal
                    + partner.Settlement.Nominal
                    + result.CapitalTax.ShouldNotBeNull().Tax.Nominal
                    + Pots.Sum(pot => result.Of(pot).ShouldNotBeNull().Tax.Nominal),
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_net_income_is_a_twelfth_of_both_own_incomes_after_their_income_taxes(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);

        for (var month = 1; month <= Months; month++)
        {
            var yearEnd = results[((month - 1) / 12 * 12) + 11];
            var first = yearEnd.IncomeTaxOf();
            var partner = yearEnd.PartnerIncomeTaxOf();
            results[month - 1].Income.Nominal.ShouldBeApproximately(
                (first.OwnIncome.Nominal - first.TaxOnOwnIncome.Nominal
                    + partner.OwnIncome.Nominal - partner.TaxOnOwnIncome.Nominal) / 12m,
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void From_the_year_it_is_bought_the_own_home_counts_for_exactly_one_partner(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);
        var bought = Plans.MonthReached(results, Purchase).ShouldNotBeNull();

        for (var month = 12; month <= Months; month += 12)
        {
            var first = results[month - 1].IncomeTaxOf();
            var partner = results[month - 1].PartnerIncomeTaxOf();
            var withFirst = first.ImputedRent.Nominal > 0m;
            var withPartner = partner.ImputedRent.Nominal > 0m;

            (withFirst || withPartner).ShouldBe(bought <= month, $"month {month}");
            (withFirst && withPartner).ShouldBeFalse($"month {month}");
            (first.DeductibleInterest.Nominal > 0m).ShouldBe(withFirst, $"month {month}");
            (partner.DeductibleInterest.Nominal > 0m).ShouldBe(withPartner, $"month {month}");
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Each_partner_deducts_the_contributions_to_their_own_pension(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);

        // Every contribution is the most that can be deducted, so it is deducted in full in its holder's income tax.
        for (var month = 12; month <= Months; month += 12)
        {
            var year = results.Skip(month - 12).Take(12).ToList();
            results[month - 1].IncomeTaxOf().DeductedContributions.Nominal.ShouldBeApproximately(
                year.Sum(result => result.Accounts[Pension].Deposits.Nominal),
                Scale);
            results[month - 1].PartnerIncomeTaxOf().DeductedContributions.Nominal.ShouldBeApproximately(
                year.Sum(result => result.Accounts[PartnerPension].Deposits.Nominal),
                Scale);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Each_partner_is_taxed_on_the_payouts_of_their_own_pension(decimal income, decimal inflation)
    {
        var results = Calculator(income, inflation).CalculatePeriods(StartingAmount, Months);
        var accumulationMonths = 12 * Pension.Options.AccumulationYears;

        for (var month = 12; month <= Months; month += 12)
        {
            // Every contribution was deducted in full, so all of a payout is taxed.
            var result = results[month - 1];
            result.IncomeTaxOf().TaxablePayouts.Nominal.ShouldBeApproximately(
                result.Accounts[Pension].Withdrawals.Nominal,
                Scale);
            result.PartnerIncomeTaxOf().TaxablePayouts.Nominal.ShouldBeApproximately(
                result.Accounts[PartnerPension].Withdrawals.Nominal,
                Scale);
            (result.PartnerIncomeTaxOf().TaxablePayouts.Nominal > 0m).ShouldBe(month > accumulationMonths, $"month {month}");
        }
    }

    [Theory]
    [MemberData(nameof(Incomes))]
    public void The_own_home_counts_for_the_partner_with_whom_the_income_tax_together_is_lowest(decimal income)
    {
        // Without inflation every tax year follows from the one before at 0 %, so the other choice can be worked out.
        var options = Options(income, 0m);
        var results = new PlanCalculator(options).CalculatePeriods(StartingAmount, Months);
        var firstYear = options.Taxation!.FirstTaxYear();
        var partnerYear = options.FiscalPartner!.FirstTaxYear();

        for (var month = 12; month <= Months; month += 12)
        {
            if (month > 12)
            {
                firstYear = options.Taxation.NextTaxYear(firstYear, 0m);
                partnerYear = options.FiscalPartner.NextTaxYear(partnerYear, 0m);
            }

            var result = results[month - 1];
            var ownedMonths = results.Skip(month - 12).Take(12).Count(r => r.HomeValue.Nominal > 0m);
            if (ownedMonths == 0)
            {
                continue;
            }

            var first = result.IncomeTaxOf();
            var partner = result.PartnerIncomeTaxOf();
            var firstItems = new IncomeTaxItems
            {
                OwnIncome = first.OwnIncome.Nominal,
                Deductions = first.DeductedContributions.Nominal,
                Additions = first.TaxablePayouts.Nominal,
            };
            var partnerItems = new IncomeTaxItems
            {
                OwnIncome = partner.OwnIncome.Nominal,
                Deductions = partner.DeductedContributions.Nominal,
                Additions = partner.TaxablePayouts.Nominal,
            };
            var homeValue = result.HomeValue.Nominal;
            var interest = first.DeductibleInterest.Nominal + partner.DeductibleInterest.Nominal;

            var withFirst = firstYear.IncomeTaxOn(firstItems with
                {
                    HomeValue = homeValue, DeductibleInterest = interest, OwnHomeMonths = ownedMonths,
                }).Tax
                + partnerYear.IncomeTaxOn(partnerItems).Tax;
            var withPartner = firstYear.IncomeTaxOn(firstItems).Tax
                + partnerYear.IncomeTaxOn(partnerItems with
                {
                    HomeValue = homeValue, DeductibleInterest = interest, OwnHomeMonths = ownedMonths,
                }).Tax;

            (first.ImputedRent.Nominal > 0m).ShouldBe(withFirst <= withPartner, $"month {month}");
            (first.Tax.Nominal + partner.Tax.Nominal).ShouldBeApproximately(Math.Min(withFirst, withPartner), Scale);
        }
    }

    [Fact]
    public void The_own_home_counts_for_each_partner_in_some_run()
    {
        // Whoever earns 60,000 takes it: the deductions of a partner earning 20,000 would mostly fall below the credits.
        var withFirst = Calculator(60_000m, 0m).CalculatePeriods(StartingAmount, Months)[23].IncomeTaxOf();
        var withPartner = Calculator(20_000m, 0m).CalculatePeriods(StartingAmount, Months)[23].PartnerIncomeTaxOf();

        withFirst.DeductibleInterest.Nominal.ShouldBeGreaterThan(0m);
        withPartner.DeductibleInterest.Nominal.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public void Every_scenario_of_a_plan_with_a_partner_follows_from_the_previous_month_after_its_taxes()
    {
        var investments = Plans.Pot("Beleggen", Rate.Range(-0.02m, 0.1m), 80_000m).Taxed(AssetClass.Investments);
        var options = new PlanOptions
        {
            AnnualInflationRate = Rate.Range(0.01m, 0.03m),
            Taxation = PlanTaxes.Of(TaxSystemPresets.For(Country.Netherlands, 2026), 60_000m),
            FiscalPartner = PlanTaxes.Of(TaxSystemPresets.For(Country.Netherlands, 2026), 35_000m),
            CashFlow = new CashFlow
            {
                NetIncomeFromTaxation = true,
                LivingCosts = Plans.Item("Levensonderhoud", 3_000m, Indexation.Inflation),
            },
            Accounts = [investments, Pension, PartnerPension],
            Allocation =
            [
                new ContributeToPension { Account = Pension, PaidFrom = [investments] },
                new ContributeToPension { Account = PartnerPension, PaidFrom = [investments] },
                new Save { Account = investments },
            ],
            Withdrawals = [investments],
        };

        foreach (var month in Plans.Scenarios(options).CalculatePeriods(StartingAmount, 36))
        {
            foreach (var result in new[] { month.Minimum, month.Maximum, month.Average, month.Random })
            {
                result.Adjustment.Nominal.ShouldBeApproximately(
                    result.Income.Nominal - result.Expenses.Nominal - result.Taxes.Nominal,
                    Scale);
                result.ClosingBalance.Nominal.ShouldBeApproximately(
                    result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal,
                    Scale);
            }
        }
    }

    /// <summary>The plan for the first's gross income and a fixed inflation; the partner earns the rest of 80,000.</summary>
    private static PlanOptions Options(decimal income, decimal inflation) => new()
    {
        AnnualInflationRate = Rate.Fixed(inflation),
        Taxation = new Taxation
        {
            System = TaxSystemPresets.For(Country.Netherlands, 2026),
            StartYear = 2026,
            Income = [new Income { Amount = income }],
            PensionAccrual = 500m,
        },
        FiscalPartner = new Taxation
        {
            System = TaxSystemPresets.For(Country.Netherlands, 2026),
            StartYear = 2026,
            Income = [new Income { Amount = 80_000m - income }],
            StatePensionYear = 2030,
        },
        Cash = new CashOptions { Reserve = 2_000m, AssetClass = AssetClass.Savings },
        CashFlow = new CashFlow
        {
            NetIncomeFromTaxation = true,
            Rent = Plans.Item("Huur", 1_400m, Indexation.Inflation),
            LivingCosts = Plans.Item("Levensonderhoud", 2_000m, Indexation.Inflation),
        },
        Accounts = [Savings, Investments, Pension, PartnerPension],
        Milestones = [Saved, Purchase],
        Allocation =
        [
            new Save { Account = Savings, Until = Moment.At(Purchase) },
            new ContributeToPension { Account = Pension, From = Moment.At(Purchase), PaidFrom = [Investments] },
            new ContributeToPension { Account = PartnerPension, From = Moment.At(Purchase), PaidFrom = [Investments] },
            new Save { Account = Investments, From = Moment.At(Purchase) },
        ],
        Withdrawals = [Savings, Investments],
    };

    private static PlanCalculator Calculator(decimal income, decimal inflation) => new(Options(income, inflation));
}
