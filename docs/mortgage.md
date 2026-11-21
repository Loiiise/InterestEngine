# InterestEngine.Mortgage

The cost of a Dutch mortgage, month by month:
- one or more loan parts (*leningdelen*), each repaid as an annuity, linearly or interest-only;
- fixed-rate periods with a follow-up rate;
- extra repayments;
- optionally the mortgage interest deduction (*hypotheekrenteaftrek*) and the imputed rent (*eigenwoningforfait*).

It is always monthly. The plan uses it for every mortgage of a home.

## Types

| Type | What it is |
|---|---|
| `MortgageOptions` | The configuration: the main loan part, additional parts, shared rates, taxes. |
| `MortgagePart` | An additional loan part: `Principal`, `RepaymentType`, `AnnualInterestRate`, `TermInMonths`, `FixedRatePeriodInMonths`, `InterestDeductionMonths`. |
| `RepaymentType` | `Annuity`, `Linear`, `InterestOnly`. |
| `MortgageCalculator` | The engine for one scenario; built from one internal `MortgagePartCalculator` per part. |
| `ScenarioMortgageCalculator` | The four scenarios and the random runs, for a range of follow-up rate or inflation. |
| `MortgagePeriodResult` | All parts together in one month, with `Parts` (a `MortgagePartResults`: the main part first). |
| `MortgagePartPeriodResult` | One part in one month. |

## Options

| Option | Meaning |
|---|---|
| `RepaymentType`, `AnnualInterestRate` | The main loan part: how it is repaid, and its agreed rate for its first fixed-rate period. |
| `TermInMonths` | The main part's term: 360 unless set. |
| `FixedRatePeriodInMonths` | The main part's fixed-rate period (*rentevaste periode*): `null` keeps the agreed rate for the whole term, 1 makes the rate variable. |
| `AdditionalParts` | Other loan parts, each with its own principal. |
| `FollowUpAnnualInterestRate` | The rate (*vervolgrente*) a part is fixed at again when a fixed-rate period ends, fixed or a range. `null` fixes each part again at its own agreed rate. |
| `InterestRateConvention` | `Nominal` (annual / 12) unless set, as Dutch lenders charge. |
| `AnnualInflationRate` | Per year, effective; `null` is 0 %. |
| `InterestDeductionMonths` | Months, from the first month, in which the main part's interest is deductible. `null` gives 360 for annuity and linear and 0 for interest-only, as for mortgages since 2013; set it for older mortgages or the transitional rules (*overgangsrecht*). |
| `Taxation` | Settles the owner's income tax effect. `null` leaves the mortgage untaxed. |
| `HomeValue`, `HomeValueIndexation` | The home value (WOZ) in year 1 for the imputed rent, and how it grows (inflation unless set). |

The **starting amount is the amount borrowed**: each additional part takes its principal, and the main part takes
the rest.

## How a month goes

- **One rate pick per month.** The calculator picks the follow-up rate and the inflation once per month, for all
  parts, so every part sees the same inflation in a random run (see "Engines built from engines" in
  [architecture.md](architecture.md)).
- **Each part pays at the end of every month**, recalculated from the debt it still owes:
  - an annuity pays the same while its rate stays the same;
  - a linear part repays principal / term every month, plus interest;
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

## Taxes

The interest of every part within its deduction months is reported as `DeductibleInterest` every month, **taxed or
not**, so a calculation that settles the income tax itself, such as the plan, can use it.

With a `Taxation`, the income tax effect is settled in the last month of every tax year:

> `TaxBenefit` = income tax on the own income alone − income tax with the year's deductible interest and the imputed
> rent on the home value.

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
| `Parts` | The result of every loan part. |
| `DeductibleInterest` | The interest of the month within the deduction months; reported taxed or not. |
| `ImputedRent`, `ExcessImputedRentDeduction` | In the last month of a tax year, when taxed. |
| `TaxBenefit` | What the mortgage saves in income tax in the year, when taxed. |
| `NetPayment` | `Payment` minus `TaxBenefit` (*netto maandlast*); it differs from `Payment` only in the last month of a tax year. |
| `TotalTaxBenefit`, `TotalNetPayments` | Running sums. |

`InterestRate` is the parts' monthly rates averaged by the debt each had before interest. Amounts paid at the end of
the month are deflated at its end.

## Example

```csharp
var options = new MortgageOptions
{
    RepaymentType = RepaymentType.Annuity,
    AnnualInterestRate = 0.04m,
    FixedRatePeriodInMonths = 120,
    FollowUpAnnualInterestRate = Rate.Range(0.03m, 0.06m),
    AdditionalParts = [new MortgagePart { Principal = 50_000m, RepaymentType = RepaymentType.InterestOnly, AnnualInterestRate = 0.045m }],
    Taxation = new Taxation { System = TaxSystem.Netherlands, StartYear = 2026, Income = [new Income { Amount = 70_000m }] },
    HomeValue = 400_000m,
};

var months = new ScenarioMortgageCalculator(options).CalculatePeriods(startingAmount: 350_000m, periods: 360);
```

## Where to look in the code

| Location | What's there |
|---|---|
| `MortgageCalculator.cs` | The monthly loop, the parts, the rates and the tax step. |
| `MortgagePartCalculator.cs` | The payment of one part. |
| `HomeOwnerTax.cs` | The yearly settlement; internal, built on `TaxYear`. |
| `tests/InterestEngine.Mortgage.Tests` | Includes `CostExampleTests` (worked cost examples) and an oracle in `TestSupport`. |
