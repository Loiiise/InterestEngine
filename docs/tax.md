# InterestEngine.Tax

Tax rules and tax calculations:
- an income tax (box 1) with brackets and credits;
- the own home (imputed rent, interest deduction, Wet Hillen, the deduction cap);
- taxes on capital (box 3, or box 2 if you build it), on one pot or on a household's holdings together, lowered by its
  debts;
- the deductible part of a pension contribution;
- a ready-made Dutch system.

The project holds no calculation state and runs nothing over time. The engines call it once a year, and that is
covered at the end of this page.

## The two inputs: a system and a taxation

**`TaxSystem`** is one country's taxes over time. Every rule names the calendar years it applies in (`FromYear`,
`UntilYear`, both optional; see `IYearRange`). So one system holds a whole timeline: the current figures and changes
already decided.

| Member | Meaning |
|---|---|
| `IncomeTax` | Box 1 rules over time; no two may overlap. A year without one has no income tax. |
| `IncomeTaxFromStatePensionAge` | Box 1 from the state pension age; empty means `IncomeTax` applies at every age. |
| `OwnHome` | The own-home rules, on a timeline of their own because the Wet Hillen changes yearly. |
| `Savings`, `Investments`, `RealEstate` | Capital taxes per asset class; these may overlap, and every rule that applies is charged. |
| `Debts` | How debts lower the taxes on capital (`DebtDeduction`), on a timeline; no two may overlap. A year without one counts no debts. |
| `PensionDeductionLimit` | `Func<DeductionLimitContext, decimal>?`, the *jaarruimte* formula, in money of year 1; `null` makes every contribution deductible. |
| `AmountsIndexation` | How every amount of the rules grows from year to year (inflation unless set); rates stay as they are. |
| `IncomeTaxIn(year, atStatePensionAge)`, `OwnHomeIn(year)`, `CapitalTaxes(assetClass)`, `DebtsIn(year)` | Look up the rules that apply. |
| `CapitalTaxOn(year, items, index)` | The taxes on a household's holdings together, minus its debts (see Box 3 below). |
| `Validate(paramName)` | Checks every rule. |
| `TaxSystem.Netherlands` | The Dutch preset (below). Change it with `with`, or build your own. |

Two systems are equal when their rules are: equal rules in the same order in every list, the same deduction limit
formula and the same indexation, also when they were built apart. `IncomeTax` compares its credits the same way.

**`Taxation`** is how one person is taxed in a calculation; every engine takes one.

| Member | Meaning |
|---|---|
| `System` | The `TaxSystem`. |
| `StartYear` | The calendar year of calculation year 1. |
| `Income` | The person's own incomes (`Income`: `Amount` per year in money of year 1, an `Indexation`, `FromYear` / `UntilYear`, and the `Currency` of the amount, `EUR` unless set). Incomes that apply in the same year add up. |
| `StatePensionYear` | The first calendar year at the state pension age; `null` means never. |
| `PensionAccrual` | Pension built up elsewhere each year (factor A), which can lower the deduction limit. |
| `CalendarYear(n)`, `AtStatePensionAge(year)` | Year *n* is `StartYear + n − 1`. |
| `FirstTaxYear()`, `NextTaxYear(year, inflation)` | Create the `TaxYear`s of a calculation (below). |
| `Validate(paramName)` | Checks the taxation and its system. |

**Tax years are calculation years.** Year *n* covers the twelve months from the first period on, and is labelled
calendar year `StartYear + n − 1`; there are no tax years starting mid-year. Every tax is **settled once a year, at the
end of the year's last period**, and a year the calculation doesn't complete isn't settled.

**Amounts are in money of year 1.** Brackets, allowances, credits and incomes grow with their indexation, using the
calculation's own inflation, so each scenario and random run is taxed its own way.

## `TaxYear`: the yearly bookkeeping

A `TaxYear` is one year of a calculation under one `Taxation`. Engines carry it from period to period:
`FirstTaxYear()` at the start, then `NextTaxYear(year, inflationOfTheYearBefore)` at the start of every later year.

