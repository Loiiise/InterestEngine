# InterestEngine.Data

Ready-made tax systems (presets): a JSON file per country, with a version for every year whose figures were published.
`TaxSystemPresets.For(Country.Netherlands, 2026)` gives the `TaxSystem` the engines take, so an engine never needs to
know where its rules came from. For now the files hold the Netherlands, with the figures of 2025 and 2026; the other
countries that use the euro, and the tax the European Union levies on its own staff, follow.

The project depends on Core and Tax only, and no engine depends on it: the engines take a `TaxSystem`, built here or in
code. The Runner uses it for its defaults and for the rules a page can pick.

## The presets: `TaxSystemPresets`

| Member | Meaning |
|---|---|
| `Countries` | The countries with figures, in the order of `Country`. |
| `Years(country)` | The calendar years with a version of a country's figures, oldest first; none for a country without figures. |
| `For(country, year)` | The tax system in force in a calendar year (below), the same instance every time. |
| `Newest(country)` | The system of the newest figures. |
| `Version(country, year)` | The version `For` finds, described: its year, the date its figures were known on, its sources, notes and what it leaves out, and its rules as plain values, a copy of their own for every call. |

`Country` holds the members of the European Union that use the euro, Bulgaria included since 2026, and
`EuropeanUnion`, for the tax on the salaries of the Union's own staff. The members with a currency of their own come with
other currencies.

### Versions are snapshots

A version holds the figures of its year, with the changes already decided for later years, as known on its `KnownOn`.
The version of 2026, for example, has the Wet Hillen shrinking every year until 2041 and the new box 3 from 2029.

The versions stay apart, rather than joined into one long timeline of every year's own figures, because the amounts of a
`TaxSystem` are read in money of the first year of a calculation and follow its indexation from there. The figures of
2025 in money of 2025, followed by those of 2026 in money of 2026 and indexed again on top, would count the rise in
prices twice. A year in which nothing changed needs no version of its own.

`For(country, year)` finds the newest version from that year or before it:

| Asked for | Gets, with versions of 2025 and 2026 |
|---|---|
| 2025 | the version of 2025 |
| 2026, 2030, 2100 | the version of 2026: the newest, whose rules already hold what's decided for later years |
| 2024 | `ArgumentOutOfRangeException`: there are no figures that early, and later ones would mislead |

A country without figures gives an `ArgumentException`, and an undefined `Country` an `ArgumentOutOfRangeException`.
Amounts from before a country used the euro are converted at its fixed conversion rate, which is exact.

## The files

They're in `TaxSystems/Countries/`, one per country, named after its `Country` value: `Netherlands.json`. They're part of
the assembly, so the tests, the Runner and the website all have them without fetching anything. A country's file is read
the first time it's asked for, with JSON code generated at compile time, as the website runs everything compiled ahead
of time in WebAssembly, where reflection is out. Every version is built into a `TaxSystem` once.

```json
{
  "country": "Netherlands",
  "versions": [
    {
      "year": 2026,
      "knownOn": "2026-11-20",
      "sources": [ { "title": "Belastingdienst: Fiscale informatie 2026, belastingberekening", "url": "https://www.belastingdienst.nl/…" } ],
      "notes": [ { "en": "Box 1: 35.75 % up to €38,883, …", "nl": "Box 1: 35,75 % tot € 38.883, …" } ],
      "leftOut": [ { "en": "The unused room of earlier years (reserveringsruimte), …", "nl": "De reserveringsruimte, …" } ],
      "rules": {
        "incomeTax": [ {
          "brackets": [ { "from": 0, "rate": 0.3575 }, { "from": 38883, "rate": 0.3756 }, { "from": 78426, "rate": 0.495 } ],
          "credits": [ { "name": "Algemene heffingskorting", "basis": "TaxableIncome", "amount": 3115, "brackets": [ … ] }, … ]
        } ],
        "ownHome": [ { "untilYear": 2026, "imputedRent": [ … ], "excessImputedRentDeduction": 0.71867, "maximumDeductionRate": 0.3756 }, … ],
        "savings": [ { "untilYear": 2028, "base": "DeemedReturn", "allowance": 59357, … }, { "fromYear": 2029, "base": "ActualReturn", … } ],
        "debts": [ { "untilYear": 2028, "threshold": 3800, "deemedReturn": 0.027 }, { "fromYear": 2029 } ],
        "pensionDeductionLimit": { "basis": "PreviousYearIncome", "rate": 0.30, "incomeCap": 137800, "franchise": 19172, "accrualFactor": 6.27 },
        "amountsIndexation": { "annualIncrease": 0, "inflationLinkage": 1 }
      }
    }
  ]
}
```

