# InterestEngine.Tax

Tax rules and tax calculations:
- an income tax (box 1) with brackets and credits, and the social contributions and deductions that follow from the own
  income, where a country has them;
- the own home (imputed rent, interest deduction, Wet Hillen, the deduction cap);
- taxes on capital (box 3, or box 2 if you build it), on one pot or on a household's holdings, each tax over the kinds
  of capital it covers, lowered by its debts where they count;
- the deductible part of a pension contribution.

The ready-made systems, the Dutch one among them, are presets in `InterestEngine.Data` (see [data.md](data.md)). The
project holds no calculation state and runs nothing over time. The engines call it once a year, and that is covered at
the end of this page.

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
| `CapitalTaxOn(year, items, index)` | The taxes on a household's holdings: each rule over the classes it covers, rules alike across the classes as one tax, minus its debts (see below). |
| `Validate(paramName)` | Checks every rule. |

A ready-made system comes from `TaxSystemPresets.For(Country.Netherlands, 2026)` (see [data.md](data.md)). Change it with
`with`, or build your own.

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

`IncomeTax` has `Brackets` and `Credits`, and, where a country has them, `Contributions` and `IncomeDeductions`.
`Calculate(items, ownHome, index)` works out one year's tax:

1. **Contributions and income deductions.** The social contributions are charged on the own income, and the deductions
   that follow from it are worked out.
2. **Own-home income.** The imputed rent on `HomeValue` is counted for `OwnHomeMonths` months of the year (all 12 when
   `null`): the brackets apply to the whole value, and the months to the rent they give. Minus the deductible interest,
   that's the net income from the home. When it is positive, the share `ExcessImputedRentDeduction` (Wet Hillen) of it
   is deducted.
3. **Taxable income** = own income + additions − deductions − the deductible share of the contributions − the income
   deductions + own-home income.
4. **Brackets.** The brackets are applied to it. When the home gives a deduction, the part that falls in a bracket
   above `MaximumDeductionRate` pays the difference back (*tariefsaanpassing*).
5. **Credits.** Each credit is subtracted on its own basis, never taking the tax below 0. Credits never take off the
   contributions.
6. **Contributions.** They're added: the tax returned includes them, so the income left after taxes comes out right.

**The engines tax differences.** The tax an engine causes is the tax *with* its items minus the tax on the own income
alone. The contributions and the income deductions follow from the own income alone, so they cancel out of that
difference; through the taxable income they lower, they still decide the bracket a deduction falls in.

**Why contributions are here.** In the Netherlands the national insurance contributions (*premies volksverzekeringen*)
are part of the rates of box 1. Elsewhere they're separate, and in most countries they're deducted before the income
tax, as a fixed allowance for the costs of work is. Without them a German single person on €50,000 gross would pay about
€10,750 income tax instead of about €7,000, and a plan's net income would come out some €7,000 a year too high.
Contributions on pension payouts and benefits are left out.

- **`IncomeTaxItems`**, what is taxed, in money of the year:
  - `OwnIncome`;
  - `Additions`, such as taxable payouts;
  - `Deductions`, such as deducted contributions, always at the full rate;
  - `HomeValue`, `DeductibleInterest` and `OwnHomeMonths`.