| Member | Meaning |
|---|---|
| `Number`, `CalendarYear` | The calculation year and its calendar year. |
| `AmountsIndex` | How far the tax amounts have grown since year 1. |
| `OwnIncome`, `PreviousYearIncome` | The own income of the year, and of the year before (in year 1, its own). |
| `IncomeTax`, `OwnHome` | The rules that apply this year, at the person's age. |
| `PensionDeductionLimit` | The year's limit in money of the year (`null` when there is none), worked out when the year is created: the formula gets this year's and last year's income in money of year 1. |
| `IncomeTaxOn(items)` | The year's income tax on some `IncomeTaxItems`. |
| `DeductibleContributions(total)` | The deductible part of the year's contributions together; several pensions share the limit. |

## Box 1: `IncomeTax`

`IncomeTax` has `Brackets` and `Credits`. `Calculate(items, ownHome, index)` works out one year's tax:

1. **Own-home income.** The imputed rent on `HomeValue` is counted for `OwnHomeMonths` months of the year (all 12 when
   `null`): the brackets apply to the whole value, and the months to the rent they give. Minus the deductible interest,
   that's the net income from the home. When it is positive, the share `ExcessImputedRentDeduction` (Wet Hillen) of it
   is deducted.
2. **Taxable income** = own income + additions − deductions + own-home income.
3. **Brackets.** The brackets are applied to it. When the home gives a deduction, the part that falls in a bracket
   above `MaximumDeductionRate` pays the difference back (*tariefsaanpassing*).
4. **Credits.** Each credit is subtracted on its own basis, never taking the tax below 0.

**The engines tax differences.** The tax an engine causes is the tax *with* its items minus the tax on the own income
alone.

- **`IncomeTaxItems`**, what is taxed, in money of the year:
  - `OwnIncome`;
  - `Additions`, such as taxable payouts;
  - `Deductions`, such as deducted contributions, always at the full rate;
  - `HomeValue`, `DeductibleInterest` and `OwnHomeMonths`.
- **`IncomeTaxResult`**, how the tax came about:
  - `ImputedRent`, `ExcessImputedRentDeduction` and `OwnHomeIncome`;
  - `TaxableIncome`, `DeductionCapSurcharge`, `TaxBeforeCredits`, `Credits` and `Tax`.

**The building blocks:**

- **`Brackets`**: a list of `Bracket(From, Rate)` that starts at 0 and rises, written as a collection expression:
  `[new(0m, 0.3575m), new(38_883m, 0.3756m)]`. `Brackets.Flat(rate)` and `Brackets.Empty` are ready-made.
  `Apply(amount, index)` multiplies every threshold by the index. Brackets are used everywhere a percentage applies to
  parts of an amount.
- **`TaxCredit`**: an `Amount` that builds up or phases out with its `Brackets` (negative rates phase out), on a
  `Basis` of either `TaxableIncome` (algemene heffingskorting) or `OwnIncome` (arbeidskorting), never below 0.
- **`OwnHomeTax`**: `ImputedRent` (brackets on the home value), `ExcessImputedRentDeduction` (the Hillen share, 0–1),
  and `MaximumDeductionRate` (`null` for no cap).

## Box 3: `CapitalTax` and `CapitalTaxPosition`

`CapitalTax` is one rule on one pot. Its `Base` decides what is taxed:

| Base | Taxes | Paid |
|---|---|---|
| `Wealth` | the opening balance above the allowance (old *vermogensbelasting*) | from the pot |
| `DeemedReturn` | `DeemedReturn` brackets on the opening balance above the allowance (box 3 since 2001); with `CounterEvidence` the actual return instead when it is lower | from the pot |
| `ActualReturn` | the year's actual return, including value changes not cashed in (box 3 from 2029), above the allowance | from the pot |
| `RealizedGain` | the gains the year's withdrawals realized at average cost (box 2, or real estate from 2029) | out of the withdrawals |