- **Written as the Runner writes settings**: names in camelCase, choices by name. A property the format doesn't have is
  refused, so a typing error in a file shows up in the tests instead of quietly dropping a rule. Comments and trailing
  commas are allowed.
- **The rules mirror `TaxSystem`** field by field (see [tax.md](tax.md)), so the engines see nothing new. Credits,
  contributions and deductions also have a `name`, such as *Arbeidskorting*, which is only for showing them.
- **Notes** say what a version holds and what it approximates, and **leftOut** what it leaves out, in English and in
  Dutch where there's a Dutch text (`LocalizedText.In(language)` gives the English otherwise). Every version names its
  sources.
- **The tests read every file**: each version loads, passes the engines' own validation, has a date, sources and
  English notes, and builds the same rules from its plain values as `For` gives.

## The rules as plain values: `TaxSystemData`

A file holds `TaxSystemData`, and so does a preset of one's own on the website: plain values that can be changed and
can hold any combination, also one the engines would reject, such as a bracket that doesn't yet start above the one
before it while it's being typed. A class per kind of rule mirrors the engine's record (`IncomeTaxData`,
`TaxCreditData`, `SocialContributionData`, `IncomeDeductionData`, `BracketData`, `OwnHomeData`, `CapitalTaxData`,
`DebtDeductionData`, `IndexationData`).

- **`ToTaxSystem()`** builds the engines' system from a copy of every value and checks it with `TaxSystem.Validate`, so
  changing the data afterwards doesn't change a system already built. It throws an `ArgumentException` for anything the
  engines would reject, and a missing list or rule.
- **`Copy()`** gives lists and rules of their own, to edit without changing the original. `Version` hands out a copy, so
  the presets themselves can't be changed.
- **New data is a blank system**: no rules at all, with amounts that follow prices, so nothing is taxed until rules are
  added.

### The pension deduction limit as a formula

`TaxSystem.PensionDeductionLimit` is a lambda, which a file can't hold and a form can't edit. `PensionDeductionData` is a
formula that covers the Dutch jaarruimte and the limits of other countries:

limit = `Amount` + `Rate` × max(0, min(income, `IncomeCap`) − `Franchise`) − `AccrualFactor` × the pension built up
elsewhere, kept between `Minimum` and `Maximum`.

| Field | Jaarruimte 2026 | Meaning |
|---|---|---|
| `Basis` | last year's income | which income counts: `Income` (this year's) or `PreviousYearIncome` |
| `IncomeCap` | €137,800 | the most income that counts (aftoppingsgrens); `null` counts all of it |
| `Franchise` | €19,172 | the part of the income that doesn't count (AOW-franchise) |
| `Rate` | 30 % | the share of what's left |
| `AccrualFactor` | 6.27 | times the pension built up elsewhere each year (factor A), subtracted |
| `Amount` | €0 | a fixed part: a fixed limit elsewhere is an amount alone |
| `Minimum`, `Maximum` | €0, none | bounds; the limit is never below the minimum, so never negative |

No formula means every contribution is deductible, as a `null` limit does; a country without the deduction has a
formula that gives 0. `ToTaxSystem()` turns the formula into the lambda from a copy of its values.

Two systems built apart from the same data aren't equal when they have a deduction limit, because their limits are two
different delegates. Nothing needs them to be: the presets give one instance per version, and a calculation that needs
the same system twice, such as a plan with a fiscal partner, should build it once.

## The Dutch versions

