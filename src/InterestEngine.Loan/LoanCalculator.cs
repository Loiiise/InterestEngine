using System.Diagnostics;
using InterestEngine.Core;

namespace InterestEngine.Loan;

/// <summary>
/// Calculates a loan period by period: the debt, the interest charged on it, and the payment at the end of every
/// period, with rates per year. It follows one scenario; use <see cref="ScenarioLoanCalculator"/> when a rate is a
/// range.
/// </summary>
/// <remarks>
/// <para>
/// The starting amount of a calculation is the amount borrowed, and the balances are the debt still owed: the
/// <see cref="PeriodResult.Interest"/> is the interest charged, and the <see cref="PeriodResult.Adjustment"/> is the
/// adjustments passed in minus the payment. A starting amount of zero or less owes nothing, so nothing is paid.
/// </para>
/// <para>
/// The loan pays at the end of every period, worked out again every period from the debt at its start, the adjustments
/// passed in for the start included, as <see cref="LoanOptions.RepaymentType"/> describes: an annuity pays the same while
/// its rate stays the same, a linear loan repays the same every period, an interest-only loan pays only interest, and a
/// fixed payment stays the same. The last period of the term, and any period after it, repays everything still owed. A
/// payment is never below zero and never more than is owed: when a rate below 0 % would make it negative, the loan pays
/// nothing and the negative interest lowers the debt. Once nothing is owed, nothing is paid.
/// </para>
/// <para>
/// Every rate is annual, also in a <see cref="PeriodInput"/>: an <see cref="AnnualRateSelector"/> picks each period's
/// annual value and converts it. With a variable rate an annuity's payment follows the rate and keeps the end of the
/// term, while a fixed payment keeps its amount, so the loan ends sooner or later. A fixed payment below the interest lets
/// the debt grow. The results report the rates per period.
/// </para>
/// <para>
/// The adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a <see cref="PeriodInput"/> are
/// made in full: a negative adjustment is an extra repayment, a positive one extra borrowing. The payments after it are
/// worked out from the new debt, so an annuity, linear or interest-only loan keeps the end of its term, and a fixed
/// payment ends sooner or later. An adjustment at the end of a period counts from the next period.
/// </para>
/// </remarks>
public sealed class LoanCalculator : InterestEngineBase<LoanPeriodResult>
{
    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioLoanCalculator to calculate "
        + "all four.";

    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each period's annual value from a rate. Leave <see langword="null"/> to accept fixed rates only, or pass a
    /// <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The period, the interest rate convention or the repayment type in <paramref name="options"/> is not a defined
    /// value, its term is less than 1, or its payment is zero or less.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A rate in <paramref name="options"/> is a range and no <paramref name="rateSelector"/> is given; an annuity,
    /// linear or interest-only loan has no term or has a payment; or a fixed-payment loan has no payment.
    /// </exception>
    public LoanCalculator(LoanOptions options, IRateSelector? rateSelector = null)
        : base(ToEngineOptions(options, rateSelector), new AnnualRateSelector(rateSelector, options.InterestRateConvention))
    {
        Options = options;
    }

