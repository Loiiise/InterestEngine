# InterestEngine.Mortgage

The cost of a Dutch mortgage, month by month:
- one or more loan parts (*leningdelen*), each repaid as an annuity, linearly or interest-only;
- fixed-rate periods with a follow-up rate;
- extra repayments;
- the value of the home, and the equity above the debt (*overwaarde*);
- optionally the mortgage interest deduction (*hypotheekrenteaftrek*) and the imputed rent (*eigenwoningforfait*).

It is always monthly. A mortgage is built from loans: every loan part runs on a `LoanCalculator` (see
[loan.md](loan.md)), and the mortgage adds what makes it a mortgage: the parts on one rate path, the fixed-rate periods,
the home and the taxes. The plan uses it for every mortgage of a home.

## Types

| Type | What it is |
|---|---|
| `MortgageOptions` | The configuration: the main loan part, additional parts, shared rates, the home value, taxes. |
| `MortgagePart` | An additional loan part: `Principal`, `RepaymentType`, `AnnualInterestRate`, `TermInMonths`, `FixedRatePeriodInMonths`, `InterestDeductionMonths`. |
| `MortgageRepaymentType` | `Annuity`, `Linear`, `InterestOnly`. Each part runs as a loan with the `LoanRepaymentType` of the same name; a loan's fixed payment has no counterpart, as Dutch mortgages don't use it. |
| `MortgageCalculator` | The engine for one scenario; built from one `LoanCalculator` per part. |
| `ScenarioMortgageCalculator` | The four scenarios and the random runs, for a range of follow-up rate or inflation. |
| `MortgagePeriodResult` | All parts together in one month, with `Parts` (a `MortgagePartResults`: the `LoanPeriodResult` of every part, the main part first). |

## Options

| Option | Meaning |
|---|---|
| `RepaymentType`, `AnnualInterestRate` | The main loan part: how it is repaid (a `MortgageRepaymentType`), and its agreed rate for its first fixed-rate period. |
| `TermInMonths` | The main part's term: 360 unless set. |
| `FixedRatePeriodInMonths` | The main part's fixed-rate period (*rentevaste periode*): `null` keeps the agreed rate for the whole term, 1 makes the rate variable. |
| `AdditionalParts` | Other loan parts, each with its own principal. |
| `FollowUpAnnualInterestRate` | The rate (*vervolgrente*) a part is fixed at again when a fixed-rate period ends, fixed or a range. `null` fixes each part again at its own agreed rate. |
| `InterestRateConvention` | `Nominal` (annual / 12) unless set, as Dutch lenders charge. Every part converts its rate with it. |
| `AnnualInflationRate` | Per year, effective; `null` is 0 %. |
| `InterestDeductionMonths` | Months, from the first month, in which the main part's interest is deductible. `null` gives 360 for annuity and linear and 0 for interest-only, as for mortgages since 2013; set it for older mortgages or the transitional rules (*overgangsrecht*). |
| `Taxation` | Settles the owner's income tax effect. `null` leaves the mortgage untaxed. |
| `HomeValue`, `HomeValueIndexation` | The value of the home in year 1, and how it changes from year to year (inflation unless set). Reported every month, taxed or not; see "The home" below. |
| `Currency` | The currency of every amount, which every result carries; `EUR` unless set. Every loan part calculates in it. |

The **starting amount is the amount borrowed**: each additional part takes its principal, and the main part takes
the rest.

## How a month goes

- **One rate pick per month.** The calculator picks the follow-up rate and the inflation once per month, as annual
  values, for all parts, so every part sees the same inflation in a random run (see "Engines built from engines" in
  [architecture.md](architecture.md)). It hands each part its annual rate and the inflation, and the part converts them
  with `InterestRateConvention`.
- **Each part pays at the end of every month** as a loan does, recalculated from the debt it still owes:
  - an annuity pays the same while its rate stays the same;
  - a linear part repays its debt divided by the months left, plus interest;
  - an interest-only part pays only interest.
- **The last month of a part's term**, and any month after it, repays everything left.
- **A payment is never negative.** When a negative rate would make it so, the part pays nothing and the negative
  interest lowers the debt.
- **Fixed-rate periods.** A part pays its agreed rate for its first fixed-rate period. After that it is fixed again
  every period, at the follow-up rate of the month the period starts in. In a random run that rate holds for the whole
  period, while inflation moves monthly.
- **`PeriodInput.InterestRate` replaces the follow-up rate of that month,** so only the parts fixed again that month
  take it. `PeriodInput.InflationRate` replaces that month's inflation.
- **Adjustments passed in go to the main part:**
  - a negative adjustment is an extra repayment, a positive one extra borrowing;
  - the payments after it are recalculated, keeping the end of the term.
- **The home value** moves at the start of every year after the first, and every month reports it with the equity.

## The home

- **The value.** `HomeValue` is the value in year 1. At the start of every later year it is multiplied by
  `HomeValueIndexation.Factor` with the inflation of the year before, the calculation's own, so every scenario and
  random run values the home its own way. A home of a plan moves exactly the same way.
  - `Indexation.Inflation` (the default) follows inflation.
  - `Indexation.None` keeps the value.
  - `new Indexation { AnnualIncrease = 0.03m }` grows 3 % a year, whatever the inflation.
  - An `AnnualIncrease` with an `InflationLinkage` grows by more (or less) than that share of inflation, and a
    negative increase lets the value fall.
