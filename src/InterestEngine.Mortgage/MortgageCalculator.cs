using System.Diagnostics;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Tax;

namespace InterestEngine.Mortgage;

/// <summary>
/// Calculates the cost of a Dutch mortgage month by month: one or more loan parts, each paid off as an annuity,
/// linearly or interest-only, with fixed-rate periods. It follows one scenario; use
/// <see cref="ScenarioMortgageCalculator"/> when the follow-up rate or the inflation is a range.
/// </summary>
/// <remarks>
/// <para>
/// The starting amount of a calculation is the amount borrowed: each of the
/// <see cref="MortgageOptions.AdditionalParts"/> takes its own principal, and the main loan part takes the rest. Every
/// part is a loan of its own, run on a <see cref="LoanCalculator"/>: monthly, at the mortgage's interest rate
/// convention, with the part's repayment type and term. Every month the calculator picks the follow-up rate and the
/// inflation once, for all parts, and passes every part its annual rate and the inflation, so every part sees the same
/// inflation, also in a random run.
/// </para>
/// <para>
/// Each part pays at the end of every month, recalculated from the debt it still owes: an annuity pays the same while
/// its rate stays the same, a linear part repays the same every month, and an interest-only part pays only interest. In
/// the last month of its term, and in any month after it, a part repays everything it still owes. A payment is never
/// negative: when a rate below 0 % would make it so, the part pays nothing and the negative interest lowers its debt.
/// </para>
/// <para>
/// A part pays its agreed rate for its first fixed-rate period. After that it is fixed again every fixed-rate period,
/// at the follow-up rate of the month the period starts in. In a random run that rate holds for the whole period, while
/// the inflation moves every month.
/// </para>
/// <para>
/// Every rate is annual, also in a <see cref="PeriodInput"/>: <see cref="PeriodInput.InterestRate"/> replaces the
/// follow-up rate of that month, so only the parts fixed again that month take it, and
/// <see cref="PeriodInput.InflationRate"/> replaces the inflation of that month. The results report monthly rates.
/// </para>
/// <para>
/// The adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a <see cref="PeriodInput"/>
/// go to the main part, in full: a negative adjustment is an extra repayment, a positive one extra borrowing. The
/// payments after it are recalculated, so an extra repayment lowers them and keeps the end of the term.
/// </para>
/// <para>
/// Every month reports the home value and the equity above the debt, taxed or not. The home value is
/// <see cref="MortgageOptions.HomeValue"/> in the first year and follows <see cref="MortgageOptions.HomeValueIndexation"/>
/// at the start of every later year, with the inflation of the year before, so every scenario and random run values the
/// home its own way.
/// </para>
/// <para>
/// The interest of every part within its interest deduction months is deductible, and every month reports it, taxed or
/// not. With a <see cref="MortgageOptions.Taxation"/>, the owner's income tax is settled in the last month of every tax
/// year: the deductible interest of the year
/// and the imputed rent on the home value of the year change the income tax on the owner's own income, under the rules
/// of the calendar year, and that change is the tax benefit of the year. The incomes and the tax amounts follow their
/// indexation with the inflation of the calculation, so every scenario and random run is taxed its own way.
/// </para>
/// </remarks>
public sealed class MortgageCalculator : IInterestEngine<MortgagePeriodResult>
{
    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioMortgageCalculator to "
        + "calculate all four.";

    /// <summary>
    /// The months in which the interest of an annuity or linear part is deductible unless set: 30 years, as the Dutch
    /// rules for a mortgage taken out since 2013 allow.
    /// </summary>
    private const int StandardInterestDeductionMonths = 360;