- **`IncomeTaxResult`**, how the tax came about:
  - `ImputedRent`, `ExcessImputedRentDeduction` and `OwnHomeIncome`;
  - `Contributions` (all of them, also the part that isn't deductible) and `IncomeDeductions`;
  - `TaxableIncome`, `DeductionCapSurcharge`, `TaxBeforeCredits`, `Credits` and `Tax`, contributions included.

**The building blocks:**

- **`Brackets`**: a list of `Bracket(From, Rate)` that starts at 0 and rises, written as a collection expression:
  `[new(0m, 0.3575m), new(38_883m, 0.3756m)]`. `Brackets.Flat(rate)` and `Brackets.Empty` are ready-made.
  `Apply(amount, index)` multiplies every threshold by the index. Brackets are used everywhere a percentage applies to
  parts of an amount.
- **`TaxCredit`**: an `Amount` that builds up or phases out with its `Brackets` (negative rates phase out), on a
  `Basis` of either `TaxableIncome` (algemene heffingskorting) or `OwnIncome` (arbeidskorting), never below 0.
- **`OwnHomeTax`**: `ImputedRent` (brackets on the home value), `ExcessImputedRentDeduction` (the Hillen share, 0–1),
  and `MaximumDeductionRate` (`null` for no cap).
- **`SocialContribution`**: `Brackets` on the own income, each rate from 0 to 1, with a ceiling as a bracket at 0 %
  (`[new(0m, 0.093m), new(96_600m, 0m)]`), and the `DeductibleShare` (0–1) that lowers the taxable income.
- **`IncomeDeduction`**: an `Amount` plus `Brackets` on the own income (negative rates phase it out), never more than the
  own income, such as a fixed allowance for the costs of work or a share of the salary up to a cap. It's for what follows
  from the income itself, not for what someone spends, such as gifts.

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

`TaxSystem.CapitalTaxOn(year, items, index)` taxes what a household's holdings hold in a year, for the taxes on holdings
(`Wealth`, `DeemedReturn`, `ActualReturn`), and returns a `CapitalTaxResult`. The taxes on realized gains stay with each
pot. The plan uses it once a year for the household.

Every rule on holdings that applies in the year taxes the holdings of the classes that have it, with its own allowance
and tariff. Rules of different classes that are alike apart from their deemed return are one tax over those classes
together: box 3 counts a taxpayer's capital as one, with one allowance and one tariff, and lowers it by the debts. Other
rules are taxes of their own, because most countries tax their kinds of capital apart: Belgium, for instance, charges 15
% on the interest of savings above an allowance, and a tax on the value of a securities account above a million. The
rules are taken by class and then in list order, and a rule joins the first tax it is alike with that has no rule of its
class yet, so a class with two rules pays two taxes. What the tariffs applied to and the taxes add up.

**`CapitalTaxItems`**, in money of the year:
- `Holdings`: a `CapitalHolding(AssetClass, CapitalTaxYear)` each, with its opening balance and its return of the year,
  and the `Currency` of those figures (`EUR` unless set; the plan gives its own);
- `Debts`: what the debts owed at the start of the year;
- `DebtInterest`: the interest paid on them during the year;
- `LossesCarriedForward`: those of earlier years.

For each tax, with C the opening balances of the holdings of its classes, D the debts above the threshold and F the
allowance:

| Base | Taxes |
|---|---|
| `Wealth` | C − D above F. |
| `DeemedReturn` | Each class's deemed return on its opening balances times k = (C − D − F) / (C − D), minus the debts' deemed return on D times k, and nothing when C − D is F or less. With flat rates that is Dutch box 3 since 2023: the deemed return of the holdings minus that of the debts, over C − D, times C − D − F. With counter-evidence, the returns minus the interest on all debts instead when that is lower. |
| `ActualReturn` | The returns minus the interest on the debts, above F and after the losses carried forward; the part of a loss above the loss threshold is carried forward. |

- **Where debts count, the rules must agree.** Debts count against capital taxed as one, so in a year with a debt rule
  the rules on holdings may differ only in their deemed return, with at most one per class; otherwise it throws
  `InvalidOperationException`.
- **One pool of losses.** A household keeps one amount of losses carried forward, so at most one tax in a year may carry
  losses forward, or it throws `InvalidOperationException`. The losses go to that tax, or else to the first one.
- A holding of a class without a rule on holdings that year doesn't count, as real estate under the bill.
- **One holding without debts** is taxed exactly as `CapitalTax.Calculate` taxes it.
- **Without holdings** the interest on debts is still a loss under the actual return.

**`DebtDeduction`**, a rule of `TaxSystem.Debts`:
- `Threshold` (*schuldendrempel*): the part of the debts that doesn't count against the capital, for `Wealth` and
  `DeemedReturn`. It is indexed, and it doesn't limit the interest that lowers an actual return.
- `DeemedReturn`: the deemed return on the debts above the threshold, for `DeemedReturn` only.

In a year without a debt rule neither the debts nor their interest count. Debts count only in `CapitalTaxOn`: a pot taxed
on its own through a `CapitalTaxPosition` has no debts to set against it.

## The Dutch rules

The Dutch system is a preset of `InterestEngine.Data`, with a version for every year from 2001 to 2026: see
[data.md](data.md) for the figures, the changes already decided (the Wet Hillen until 2041, the new box 3 from 2029)
and what they leave out. Box 2 isn't in it, because no engine calculates a company; build it as a `RealizedGain`
capital tax.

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
amounts of a `TaxSystem` have no currency of their own: they are in euros, as every preset is. Nothing converts an
income or a holding in another currency yet.

## Where to look in the code

| File | What's in it |
|---|---|
| `TaxSystem.cs` | The system. The ready-made ones are in `InterestEngine.Data` (see [data.md](data.md)). |
| `Taxation.cs`, `TaxYear.cs` | The person and the yearly bookkeeping. |
| `IncomeTax.cs` | The box 1 calculation. |
| `SocialContribution.cs`, `IncomeDeduction.cs` | The contributions and the deductions that follow from the own income. |
| `CapitalTax.cs`, `CapitalTaxPosition.cs` | Box 3 on one pot. |
| `CapitalTaxItems.cs`, `CapitalHolding.cs`, `DebtDeduction.cs` | A household's holdings and debts for its capital taxes; the calculation itself is `TaxSystem.CapitalTaxOn`. |
| `Validation.cs` | Shared checks. |

The tests in `tests/InterestEngine.Tax.Tests` have the 2026 figures in `TestSupport/Dutch2026.cs`.