    /// <summary>The configuration.</summary>
    public LoanOptions Options { get; }

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context)
    {
        // The debt and what it comes to with interest, worked out the way the engine calculates the period, so paying
        // everything owed leaves exactly nothing. Adjustments passed in for the end of the period don't count.
        var debt = context.OpeningBalance + context.PassedInAdjustment.AtStart;
        var owed = debt + debt * context.InterestRate;
        if (owed <= 0m)
        {
            return PeriodAdjustment.None;
        }

        var payment = Options.TermInPeriods is { } term && context.PeriodNumber >= term
            ? owed
            : Math.Clamp(RegularPayment(debt, context.InterestRate, context.PeriodNumber), 0m, owed);
        return new PeriodAdjustment(AtStart: 0m, AtEnd: -payment);
    }

    /// <inheritdoc />
    protected override LoanPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled)
    {
        // Paid at the end of the period, so deflated by the price index at the end of the period.
        var payment = -scheduled.AtEnd;
        var repayment = payment - result.Interest.Nominal;
        var paid = new Amount(payment, payment / result.PriceIndex);
        var repaid = new Amount(repayment, repayment / result.PriceIndex);

        var previous = (LoanPeriodResult?)context.Previous;
        return new LoanPeriodResult(result)
        {
            Payment = paid,
            Repayment = repaid,
            TotalPayments = Add(previous?.TotalPayments, paid),
            TotalRepayments = Add(previous?.TotalRepayments, repaid),
        };
    }

    /// <summary>Checks the options and turns them into the options of the engine underneath.</summary>
    private static InterestEngineOptions ToEngineOptions(LoanOptions options, IRateSelector? rateSelector)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Checked here rather than by the engine underneath and its rate selector, so every rejection names the options.
        if (!Enum.IsDefined(options.Period))
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.Period, "The period is not a defined value.");
        }

        if (!Enum.IsDefined(options.InterestRateConvention))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.InterestRateConvention,
                "The interest rate convention is not a defined value.");
        }

        if (!Enum.IsDefined(options.RepaymentType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.RepaymentType,
                "The repayment type is not a defined value.");
        }

        if (options.RepaymentType == LoanRepaymentType.FixedPayment)
        {
            if (options.Payment is not { } payment)
            {
                throw new ArgumentException("A fixed-payment loan needs a payment.", nameof(options));
            }

            if (payment <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(options), payment, "The payment is not positive.");
            }
        }
        else
        {
            if (options.Payment is not null)
            {
                throw new ArgumentException(
                    "Only a fixed-payment loan takes a payment; the other repayment types work it out from the term.",
                    nameof(options));
            }

            if (options.TermInPeriods is null)
            {
                throw new ArgumentException("An annuity, linear or interest-only loan needs a term.", nameof(options));
            }
        }

        if (options.TermInPeriods < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.TermInPeriods,
                "The term is shorter than a period.");
        }

        // The engine underneath always gets an AnnualRateSelector, so it can't tell that no rate selector was given.
        if (rateSelector is null && (options.AnnualInterestRate.IsRange || options.AnnualInflationRate is { IsRange: true }))
        {
            throw new ArgumentException(RangeMessage, nameof(options));
        }

        // The rates stay annual: the AnnualRateSelector converts each period's value.
        return new InterestEngineOptions
        {
            Period = options.Period,
            InterestRate = options.AnnualInterestRate,
            InflationRate = options.AnnualInflationRate,
            Currency = options.Currency,
        };
    }

    private static Amount Add(Amount? total, Amount amount) =>
        total is { } sum ? new Amount(sum.Nominal + amount.Nominal, sum.Real + amount.Real) : amount;

    /// <summary>
    /// The payment of a period before the last period of the term, before it is held between zero and what is owed. The
    /// options are checked, so an annuity or linear loan has a term and a fixed-payment loan a payment.
    /// </summary>
    /// <param name="debt">The debt before interest.</param>
    /// <param name="rate">The rate of the period.</param>
    /// <param name="periodNumber">The number of the period: before the last of the term, if there is one.</param>
    private decimal RegularPayment(decimal debt, decimal rate, int periodNumber) =>
        (Options.RepaymentType, Options.TermInPeriods, Options.Payment) switch
        {
            (LoanRepaymentType.Annuity, { } term, _) => Annuity.Payment(debt, rate, term - periodNumber + 1),
            (LoanRepaymentType.Linear, { } term, _) => debt / (term - periodNumber + 1) + debt * rate,
            (LoanRepaymentType.InterestOnly, _, _) => debt * rate,
            (LoanRepaymentType.FixedPayment, _, { } payment) => payment,
            _ => throw new UnreachableException("The calculator accepts checked options only."),
        };
}