| | 2025 (known on 1 January 2025) | 2026 (known on 20 November 2026) |
|---|---|---|
| Box 1 | 35.82 % to €38,441, 37.48 % to €76,817, 49.50 % above; algemene heffingskorting (€3,068) and arbeidskorting. From the state pension age 17.92 % in the first bracket, with its own general credit and the ouderenkorting. | 35.75 % to €38,883, 37.56 % to €78,426, 49.50 % above; algemene heffingskorting (€3,115) and arbeidskorting. From the state pension age 17.85 % in the first bracket, with its own general credit and the ouderenkorting. |
| Own home | Imputed rent 0.35 %, 2.35 % above €1,330,000; deductions save at most 37.48 %; the Wet Hillen share is 76.667 %, 3⅓ points less each year, and gone from 2048, as decided then. | Imputed rent 0.35 %, 2.35 % above €1,350,000; deductions save at most 37.56 %; the Wet Hillen share is 71.867 %, 4.8 points less each year under the Belastingplan 2026, and gone from 2041. |
| Box 3 | A deemed return of 1.37 % on savings and 5.88 % on investments and real estate, above €57,684, at 36 %, with counter-evidence: the final figures, set after the year. No new box 3 had been decided, so these rules go on in later years. | Until 2028 a deemed return of 1.28 % (provisional) on savings and 6 % on investments and real estate, above €59,357, at 36 %, with counter-evidence. From 2029 the Wet werkelijk rendement as passed by the Tweede Kamer: the actual return on savings and investments, and the realized gain on real estate, above €1,800, at 35.5 % to €60,000 and 38.5 % above; losses above €500 are carried forward. |
| Debts in box 3 | The debts above €3,800 count against the capital, with a deemed return of 2.70 %. | Until 2028 the debts above €3,800 count, at 2.70 % (provisional); from 2029 the interest on all debts lowers the actual return, without a threshold. |
| Jaarruimte | 30 % × (min(last year's income, €137,800) − €18,475) − 6.27 × pension accrual, never below 0. | The same with a franchise of €19,172. |

The version of 2026 is the preset `InterestEngine.Tax` used to build in code, rule for rule; a test compares the two.
In the Netherlands the national insurance contributions are part of the rates of box 1, so neither version has social
contributions or income deductions.

Left out of both:
- the unused room of earlier years (*reserveringsruimte*), and the cap on contributions that come back tax-free;
- the arbeidskorting from the state pension age, also for someone who still works, and the lower imputed rent for homes
  under €75,000;
- under the bill, the realized gain on real estate keeps an allowance of its own, and debts don't lower it;
- box 2, which no engine needs: build it as a `RealizedGain` capital tax;
- rounding to whole euros, losses carried back, and other taxes: transfer tax, OZB, the Zvw contribution, dividend tax,
  gift and inheritance tax;
- fiscal partners outside the plan (see [plan.md](plan.md)).

Every amount is read in money of the calculation's first year, so for a calculation that starts before 2029, the
amounts of the 2029 rules come out slightly high.

## Left out

- The other countries that use the euro, and the tax on the EU's own staff: their files come next, as far back as
  complete figures go.
- Countries with a currency of their own: they come with other currencies.
- Older Dutch versions than 2025.

## Where to look in the code

`src/InterestEngine.Data/`:

| Location | What's there |
|---|---|
| `Country.cs` | The countries. |
| `TaxSystems/TaxSystemPresets.cs` | The presets: finding versions, reading files, building each system once. |
| `TaxSystems/TaxSystemFile.cs` | The format of a file, and its generated JSON code. |
| `TaxSystems/TaxSystemVersion.cs`, `TaxSource.cs`, `LocalizedText.cs` | A version described, its sources and its notes. |
| `TaxSystems/TaxSystemData.cs` | The rules as plain values, `ToTaxSystem()` and `Copy()`. |
| `TaxSystems/PensionDeductionData.cs` | The deduction limit as a formula. |
| `TaxSystems/Countries/` | The files. |

The tests in `tests/InterestEngine.Data.Tests` check every file and version, the Dutch figures of both years against
the rules written out in `TestSupport` (`Dutch2025`, and `Dutch2026` shared with the Tax tests), and the version of 2026
against the old preset (`Preset2026`).