- **Reported every month, taxed or not.**
  - `HomeValue` is the value of the month's year.
  - `Equity` is the value minus the debt at the end of the month: the equity (*overwaarde*), below zero when the debt
    is the larger (*onderwaarde*).
  - Without a home value, `HomeValue` is 0 and `Equity` is minus the debt.
- **The same value is taxed.** A taxed mortgage charges the imputed rent on it (see Taxes), so it serves as both the
  market value and the WOZ value.
- **In a plan the home counts instead.** A plan mortgage must leave its home value at 0, as the value of its `Home`
  counts (see [plan.md](plan.md)).

Left out:
- growth that doesn't follow inflation can't be a range: `AnnualIncrease` is the same in every scenario and random run,
  and only the part linked to inflation varies;
- the value changes once a year, not every month;
- one value serves as both the market value and the WOZ value.

## Taxes

The interest of every part within its deduction months is reported as `DeductibleInterest` every month, **taxed or
not**, so a calculation that settles the income tax itself, such as the plan, can use it.

With a `Taxation`, the income tax effect is settled in the last month of every tax year:

> `TaxBenefit` = income tax on the own income alone − income tax with the year's deductible interest and the imputed
> rent on the home value that every month of the year reports.

That uses the own-home rules of the calendar year:

- the imputed rent;
- the Wet Hillen deduction when the imputed rent exceeds the interest;
- the maximum deduction rate (*aftrekbeperking*).

The benefit is negative when the imputed rent costs more than the interest saves.

Left out:
- the imputed rent uses the home value of the year itself, where the Dutch rules take the value of a year earlier;
- a non-deductible part doesn't count as a box 3 debt.

## Results

`MortgagePeriodResult` adds to `PeriodResult`. Its balances are the debt still owed, `Interest` is the interest
charged, and `Adjustment` is the adjustments passed in minus the payment.

| Property | Meaning |
|---|---|
| `Payment`, `Repayment` | The month's payment (*bruto maandlast*) and the part of it that repays debt. |
| `TotalPayments`, `TotalRepayments` | Running sums. |
| `Parts` | The `LoanPeriodResult` of every loan part, the main part first. |
| `HomeValue` | The value of the home in the month; 0 without one. Reported taxed or not. |
| `Equity` | `HomeValue` minus the debt (*overwaarde*); below zero when the debt is the larger (*onderwaarde*). |
| `DeductibleInterest` | The interest of the month within the deduction months; reported taxed or not. |
| `ImputedRent`, `ExcessImputedRentDeduction` | In the last month of a tax year, when taxed. |
| `TaxBenefit` | What the mortgage saves in income tax in the year, when taxed. |
| `NetPayment` | `Payment` minus `TaxBenefit` (*netto maandlast*); it differs from `Payment` only in the last month of a tax year. |
| `TotalTaxBenefit`, `TotalNetPayments` | Running sums. |

`InterestRate` is the parts' monthly rates averaged by the debt each had before interest. Amounts paid at the end of
the month, the home value and the equity are deflated at its end.

In a summary of several months (`Summarize`, see [core.md](core.md)):
- the payments, `DeductibleInterest`, `ImputedRent`, `ExcessImputedRentDeduction`, `TaxBenefit` and `NetPayment` are
  summed;
- the running totals, `HomeValue` and `Equity` are the last month's;
- every loan part is summarized as a loan.

The tax figures only show when the span holds the last month of a tax year. The `InterestRate` is compounded over the
months: what one euro of debt cost over the whole span.

## Example

```csharp
var options = new MortgageOptions
{
    RepaymentType = MortgageRepaymentType.Annuity,
    AnnualInterestRate = 0.04m,
    FixedRatePeriodInMonths = 120,
    FollowUpAnnualInterestRate = Rate.Range(0.03m, 0.06m),
    AdditionalParts = [new MortgagePart { Principal = 50_000m, RepaymentType = MortgageRepaymentType.InterestOnly, AnnualInterestRate = 0.045m }],
    Taxation = new Taxation { System = TaxSystemPresets.For(Country.Netherlands, 2026), StartYear = 2026, Income = [new Income { Amount = 70_000m }] },
    HomeValue = 400_000m,
    HomeValueIndexation = new Indexation { AnnualIncrease = 0.02m },   // 2 % a year, whatever the inflation
};

var months = new ScenarioMortgageCalculator(options).CalculatePeriods(startingAmount: 350_000m, periods: 360);
var equityAfterTenYears = months[119].Average.Equity.Real;
```

## Where to look in the code

| Location | What's there |
|---|---|
| `MortgageCalculator.cs` | The monthly loop, the parts and their rates, the home value, and the tax step. |
| `InterestEngine.Loan/LoanCalculator.cs` | The payment of one part (see [loan.md](loan.md)). |
| `MortgagePeriodResult.cs` | The result, and how its figures and parts combine in a summary. |
| `HomeOwnerTax.cs` | The yearly settlement; internal, built on `TaxYear`. It gets the home value from the monthly loop. |
| `tests/InterestEngine.Mortgage.Tests` | Includes `CostExampleTests` (worked cost examples), `HomeValueTests` (the home value on its own, untaxed), `LoanParityTests` (every part equals the standalone loan it describes) and an oracle in `TestSupport`. |
