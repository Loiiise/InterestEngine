using InterestEngine.Loan;

namespace InterestEngine.Plan.Tests.TestSupport;

/// <summary>Shorthands for the accounts, cash flows and calculators the tests use.</summary>
/// <remarks>
/// Rates are 0 % and amounts stay the same unless a test says otherwise, so the hand-checked values stay round.
/// </remarks>
internal static class Plans
{
    /// <summary>1.01^12 - 1: the effective annual rate of exactly 1 % a month, so monthly rates and inflation stay exact.</summary>
    public const decimal OnePercentAMonth = 0.126825030131969720661201m;

    /// <summary>
    /// 1.01^12: what an amount that follows inflation of exactly 1 % a month is multiplied by at the start of the second
    /// year.
    /// </summary>
    public const decimal YearOfOnePercentAMonth = 1.126825030131969720661201m;

    /// <summary>Cash with an interest rate of exactly 1 % a month.</summary>
    public static CashOptions CashAtOnePercent { get; } = new() { AnnualInterestRate = Rate.Fixed(OnePercentAMonth) };

    /// <summary>Inflation of exactly 1 % a month.</summary>
    public static Rate InflationOfOnePercent { get; } = Rate.Fixed(OnePercentAMonth);

    /// <summary>A monthly pot with a fixed annual rate.</summary>
    public static PotAccount Pot(string name, decimal annualInterestRate = 0m, decimal startingBalance = 0m) =>
        Pot(name, Rate.Fixed(annualInterestRate), startingBalance);

    /// <summary>A monthly pot with a fixed or ranged annual rate.</summary>
    public static PotAccount Pot(string name, Rate annualInterestRate, decimal startingBalance = 0m) =>
        new()
        {
            Name = name,
            StartingBalance = startingBalance,
            Options = new CompoundInterestOptions { Period = Period.Month, AnnualInterestRate = annualInterestRate },
        };

    /// <summary>
    /// An income or expense in every month of its window, which stays the same unless an indexation is given.
    /// </summary>
    public static CashFlowItem Item(
        string name,
        decimal monthlyAmount,
        Indexation? indexation = null,
        Moment? from = null,
        Moment? until = null) =>
        new()
        {
            Name = name,
            MonthlyAmount = monthlyAmount,
            Indexation = indexation ?? Indexation.None,
            From = from ?? Moment.Start,
            Until = until ?? Moment.Never,
        };

    /// <summary>A cash flow of one income, which stays the same.</summary>
    public static CashFlow Income(decimal monthlyAmount) => new() { Income = [Item("Salaris", monthlyAmount)] };

    /// <summary>A cash flow of living costs alone, which stay the same.</summary>
    public static CashFlow LivingCosts(decimal monthlyAmount) =>
        new() { LivingCosts = Item("Levensonderhoud", monthlyAmount) };

    /// <summary>
    /// A mortgage at a nominal rate, the way lenders charge it, so 6 % a year is exactly 0.5 % a month: interest-only over
    /// 30 years unless set.
    /// </summary>
    public static MortgageAccount Mortgage(
        string name,
        decimal? principal = null,
        MortgageRepaymentType repaymentType = MortgageRepaymentType.InterestOnly,
        decimal annualInterestRate = 0.06m,
        int termInMonths = 360) =>
        new()
        {
            Name = name,
            Principal = principal,
            Options = new MortgageOptions
            {
                RepaymentType = repaymentType,
                AnnualInterestRate = annualInterestRate,
                TermInMonths = termInMonths,
            },
        };

    /// <summary>
    /// A monthly loan at a nominal rate, so 12 % a year is exactly 1 % a month: linear over a year unless set.
    /// </summary>
    public static LoanAccount Loan(
        string name,
        decimal principal,
        LoanRepaymentType repaymentType = LoanRepaymentType.Linear,
        decimal annualInterestRate = 0.12m,
        int? termInPeriods = 12,
        decimal? payment = null) =>
        Loan(name, principal, Rate.Fixed(annualInterestRate), repaymentType, termInPeriods, payment);

    /// <summary>A monthly loan at a nominal rate, fixed or a range.</summary>
    public static LoanAccount Loan(
        string name,
        decimal principal,
        Rate annualInterestRate,
        LoanRepaymentType repaymentType = LoanRepaymentType.Linear,
        int? termInPeriods = 12,
        decimal? payment = null) =>
        new()
        {
            Name = name,
            Principal = principal,
            Options = new LoanOptions
            {
                Period = Period.Month,
                AnnualInterestRate = annualInterestRate,
                InterestRateConvention = AnnualRateConvention.Nominal,
                RepaymentType = repaymentType,
                TermInPeriods = termInPeriods,
                Payment = payment,
            },
        };

    /// <summary>A pension with a fixed annual return.</summary>
    public static PensionAccount Pension(
        string name,
        decimal annualInterestRate,
        int accumulationYears,
        int payoutYears,
        decimal startingBalance = 0m) =>
        new()
        {
            Name = name,
            StartingBalance = startingBalance,
            Options = new PensionOptions
            {
                AnnualInterestRate = Rate.Fixed(annualInterestRate),
                AccumulationYears = accumulationYears,
                PayoutYears = payoutYears,
            },
        };

    /// <summary>An own home that keeps its value, with its mortgages.</summary>
    public static Home Home(string name, decimal value, params MortgageAccount[] mortgages) =>
        new() { Name = name, Value = value, ValueIndexation = Indexation.None, Mortgages = mortgages };

    /// <summary>The month a milestone was reached in, or <see langword="null"/> when it never was.</summary>
    public static int? MonthReached(IEnumerable<PlanPeriodResult> results, Milestone milestone) =>
        results.FirstOrDefault(result => result.Milestones.Contains(milestone))?.PeriodNumber;

    /// <summary>The monthly rate an account gets from an annual effective rate.</summary>
    public static decimal Monthly(decimal annualRate) =>
        AnnualRates.ToPeriodRate(annualRate, Period.Month, AnnualRateConvention.Effective);

    /// <summary>
    /// A scenario calculator with one independent random run that draws <paramref name="randomFractions"/> in order and
    /// then keeps repeating the last one; always 0.25 when none are given.
    /// </summary>
    public static ScenarioPlanCalculator Scenarios(PlanOptions options, params decimal[] randomFractions) =>
        new(
            options,
            new StubRandomSource(randomFractions.Length > 0 ? randomFractions : [0.25m]),
            new RandomScenarioOptions { Runs = 1, Movement = RateMovement.Independent });
}
