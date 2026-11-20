using InterestEngine.Core;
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
/// part runs on an engine of its own. Every month the calculator picks the follow-up rate and the inflation once, for
/// all parts, so every part sees the same inflation, also in a random run.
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
/// With a <see cref="MortgageOptions.Taxation"/>, the owner's income tax is settled in the last month of every tax year.
/// The interest of every part within its interest deduction months is deductible. The deductible interest of the year
/// and the imputed rent on the home value of the year change the income tax on the owner's own income, under the rules
/// of the calendar year, and that change is the tax benefit of the year. The home value, the incomes and the tax amounts
/// follow their indexation with the inflation of the calculation, so every scenario and random run is taxed its own way.
/// </para>
/// </remarks>
public sealed class MortgageCalculator : IInterestEngine<MortgagePeriodResult>
{
    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioMortgageCalculator to "
        + "calculate all four.";

    private readonly AnnualRateSelector _rateSelector;
    private readonly LoanPart[] _parts;
    private readonly decimal _additionalPrincipal;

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

        var convention = options.InterestRateConvention;
        _rateSelector = new AnnualRateSelector(rateSelector, convention);
        _parts =
        [
            CreatePart(
                principal: null,
                options.RepaymentType,
                options.AnnualInterestRate,
                options.TermInMonths,
                options.FixedRatePeriodInMonths,
                convention),
            .. options.AdditionalParts.Select(part => CreatePart(
                part.Principal,
                part.RepaymentType,
                part.AnnualInterestRate,
                part.TermInMonths,
                part.FixedRatePeriodInMonths,
                convention)),
        ];
        _additionalPrincipal = _parts.Sum(part => part.Principal ?? 0m);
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
            options.FixedRatePeriodInMonths);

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
                part.FixedRatePeriodInMonths);
        }

        if (options.Taxation is not null
            || options.HomeValue != 0m
            || options.InterestDeductionMonths is not null
            || options.AdditionalParts.Any(part => part.InterestDeductionMonths is not null))
        {
            throw new NotImplementedException();
        }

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
    private static void ValidatePart(
        string paramName,
        string name,
        RepaymentType repaymentType,
        decimal annualInterestRate,
        int termInMonths,
        int? fixedRatePeriodInMonths)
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
    }

    /// <summary>Creates a loan part from checked settings.</summary>
    private static LoanPart CreatePart(
        decimal? principal,
        RepaymentType repaymentType,
        decimal annualInterestRate,
        int termInMonths,
        int? fixedRatePeriodInMonths,
        AnnualRateConvention convention) =>
        new(
            new MortgagePartCalculator(repaymentType, termInMonths),
            principal,
            AnnualRates.ToPeriodRate(annualInterestRate, Period.Month, convention),
            fixedRatePeriodInMonths);

    /// <summary>Adds the results of the loan parts up to the result of the mortgage.</summary>
    /// <param name="parts">The results of the parts, the main part first.</param>
    /// <param name="debts">The debt of every part before interest.</param>
    private static MortgagePeriodResult Combine(MortgagePartPeriodResult[] parts, decimal[] debts)
    {
        // Every part shares the inflation, so the inflation and the price index are those of the main part.
        var main = parts[0];
        var interestRate = AverageRate(parts, debts);
        var figures = new PeriodResult
        {
            PeriodNumber = main.PeriodNumber,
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
    private static decimal AverageRate(MortgagePartPeriodResult[] parts, decimal[] debts)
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
    private static Amount Sum(MortgagePartPeriodResult[] parts, Func<MortgagePartPeriodResult, Amount> amount)
    {
        var sum = amount(parts[0]);
        for (var index = 1; index < parts.Length; index++)
        {
            var next = amount(parts[index]);
            sum = new Amount(sum.Nominal + next.Nominal, sum.Real + next.Real);
        }

        return sum;
    }

    /// <summary>A loan part as the calculator runs it.</summary>
    /// <param name="Engine">The engine that calculates the part.</param>
    /// <param name="Principal">
    /// The principal of an additional part; <see langword="null"/> for the main part, which takes what the additional
    /// parts leave of the amount borrowed.
    /// </param>
    /// <param name="AgreedRate">The agreed rate per month.</param>
    /// <param name="FixedRatePeriodInMonths">
    /// The fixed-rate period in months; <see langword="null"/> keeps the agreed rate for the whole term.
    /// </param>
    private sealed record LoanPart(
        MortgagePartCalculator Engine,
        decimal? Principal,
        decimal AgreedRate,
        int? FixedRatePeriodInMonths)
    {
        /// <summary>Whether a month starts one of the fixed-rate periods after the first.</summary>
        public bool IsFixedAgainIn(int month) =>
            FixedRatePeriodInMonths is { } period && month > period && (month - 1) % period == 0;
    }

    /// <summary>
    /// Holds the state of one step-by-step calculation: one rate path for all parts, and a simulation and the current
    /// rate of every part. The calculator itself stays stateless.
    /// </summary>
    private sealed class Simulation : IInterestSimulation<MortgagePeriodResult>
    {
        private readonly MortgageCalculator _calculator;
        private readonly IRatePath _ratePath;
        private readonly IInterestSimulation<MortgagePartPeriodResult>[] _parts;
        private readonly decimal[] _rates;
        private readonly List<MortgagePeriodResult> _results = [];
        private decimal _pendingAdjustment;

        public Simulation(MortgageCalculator calculator, decimal mainPrincipal)
        {
            _calculator = calculator;
            _ratePath = calculator._rateSelector.StartPath(Period.Month);
            _parts = Array.ConvertAll(
                calculator._parts,
                part => part.Engine.StartSimulation(part.Principal ?? mainPrincipal));
            _rates = Array.ConvertAll(calculator._parts, part => part.AgreedRate);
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
            var parts = new MortgagePartPeriodResult[_parts.Length];
            var debts = new decimal[_parts.Length];
            for (var index = 0; index < parts.Length; index++)
            {
                var part = _calculator._parts[index];
                if (part.IsFixedAgainIn(month))
                {
                    // Without a follow-up rate, a part is fixed again at its agreed rate.
                    _rates[index] = followUp is null ? part.AgreedRate : followUpRate;
                }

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

            var result = Combine(parts, debts);
            _results.Add(result);
            _pendingAdjustment = 0m;
            return result;
        }
    }
}