    private readonly IRateSelector _rateSelector;
    private readonly LoanPart[] _parts;
    private readonly decimal _additionalPrincipal;
    private readonly HomeOwnerTax? _tax;

    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each month's annual follow-up rate and inflation. Leave <see langword="null"/> to accept fixed rates only,
    /// or pass a <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// In <paramref name="options"/>, a repayment type or the interest rate convention is not a defined value, an
    /// agreed rate is -100 % or lower, a term or a fixed-rate period is shorter than a month, the principal of an
    /// additional part is not positive, the interest deduction months of a part or the home value are negative, or the
    /// taxation has a value out of range.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// In <paramref name="options"/>, the additional parts are <see langword="null"/> or contain
    /// <see langword="null"/>, the follow-up rate or the inflation is a range and no <paramref name="rateSelector"/> is
    /// given, or the taxation is invalid (see <see cref="Taxation.Validate"/>).
    /// </exception>
    public MortgageCalculator(MortgageOptions options, IRateSelector? rateSelector = null)
    {
        Validate(options, rateSelector);
        Options = options;

        // The parts turn the annual rates into monthly ones themselves, so the path picks the annual values.
        var convention = options.InterestRateConvention;
        _rateSelector = rateSelector ?? FixedRateSelector.Instance;
        _parts =
        [
            CreatePart(
                principal: null,
                options.RepaymentType,
                options.AnnualInterestRate,
                options.TermInMonths,
                options.FixedRatePeriodInMonths,
                options.InterestDeductionMonths,
                convention,
                options.Currency),
            .. options.AdditionalParts.Select(part => CreatePart(
                part.Principal,
                part.RepaymentType,
                part.AnnualInterestRate,
                part.TermInMonths,
                part.FixedRatePeriodInMonths,
                part.InterestDeductionMonths,
                convention,
                options.Currency)),
        ];
        _additionalPrincipal = _parts.Sum(part => part.Principal ?? 0m);
        _tax = options.Taxation is { } taxation ? new HomeOwnerTax(taxation) : null;
    }

    /// <summary>The configuration.</summary>
    public MortgageOptions Options { get; }

