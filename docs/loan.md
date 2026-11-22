# InterestEngine.Loan

A loan, period by period: the debt, the interest charged on it, and a payment at the end of every period, worked out
from the term or fixed in advance. Think of a personal loan (*persoonlijke lening*), a car loan or a revolving credit
(*doorlopend krediet*). It runs monthly or yearly. On its own it is untaxed: interest on consumer credit isn't
deductible, and a loan alone has nothing for box 3 to lower. In a taxed plan it is a debt in the household's box 3 (see
[plan.md](plan.md)).

The mortgage is built from loans: every loan part of a mortgage runs on a `LoanCalculator` (see
[mortgage.md](mortgage.md)). The plan uses it for every `LoanAccount` (see [plan.md](plan.md)).

## Types

| Type | What it is |
|---|---|
| `LoanOptions` | The configuration (below). |
| `LoanRepaymentType` | `Annuity` (the default), `Linear`, `InterestOnly` or `FixedPayment`. |
| `LoanCalculator` | The engine for one scenario; derives from `InterestEngineBase<LoanPeriodResult>`. |
| `ScenarioLoanCalculator` | The four scenarios and the random runs. |
| `LoanPeriodResult` | The outcome of one period. |

## Options

| Option | Meaning |
|---|---|
| `Period` | `Month` or `Year`, like the pot. Required. |
| `AnnualInterestRate` | Per year, fixed or a range for a variable rate. Required. |
| `InterestRateConvention` | `Effective` unless set, so the rate Dutch lenders must advertise (*jaarlijks kostenpercentage*) goes in as it is; a monthly borrowing rate times twelve (*debetrentevoet*) needs `Nominal`. |
| `AnnualInflationRate` | Per year, effective; `null` is 0 %. |
| `RepaymentType` | How the loan is paid off; `Annuity` unless set. |
| `TermInPeriods` | The term (*looptijd*) in periods, at least 1. Required for `Annuity`, `Linear` and `InterestOnly`; optional for `FixedPayment`. |
| `Payment` | The payment every period of a `FixedPayment` loan, required there and positive. Left unset for the other types. |
| `Currency` | The currency of every amount, which every result carries; `EUR` unless set. |

The **starting amount is the amount borrowed**. Zero or less owes nothing, so nothing is paid.

## How a period goes

- **The signs follow the mortgage.** The balances are the debt still owed, `Interest` is the interest charged, and
  `Adjustment` is the adjustments passed in minus the payment.
- **The payment comes at the end of every period**, worked out again from the debt at the start of the period, the
  adjustments passed in for the start included:

  | Type | Payment |
  |---|---|
  | `Annuity` (*annuïteitenlening*) | The level payment that pays off the debt in the periods left (Core's `Annuity.Payment`). It stays the same while the rate does. |
  | `Linear` (*lineaire lening*) | The debt divided by the periods left, plus the interest. |
  | `InterestOnly` (*aflossingsvrije lening*) | The interest only. |
  | `FixedPayment` | `Payment`, until the debt is paid off. |

- **The last period of the term**, and any period after it, pays everything still owed. With `FixedPayment` and a term,
  that is the balloon payment (*slottermijn*); without a term the loan runs until it is paid off.
- **A payment is never below zero and never more than is owed.** When a rate below 0 % would make it negative, the loan
  pays nothing and the negative interest lowers the debt. Once nothing is owed, nothing is paid.
- **Variable rates** come from a range in a scenario, or from an annual `PeriodInput.InterestRate`.
  - An annuity's payment follows the rate and keeps the end of the term.
  - A fixed payment keeps its amount, so the loan ends sooner or later.
  - A fixed payment below the interest lets the debt grow, and `Repayment` goes below zero. With a range that can't be
    checked up front, so it isn't an error.
- **Adjustments passed in** are made in full: a negative one is an extra repayment, a positive one extra borrowing.
  - The payments after it are worked out from the new debt, so `Annuity`, `Linear` and `InterestOnly` keep the end of
    the term, and `FixedPayment` ends sooner or later.
  - An adjustment at the end of a period counts from the next period.
- **Rates are annual everywhere**, also in a `PeriodInput`. An `AnnualRateSelector` picks the annual value and
  converts it with `InterestRateConvention`; the results report rates per period.

## Results

`LoanPeriodResult` adds to `PeriodResult`:

| Property | Meaning |
|---|---|
| `Payment` | The payment at the end of the period: the interest plus `Repayment`. 0 once nothing is owed. |
| `Repayment` | The part of the payment that pays off debt (*aflossing*); below zero when a fixed payment doesn't cover the interest. Extra repayments passed in are part of `Adjustment`, not of `Repayment`. |
| `TotalPayments`, `TotalRepayments` | Running sums. |

The payment and the repayment are deflated by the price index at the end of the period. `TotalInterest` of the last
period is the cost of the credit.

In a summary of several periods (`Summarize`, see [core.md](core.md)), `Payment` and `Repayment` are summed and the
running totals are the last period's, so a summary of the whole term repays what was borrowed. Its `InterestRate` is
compounded: a year of a monthly loan at a nominal 12 % shows 12.68 %, what the credit cost over that year.

## Checked when the calculator is created

- `ArgumentNullException`: the options are missing.
- `ArgumentOutOfRangeException`: the period, the convention or the repayment type isn't a defined value, the term is
  below 1, or the payment is 0 or less.
- `ArgumentException`: a range without a rate selector; an annuity, linear or interest-only loan without a term or
  with a payment; or a fixed-payment loan without a payment.

Every exception names the options as its parameter.

## Example

```csharp
var options = new LoanOptions
{
    Period = Period.Month,
    AnnualInterestRate = Rate.Fixed(0.079m),        // the JKP, an effective rate
    TermInPeriods = 60,
};

var months = new LoanCalculator(options).CalculatePeriods(startingAmount: 15_000m, periods: 60);
var monthly = months[0].Payment.Nominal;            // about €301.48
var cost = months[^1].TotalInterest.Nominal;        // the cost of the credit; months[^1].ClosingBalance is 0
```

## Left out

- payments at the start of a period;
- a fixed payment that rises every year;
- fixed-rate periods (a mortgage has those, for its parts);
- fees.

## Where to look in the code

| Location | What's there |
|---|---|
| `LoanCalculator.cs` | The checks, the payment of every period, and the results. |
| `InterestEngine.Core/Annuity.cs` | The annuity payment, shared with the pension pot. |
| `LoanPeriodResult.cs` | The result, and how its figures combine in a summary. |
| `tests/InterestEngine.Loan.Tests` | Every repayment type, the term, extra repayments, variable rates, inflation, the conventions, the scenarios, validation, a consistency grid, and a closed-form `LoanOracle` in `TestSupport`. |