Its other settings:
- `Allowance`;
- `Brackets`, the tariff;
- `CarryForwardLosses`, with `LossThreshold`, for the last two bases.

Amounts are indexed; losses are carried forward as they are.

**`CapitalTaxPosition`** is the state of the capital taxes on one pot. It is immutable: every change returns a new
position, and it is carried in the engine's results. Over a pot's life it goes:

1. `Open(balance)`: the starting balance counts as cost, so there's no gain yet.
2. Every year: `StartYear(openingBalance, indexFactor)`.
3. Every deposit and withdrawal: `Adjust(amount, balanceBefore)`. A withdrawal sells its share at average cost.
4. At the year end: `SettleHoldings(rules, year, balance)` (paid from the pot, before that moment's withdrawals), then
   `SettleGains(rules, year)`.

`DeferredTax` is the tax still due on gains if everything were withdrawn now.

`AssetClass` (`Savings`, `Investments`, `RealEstate`) picks a pot's rules from the system.

### A household's holdings together: `CapitalTaxOn`

Box 3 counts a taxpayer's capital as one, with one allowance and one tariff, and lowers it by the debts.
`TaxSystem.CapitalTaxOn(year, items, index)` does that for the taxes on holdings (`Wealth`, `DeemedReturn`,
`ActualReturn`) and returns a `CapitalTaxResult`. The taxes on realized gains stay with each pot. The plan uses it once a
year for the household.

**`CapitalTaxItems`**, in money of the year:
- `Holdings`: a `CapitalHolding(AssetClass, CapitalTaxYear)` each, with its opening balance and its return of the year,
  and the `Currency` of those figures (`EUR` unless set; the plan gives its own);
- `Debts`: what the debts owed at the start of the year;
- `DebtInterest`: the interest paid on them during the year;
- `LossesCarriedForward`: those of earlier years.

With C the opening balances of the holdings, D the debts above the threshold and F the allowance:

| Base | Taxes |
|---|---|
| `Wealth` | C − D above F. |
| `DeemedReturn` | Each class's deemed return on its opening balances times k = (C − D − F) / (C − D), minus the debts' deemed return on D times k, and nothing when C − D is F or less. With flat rates that is Dutch box 3 since 2023: the deemed return of the holdings minus that of the debts, over C − D, times C − D − F. With counter-evidence, the returns minus the interest on all debts instead when that is lower. |
| `ActualReturn` | The returns minus the interest on the debts, above F and after the losses carried forward; the part of a loss above the loss threshold is carried forward. |

- **The rules must agree.** The rules on holdings of the asset classes that apply in a year may differ only in their
  deemed return, with at most one per class; otherwise it throws `InvalidOperationException`. A holding of a class
  without such a rule that year doesn't count, as real estate under the bill.
- **One holding without debts** is taxed exactly as `CapitalTax.Calculate` taxes it.
- **Without holdings** the interest on debts is still a loss under the actual return.

**`DebtDeduction`**, a rule of `TaxSystem.Debts`:
- `Threshold` (*schuldendrempel*): the part of the debts that doesn't count against the capital, for `Wealth` and
  `DeemedReturn`. It is indexed, and it doesn't limit the interest that lowers an actual return.
- `DeemedReturn`: the deemed return on the debts above the threshold, for `DeemedReturn` only.

In a year without a debt rule neither the debts nor their interest count. Debts count only in `CapitalTaxOn`: a pot taxed
on its own through a `CapitalTaxPosition` has no debts to set against it.

## The Dutch preset: `TaxSystem.Netherlands`

The figures as known on 20 November 2026, with the changes already decided:

| Area | Rules |
|---|---|
| Box 1 | 35.75 % to €38,883, 37.56 % to €78,426, 49.50 % above; algemene heffingskorting and arbeidskorting. From the state pension age 17.85 % in the first bracket, with its own general credit and the ouderenkorting. |
| Own home | Imputed rent 0.35 %, 2.35 % above €1,350,000; deductions save at most 37.56 %; the Wet Hillen share is 71.867 % in 2026, 4.8 points less each year, and gone from 2041. |
| Box 3 until 2028 | A deemed return of 1.28 % on savings and 6 % on investments and real estate, above €59,357, at 36 %, with counter-evidence. |
| Box 3 from 2029 | The Wet werkelijk rendement as passed by the Tweede Kamer: the actual return on savings and investments, and the realized gain on real estate, above €1,800, at 35.5 % to €60,000 and 38.5 % above; losses above €500 are carried forward. |
| Debts in box 3 | Until 2028 the debts above €3,800 count against the capital, with a deemed return of 2.70 % (provisional); with counter-evidence the interest on all debts lowers the actual return. From 2029 the interest on all debts lowers the actual return, without a threshold. |
| Jaarruimte | 30 % × (min(last year's income, €137,800) − €19,172) − 6.27 × pension accrual, never below 0. |

Left out:
- the unused room of earlier years (*reserveringsruimte*), the cap on tax-free returns of contributions;
- under the bill, the realized gain on real estate keeps an allowance of its own, and debts don't lower it;
- rounding to whole euros, losses carried back;
- other taxes: transfer tax, OZB, the Zvw contribution, dividend tax, gift and inheritance tax;
- fiscal partners outside the plan, which takes a second taxation for them (see [plan.md](plan.md)): for a single
  engine, enter the partner who takes the deductions, and give capital taxes twice the allowance.

Every amount is read in money of the calculation's first year, so for a calculation that starts before 2029, the
amounts of the 2029 rules come out slightly high. Box 2 isn't in the system, because no engine calculates a company.
Build it as a `RealizedGain` capital tax.

## How the engines use it

| Engine | What it uses |
|---|---|
| Compound interest pot | The capital taxes of its `AssetClass` through a `CapitalTaxPosition`; see [compound-interest.md](compound-interest.md). |
| Loan | Nothing on its own: its interest isn't deductible, and a loan alone has nothing for box 3 to lower. In a plan it is a box 3 debt; see [loan.md](loan.md). |
| Mortgage | The interest deduction and imputed rent through `TaxYear.IncomeTaxOn`, against the own income alone, with the imputed rent on the home value the mortgage reports; see [mortgage.md](mortgage.md). |
| Pension | The deduction limit and the payout tax through `TaxYear`, and box 3 on the alternative; see [pension.md](pension.md). |
| Plan | One `IncomeTaxOn` call a year with every pension and the own home together, so they share the brackets. One `CapitalTaxOn` call a year for the household's pots, cash and homes that aren't the own home, minus its loans, loan pots and the mortgages of those homes, paid from cash; each pot's engine keeps only its taxes on realized gains. With a fiscal partner, a `TaxYear` per partner, the own home with whichever partner the two come out lowest, and every capital tax amount doubled, the debt threshold too. See [plan.md](plan.md). |

Outside the plan every engine is taxed on its own: a mortgage and a pension calculated separately don't share brackets,
and every pot has the full allowance.

An `Income` and a `CapitalHolding` say their currency, as they are what an engine hands to the tax calculation. The
amounts of a `TaxSystem` have no currency of their own: they are in euros, as the Dutch preset is. Nothing converts an
income or a holding in another currency yet.

## Where to look in the code

| File | What's in it |
|---|---|
| `TaxSystem.cs`, `TaxSystem.Netherlands.cs` | The system and the preset, with its sources and simplifications in the remarks. |
| `Taxation.cs`, `TaxYear.cs` | The person and the yearly bookkeeping. |
| `IncomeTax.cs` | The box 1 calculation. |
| `CapitalTax.cs`, `CapitalTaxPosition.cs` | Box 3 on one pot. |
| `CapitalTaxItems.cs`, `CapitalHolding.cs`, `DebtDeduction.cs` | Box 3 on a household's holdings and debts together; the calculation itself is `TaxSystem.CapitalTaxOn`. |
| `Validation.cs` | Shared checks. |

The tests in `tests/InterestEngine.Tax.Tests` have the 2026 figures in `TestSupport/Dutch2026.cs`.