    /// <summary>The length of one period: always <see cref="Period.Month"/>, as Dutch mortgages are paid monthly.</summary>
    public Period Period => Period.Month;

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public MortgagePeriodResult CalculateFinal(decimal startingAmount, int periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public MortgagePeriodResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods) =>
        CalculatePeriods(startingAmount, periods)[^1];

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public IReadOnlyList<MortgagePeriodResult> CalculatePeriods(decimal startingAmount, int periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public IReadOnlyList<MortgagePeriodResult> CalculatePeriods(
        decimal startingAmount,
        IReadOnlyList<PeriodInput> periods) =>
        StartSimulation(startingAmount).Run(periods);

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="startingAmount"/> is less than the principals of the additional parts together.
    /// </exception>
    public IInterestSimulation<MortgagePeriodResult> StartSimulation(decimal startingAmount)
    {
        if (startingAmount < _additionalPrincipal)
        {
            throw new ArgumentOutOfRangeException(
                nameof(startingAmount),
                startingAmount,
                "The amount borrowed leaves a negative principal for the main loan part.");
        }

        return new Simulation(this, startingAmount - _additionalPrincipal);
    }

    /// <summary>Checks the options.</summary>
    private static void Validate(MortgageOptions options, IRateSelector? rateSelector)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!Enum.IsDefined(options.InterestRateConvention))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.InterestRateConvention,
                "The interest rate convention is not a defined value.");
        }

        ValidatePart(
            nameof(options),
            "the main loan part",
            options.RepaymentType,
            options.AnnualInterestRate,
            options.TermInMonths,
            options.FixedRatePeriodInMonths,
            options.InterestDeductionMonths);

        if (options.AdditionalParts is null)
        {
            throw new ArgumentException("The additional parts are null.", nameof(options));
        }

        for (var index = 0; index < options.AdditionalParts.Count; index++)
        {
            var part = options.AdditionalParts[index];
            var name = $"additional part {index + 1}";
            if (part is null)
            {
                throw new ArgumentException($"Additional part {index + 1} is null.", nameof(options));
            }

            if (part.Principal <= 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    part.Principal,
                    $"The principal of {name} is not positive.");
            }

            ValidatePart(
                nameof(options),
                name,
                part.RepaymentType,
                part.AnnualInterestRate,
                part.TermInMonths,
                part.FixedRatePeriodInMonths,
                part.InterestDeductionMonths);
        }

        if (options.HomeValue < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.HomeValue, "The home value is negative.");
        }

        options.Taxation?.Validate(nameof(options));

        // The path would reject a range too, but only in the first month.
        if (rateSelector is null
            && (options.FollowUpAnnualInterestRate is { IsRange: true } || options.AnnualInflationRate is { IsRange: true }))
        {
            throw new ArgumentException(RangeMessage, nameof(options));
        }
    }

    /// <summary>Checks the settings of one loan part.</summary>
    /// <param name="paramName">The parameter the settings came in.</param>
    /// <param name="name">The part as the messages name it, such as "the main loan part".</param>
    /// <param name="repaymentType">How the part is paid off.</param>
    /// <param name="annualInterestRate">The agreed rate per year.</param>
    /// <param name="termInMonths">The term in months.</param>
    /// <param name="fixedRatePeriodInMonths">The fixed-rate period in months, if any.</param>
    /// <param name="interestDeductionMonths">The months in which the interest is deductible, if set.</param>
    private static void ValidatePart(
        string paramName,
        string name,
        MortgageRepaymentType repaymentType,
        decimal annualInterestRate,
        int termInMonths,
        int? fixedRatePeriodInMonths,
        int? interestDeductionMonths)
    {
        if (!Enum.IsDefined(repaymentType))
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                repaymentType,
                $"The repayment type of {name} is not a defined value.");
        }

        if (annualInterestRate <= -1m)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                annualInterestRate,
                $"The agreed interest rate of {name} is -100 % or lower.");
        }

        if (termInMonths < 1)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                termInMonths,
                $"The term of {name} is shorter than a month.");
        }

        if (fixedRatePeriodInMonths < 1)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                fixedRatePeriodInMonths,
                $"The fixed-rate period of {name} is shorter than a month.");
        }

        if (interestDeductionMonths < 0)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                interestDeductionMonths,
                $"The interest deduction months of {name} are negative.");
        }
    }

    /// <summary>Creates a loan part from checked settings.</summary>
    private static LoanPart CreatePart(
        decimal? principal,
        MortgageRepaymentType repaymentType,
        decimal annualInterestRate,
        int termInMonths,
        int? fixedRatePeriodInMonths,
        int? interestDeductionMonths,
        AnnualRateConvention convention,
        Currency currency) =>
        new(
            new LoanCalculator(new LoanOptions
            {
                Period = Period.Month,
                AnnualInterestRate = Rate.Fixed(annualInterestRate),
                InterestRateConvention = convention,
                RepaymentType = ToLoanRepaymentType(repaymentType),
                TermInPeriods = termInMonths,
                Currency = currency,
            }),
            principal,
            annualInterestRate,
            fixedRatePeriodInMonths,
            interestDeductionMonths
            ?? (repaymentType == MortgageRepaymentType.InterestOnly ? 0 : StandardInterestDeductionMonths));

    /// <summary>The loan's repayment type of the same name.</summary>
    private static LoanRepaymentType ToLoanRepaymentType(MortgageRepaymentType repaymentType) => repaymentType switch
    {
        MortgageRepaymentType.Annuity => LoanRepaymentType.Annuity,
        MortgageRepaymentType.Linear => LoanRepaymentType.Linear,
        MortgageRepaymentType.InterestOnly => LoanRepaymentType.InterestOnly,
        _ => throw new UnreachableException("The calculator accepts defined repayment types only."),
    };

    /// <summary>Adds the results of the loan parts up to the result of the mortgage.</summary>
    /// <param name="parts">The results of the parts, the main part first.</param>
    /// <param name="debts">The debt of every part before interest.</param>
    private static MortgagePeriodResult Combine(LoanPeriodResult[] parts, decimal[] debts)
    {
        // Every part shares the inflation and the currency, so they and the price index are those of the main part.
        var main = parts[0];
        var interestRate = AverageRate(parts, debts);
        var figures = new PeriodResult
        {
            PeriodNumber = main.PeriodNumber,
            Currency = main.Currency,
            InterestRate = interestRate,
            InflationRate = main.InflationRate,
            RealInterestRate = (1m + interestRate) / (1m + main.InflationRate) - 1m,
            PriceIndex = main.PriceIndex,
            OpeningBalance = Sum(parts, part => part.OpeningBalance),
            Adjustment = Sum(parts, part => part.Adjustment),
            Interest = Sum(parts, part => part.Interest),
            ClosingBalance = Sum(parts, part => part.ClosingBalance),
            TotalAdjustments = Sum(parts, part => part.TotalAdjustments),
            TotalInterest = Sum(parts, part => part.TotalInterest),
        };

        return new MortgagePeriodResult(figures, new MortgagePartResults(parts))
        {
            Payment = Sum(parts, part => part.Payment),
            Repayment = Sum(parts, part => part.Repayment),
            TotalPayments = Sum(parts, part => part.TotalPayments),
            TotalRepayments = Sum(parts, part => part.TotalRepayments),
        };
    }

    /// <summary>
    /// The monthly rates of the parts, weighted by the debt each had before interest; the rate of the main part once
    /// nothing is owed.
    /// </summary>
    private static decimal AverageRate(LoanPeriodResult[] parts, decimal[] debts)
    {
        var debt = debts.Sum();
        if (debt == 0m)
        {
            return parts[0].InterestRate;
        }

        var rate = 0m;
        for (var index = 0; index < parts.Length; index++)
        {
            rate += debts[index] / debt * parts[index].InterestRate;
        }

        return rate;
    }

    /// <summary>The sum of an amount over the parts, starting from the main part.</summary>
    private static Amount Sum(LoanPeriodResult[] parts, Func<LoanPeriodResult, Amount> amount)
    {
        var sum = amount(parts[0]);
        for (var index = 1; index < parts.Length; index++)
        {
            var next = amount(parts[index]);
            sum = new Amount(sum.Nominal + next.Nominal, sum.Real + next.Real);
        }

        return sum;
    }

    /// <summary>
    /// Adds the tax figures to the result of a month: its deductible interest, and in the last month of a tax year the
    /// settlement of the year, deflated by the price index at the end of the month. An untaxed month has its deductible
    /// interest but no settlement.
    /// </summary>
    /// <param name="result">The result of the month without tax figures.</param>
    /// <param name="previous">The result of the month before, if any.</param>
    /// <param name="deductibleInterest">The deductible interest of the month.</param>
    /// <param name="settlement">The settlement of the tax year that ends with the month, if it does.</param>
    private static MortgagePeriodResult WithTaxes(
        MortgagePeriodResult result,
        MortgagePeriodResult? previous,
        Amount deductibleInterest,
        HomeOwnerTax.Settlement settlement)
    {
        var benefit = Deflate(settlement.TaxBenefit, result.PriceIndex);
        var totalBenefit = previous is null ? benefit : Add(previous.TotalTaxBenefit, benefit);
        return result with
        {
            DeductibleInterest = deductibleInterest,
            ImputedRent = Deflate(settlement.ImputedRent, result.PriceIndex),
            ExcessImputedRentDeduction = Deflate(settlement.ExcessImputedRentDeduction, result.PriceIndex),
            TaxBenefit = benefit,
            NetPayment = Subtract(result.Payment, benefit),
            TotalTaxBenefit = totalBenefit,
            TotalNetPayments = Subtract(result.TotalPayments, totalBenefit),
        };
    }

    /// <summary>
    /// Adds the home to the result of a month: its value, and the equity, the value minus the debt at the end of the
    /// month, both deflated by the price index at the end of the month.
    /// </summary>
    /// <param name="result">The result of the month without the home.</param>
    /// <param name="homeValue">The home value of the month.</param>
    private static MortgagePeriodResult WithHome(MortgagePeriodResult result, decimal homeValue)
    {
        var value = Deflate(homeValue, result.PriceIndex);
        return result with { HomeValue = value, Equity = Subtract(value, result.ClosingBalance) };
    }

    private static Amount Deflate(decimal nominal, decimal priceIndex) => new(nominal, nominal / priceIndex);

    private static Amount Add(Amount first, Amount second) =>
        new(first.Nominal + second.Nominal, first.Real + second.Real);

    private static Amount Subtract(Amount first, Amount second) =>
        new(first.Nominal - second.Nominal, first.Real - second.Real);

    /// <summary>A loan part as the calculator runs it.</summary>
    /// <param name="Engine">The loan that calculates the part, given its annual rate every month.</param>
    /// <param name="Principal">
    /// The principal of an additional part; <see langword="null"/> for the main part, which takes what the additional
    /// parts leave of the amount borrowed.
    /// </param>
    /// <param name="AgreedRate">The agreed rate per year.</param>
    /// <param name="FixedRatePeriodInMonths">
    /// The fixed-rate period in months; <see langword="null"/> keeps the agreed rate for the whole term.
    /// </param>
    /// <param name="InterestDeductionMonths">
    /// The months, from the first, in which the interest is deductible: as set, or the default for the repayment type.
    /// </param>
    private sealed record LoanPart(
        LoanCalculator Engine,
        decimal? Principal,
        decimal AgreedRate,
        int? FixedRatePeriodInMonths,
        int InterestDeductionMonths)
    {
        /// <summary>Whether a month starts one of the fixed-rate periods after the first.</summary>
        public bool IsFixedAgainIn(int month) =>
            FixedRatePeriodInMonths is { } period && month > period && (month - 1) % period == 0;

        /// <summary>Whether the interest of a month is deductible: whether the month is within the deduction months.</summary>
        public bool IsDeductibleIn(int month) => month <= InterestDeductionMonths;
    }

    /// <summary>
    /// Holds the state of one step-by-step calculation: one rate path for all parts, a simulation and the current annual
    /// rate of every part, how far the home value has grown, and the tax year of a taxed mortgage. The calculator itself
    /// stays stateless.
    /// </summary>
    private sealed class Simulation : IInterestSimulation<MortgagePeriodResult>
    {
        private readonly MortgageCalculator _calculator;
        private readonly IRatePath _ratePath;
        private readonly IInterestSimulation<LoanPeriodResult>[] _parts;
        private readonly decimal[] _rates;
        private readonly List<MortgagePeriodResult> _results = [];
        private decimal _pendingAdjustment;
        private decimal _homeValueIndex = 1m;
        private HomeOwnerTax.TaxYear? _taxYear;

        public Simulation(MortgageCalculator calculator, decimal mainPrincipal)
        {
            _calculator = calculator;
            _ratePath = calculator._rateSelector.StartPath(Period.Month);
            _parts = Array.ConvertAll(
                calculator._parts,
                part => part.Engine.StartSimulation(part.Principal ?? mainPrincipal));
            _rates = Array.ConvertAll(calculator._parts, part => part.AgreedRate);
            _taxYear = calculator._tax?.FirstYear;
        }

        public int PeriodsCompleted => _results.Count;

        public IReadOnlyList<MortgagePeriodResult> Results => _results;

        public void Adjust(decimal amount) => _pendingAdjustment += amount;

        public MortgagePeriodResult Next(PeriodInput? input = null)
        {
            // The path picks first, so a rate it rejects leaves the simulation as it was. It picks every month, also
            // when no part is fixed again, so a random path draws the same way every month.
            var options = _calculator.Options;
            var followUp = input?.InterestRate ?? options.FollowUpAnnualInterestRate;
            var (followUpRate, inflationRate) = _ratePath.Next(
                followUp ?? default,
                input?.InflationRate ?? options.AnnualInflationRate ?? default);

            var month = _results.Count + 1;
            var parts = new LoanPeriodResult[_parts.Length];
            var debts = new decimal[_parts.Length];
            for (var index = 0; index < parts.Length; index++)
            {
                var part = _calculator._parts[index];
                if (part.IsFixedAgainIn(month))
                {
                    // Without a follow-up rate, a part is fixed again at its agreed rate.
                    _rates[index] = followUp is null ? part.AgreedRate : followUpRate;
                }

                // Every part gets its annual rate and the annual inflation, and converts them the way the mortgage does.
                // The adjustments passed in go to the main part.
                var isMain = index == 0;
                var adjustmentAtStart = isMain ? _pendingAdjustment + (input?.AdjustmentAtStart ?? 0m) : 0m;
                parts[index] = _parts[index].Next(new PeriodInput
                {
                    InterestRate = Rate.Fixed(_rates[index]),
                    InflationRate = Rate.Fixed(inflationRate),
                    AdjustmentAtStart = adjustmentAtStart,
                    AdjustmentAtEnd = isMain ? (input?.AdjustmentAtEnd ?? 0m) : 0m,
                });
                debts[index] = parts[index].OpeningBalance.Nominal + adjustmentAtStart;
            }

            // The home value follows its indexation at the start of every year after the first, taxed or not, the same
            // way a home of a plan does, so both come out the same.
            var homeValueIndex = month > 1 && Period.Month.IsFirstPeriodOfYear(month)
                ? _homeValueIndex * options.HomeValueIndexation.Factor(_results.PreviousYearInflationRate(Period.Month))
                : _homeValueIndex;
            var homeValue = options.HomeValue * homeValueIndex;

            var (taxYear, deductibleInterest, settlement) = Tax(parts, month, homeValue);
            var result = WithHome(
                WithTaxes(
                    Combine(parts, debts),
                    _results.Count > 0 ? _results[^1] : null,
                    deductibleInterest,
                    settlement),
                homeValue);
            _results.Add(result);
            _homeValueIndex = homeValueIndex;
            _taxYear = taxYear;
            _pendingAdjustment = 0m;
            return result;
        }

        /// <summary>
        /// The tax year after a month, the deductible interest of the month, and in the last month of a tax year its
        /// settlement. An untaxed mortgage has its deductible interest alone.
        /// </summary>
        /// <param name="parts">The results of the parts in the month.</param>
        /// <param name="month">The number of the month, starting at 1.</param>
        /// <param name="homeValue">The home value of the month, on which the imputed rent of its year is charged.</param>
        private (HomeOwnerTax.TaxYear? Year, Amount DeductibleInterest, HomeOwnerTax.Settlement Settlement) Tax(
            LoanPeriodResult[] parts,
            int month,
            decimal homeValue)
        {
            // Reported taxed or not, so a calculation that settles the income tax itself can use it.
            var deductibleInterest = DeductibleInterest(parts, month);
            if (_calculator._tax is not { } tax || _taxYear is not { } year)
            {
                return (null, deductibleInterest, default);
            }

            // A new tax year follows the inflation of the one before.
            if (month > 1 && Period.Month.IsFirstPeriodOfYear(month))
            {
                year = tax.NextYear(year, _results.PreviousYearInflationRate(Period.Month));
            }

            year = year with { DeductibleInterest = year.DeductibleInterest + deductibleInterest.Nominal };
            var settlement = Period.Month.IsLastPeriodOfYear(month) ? tax.Settle(year, homeValue) : default;
            return (year, deductibleInterest, settlement);
        }

        /// <summary>The interest of the parts within their interest deduction months.</summary>
        /// <param name="parts">The results of the parts in the month.</param>
        /// <param name="month">The number of the month, starting at 1.</param>
        private Amount DeductibleInterest(LoanPeriodResult[] parts, int month)
        {
            var nominal = 0m;
            var real = 0m;
            for (var index = 0; index < parts.Length; index++)
            {
                if (_calculator._parts[index].IsDeductibleIn(month))
                {
                    nominal += parts[index].Interest.Nominal;
                    real += parts[index].Interest.Real;
                }
            }

            return new Amount(nominal, real);
        }
    }
}
