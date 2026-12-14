# InterestEngine.Data

Ready-made tax systems (presets): a JSON file per country, with a version for every year whose figures were published.
`TaxSystemPresets.For(Country.Netherlands, 2026)` gives the `TaxSystem` the engines take, so an engine never needs to
know where its rules came from. The files hold the 21 members of the European Union that use the euro, each with a
version for every year from its first euro year, or from the first year its complete figures go back to, and the tax the
European Union levies on its own staff (see [Coverage](#coverage)).

The project depends on Core and Tax only, and no engine depends on it: the engines take a `TaxSystem`, built here or in
code. The Runner uses it for its defaults and for the rules a page can pick, and the console app for the rules `--tax`
names. The project also holds the history of inflation and interest rates, described in [rates.md](rates.md).

Every version names the sources its figures were read from; [../DATA-SOURCES.md](../DATA-SOURCES.md) gives the
overview of what those sources are and what they ask of anyone who reuses the figures.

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

| Asked for | Gets, with the Dutch versions of 2001 to 2026 |
|---|---|
| 2001, 2015, 2025 | the version of that year |
| 2026, 2030, 2100 | the version of 2026: the newest, whose rules already hold what's decided for later years |
| 2000 | `ArgumentOutOfRangeException`: there are no figures that early, and later ones would mislead |

A country without figures gives an `ArgumentException`, and an undefined `Country` an `ArgumentOutOfRangeException`.
Amounts from before a country used the euro are converted at its fixed conversion rate, which is exact.

## The files

They're in `TaxSystems/Countries/`, one per country, named after its `Country` value: `Netherlands.json`. They're part of
the assembly, so the tests, the Runner, the website and the console app all have them without fetching anything. A
country's file is read the first time it's asked for, with JSON code generated at compile time, as the website and the
console app run everything compiled ahead of time, in WebAssembly and as a native program, where reflection is out.
Every version is built into a `TaxSystem` once.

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
  English notes, builds the same rules from its plain values as `For` gives, and can tax a household's holdings in a
  plan. Every version from 2000 to 2025 is also compared with OECD's own calculation, or with published examples for
  the countries OECD doesn't cover (see [Coverage](#coverage)).

## The rules as plain values: `TaxSystemData`

A file holds `TaxSystemData`, and so does a tax setting of a settings file (see [runner.md](runner.md#tax-settings)):
plain values that can be changed and can hold any combination, also one the engines would reject, such as a bracket
that doesn't yet start above the one before it while it's being typed. A class per kind of rule mirrors the engine's
record (`IncomeTaxData`, `TaxCreditData`, `SocialContributionData`, `IncomeDeductionData`, `BracketData`, `OwnHomeData`,
`CapitalTaxData`, `DebtDeductionData`, `IndexationData`).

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

The versions of 2001 to 2024 have the shape of the box system of their year: box 1 with the national insurance premiums
in its brackets, its own rates from the state pension age and the heffingskortingen of that year; the WW premium
employees paid until 2008; the own home with the imputed rent and, until 2018, the full deduction of the excess (*Wet
Hillen*), and the deduction cap from 2014; box 3 at a deemed return of 4 % taxed at 30 % until 2016, a deemed return
rising with the capital from 2017, and the savings, other assets and debts of the bridging law in 2023 and 2024; and the
jaarruimte of each year. The two newest versions:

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

## Coverage

Every country goes back to the first year it used the euro (1999 for the founding members, later for the countries that
joined after), or to the first year its complete figures can be established from reliable sources, with a version for
every year to 2026. The figures of earlier years are indicative: they show
the taxes of their time, without being exact to the cent. A version holds every part of the rules for its year; where
the own home, a capital tax or the pension deduction of an earlier year couldn't be sourced and wasn't known to have
changed, it carries over from the next year, as the notes say.

| Country | Years | Why it starts there | Against OECD |
|---|---|---|---|
| Austria | 2005–2026 | the tariff and the tax on the 13th and 14th salary of 2000–2004 couldn't be rebuilt from the law | to the euro, at most 0.11 % off |
| Belgium | 1999–2026 | the start of the euro | to the euro, 2000–2025 |
| Bulgaria | 2026 | its first euro year | six payroll calculators' examples, to the euro |
| Croatia | 2023–2026 | its first euro year | two published examples, to the euro |
| Cyprus | 2008–2026 | its first euro year | seven published examples, within €2 |
| Estonia | 2011–2026 | its first euro year | to the euro |
| European Union | 1999–2026 | the start of the euro | three salary examples from the Commission's careers site, within 0.3 % (2026) |
| Finland | 2000–2026 | 1999 wasn't researched; the complete figures start from the 2000 act | within €8, the state minimum tax |
| France | 1999–2026 | the start of the euro | within €2, except 2001 |
| Germany | 2000–2026 | before 2009 every health fund set its own rate, and no reliable average exists before 2000 | within €3 |
| Greece | 2001–2026 | its first euro year | within 0.47 %: OECD counts the discount for paying electronically |
| Ireland | 2000–2026 | 1999's PRSI and health contribution weren't sourced | within 0.20 % |
| Italy | 1999–2026 | the start of the euro | within 0.11 %; 2003–2004 at the highest wage and 2024 at the average wage are known gaps |
| Latvia | 2014–2026 | its first euro year | to the euro |
| Lithuania | 2015–2026 | its first euro year | to the euro |
| Luxembourg | 1999–2026 | the start of the euro | within 0.05 % in 22 of 26 years; 2011 and 2023 are known gaps |
| Malta | 2008–2026 | its first euro year | Eurostat's net earnings: to the euro 2008–2023; 2024–2025 at the lowest wage is a known gap |
| Netherlands | 2001–2026 | before 2001, under the Wet IB 1964, not every part could be sourced | to the euro 2006–2025; 2001–2005 at the lowest wage and 2004 are known gaps |
| Portugal | 2000–2026 | the 1999 tariff survives only without its year | to the euro, except 2016–2017, within 0.26 % |
| Slovakia | 2009–2026 | its first euro year | within €3 |
| Slovenia | 2007–2026 | its first euro year | to the euro |
| Spain | 1999–2026 | the start of the euro | to the euro 2000–2016, within 0.32 % since |

**The comparison with OECD.** OECD Taxing Wages calculates the income tax and employee contributions of a single person
without children at 67, 100 and 167 % of the average wage, every year since 2000, independently of these files. The
tests take each version of those years, apply its income tax to OECD's wage, and want OECD's total within half a percent
of the wage. The table (`TestSupport/TaxingWages.csv`) also holds what depends on the person or the employer rather than
on the tax system: the occupational pension contribution of OECD's Dutch worker (from 2006), the Dutch employer's refund
of the Zvw contribution (2006–2012), the German inflation bonus (2023–2024) and energy allowance (2022). The rest is a
known gap, listed with its reason in `TestSupport/KnownGaps.cs`: where OECD departs from the law or counts what the
format can't hold.

**Published examples.** OECD doesn't cover Bulgaria, Croatia, Cyprus and Malta. They are compared, within the same half
percent, with worked examples others published (`TestSupport/PublishedExamples.csv`): the income tax plus employee
contributions of a single employee on a gross wage, from payroll calculators (Bulgaria), an accountancy journal and the
government's investment agency (Croatia, both in Zagreb), advisers' and consultancies' pages (Cyprus, mostly computed
from the same published rules, so a thinner check) and Eurostat's net earnings at 67, 100 and 167 % of the average wage,
from the same tax-benefit model as OECD's (Malta). The EU staff tax is compared with the net salaries the Commission's
careers site publishes. Examples the research adjusted itself are left out, and so are an EU agency's salary examples
that disagree with the Commission's without explanation.

- **France 2001**: OECD leaves out the 5 % cut of the 2001 tax, voted afterwards in August 2002.
- **Italy 2003–2004**, at the highest wage: OECD counts a further employee credit of about €235 that no source
  confirmed. **2024**, at the average wage: the contribution cut ended abruptly above €35,000; a contribution can't
  exceed 100 %, so the format spreads the cliff over about €2,100, and OECD's average wage of €35,360 falls inside it.
- **Luxembourg 2011** (and, within the margin, 2015–2016): OECD charges the crisis contribution (the IEBT) on the whole
  wage, where the law exempts the minimum wage. **2023**: OECD counts one month of the crédit d'impôt conjoncture, which
  the law grants for every month.
- **Malta 2024–2025**, at the lowest wage: Eurostat's figures are about 1 % below the file's tax, unexplained; Eurostat
  marks both years as a break in series.
- **The Netherlands 2001–2005**, at the lowest wage: OECD counts the ziekenfonds premium of employees below its wage
  limit, and a contribution can't stop above an income, so the versions leave health premiums out, as from 2006 on.
  **2004**: OECD charges the premiums up to the ceiling of 2005.

**What each country approximates**, as its notes say:

- **Austria:** the 13th and 14th salary, taxed at 6 %, as a seventh of the wage outside the tariff, exact for special
  payments of exactly a seventh; the contribution rates before 2016 and most ceilings as OECD's figures imply them; no
  own-home rule; dividends and gains before 2012 untaxed, as the speculation tax and the dividend tax can't be told
  apart from the return; amounts indexed only from 2023, when cold progression ended.
- **Belgium:** a single taxpayer in Brussels, with OECD's average municipal surcharge; 1999 indexed between 1998 and
  2000; the own home before 2005 as deductible interest without a taxed cadastral income; pension savings, a tax credit,
  left out; the withholding tax on dividends left out, as the engines can't tell dividends from price gains; real estate
  untaxed, as its tax follows the cadastral income rather than the value.
- **Bulgaria:** the 2026 contribution ceiling, raised in August, as the year's sum; from the state pension age nothing
  is taxed, as for Lithuania; the pension deduction of 10 % of the income after contributions as 8.622 % of the gross.
- **Croatia:** Zagreb as the reference city; the low-pay relief on the first-pillar contribution as annual brackets;
  from the state pension age the tax at half.
- **Cyprus:** the special defence contribution on interest for a domiciled person; the lifetime exemption on property
  gains as a yearly allowance; investments untaxed, as share gains are exempt; the 2026 interest deduction for low
  incomes left out, as the format can't test the income.
- **Estonia:** the basic exemption as an income deduction on the gross income, falling with income in 2018–2025; the
  funded pension contribution left out, as OECD does; the mortgage interest deduction only until 2016, as from 2017 a
  cap of €300 of interest made it worth at most €66, which an uncapped deduction would overstate badly.
- **European Union:** the Community tax on an official's basic salary (the own income to enter), after the staff's
  contributions and the 10 % abatement, with the special levy (2004–2012) and the solidarity levy (from 2014); a single
  official without expatriation allowance at a duty station with correction coefficient 100 (Brussels, Luxembourg); the
  yearly figures averaged over the salary adjustments of 1 July; the own home, capital and the pension deduction left
  empty, as they follow the country where the official lives.
- **Finland:** OECD's average municipal tax rate; the allowances of municipal taxation as credits at that rate; where
  OECD's chapters couldn't be read, the municipal rate, contribution rates and some allowances solved from its figures
  (the comparison tests the structure there); the €8 minimum state tax and the tax on large pensions left out; the
  interest deduction's shrinking share as a maximum deduction rate, none from 2023.
- **France:** one part of the quotient familial; 2026 from the budget bill for 2027 (the law is voted in December); the
  wealth tax (ISF, IFI) left out; the home-loan credit of 2007–2010 as a capped deduction.
- **Germany:** the tariff formula of §32a EStG as about 45 brackets a year, within a euro; the solidarity surcharge in
  the rates; the Riester limit as the pension deduction; no own-home rule, as an owner-occupied home plays no part;
  rental income and gains on property held ten years untaxed.
- **Greece:** the 2002–2006 and 2010 scales and the contribution rates fitted to OECD's figures, as no law texts were
  found; the discount for paying electronically left out; property taxes on the market value, where Greece uses lower
  objective values.
- **Ireland:** a single person's bands and credits, the cliffs of PRSI, the USC and the levies as steep bands; the
  2002–2007 bands and credits from memory of the Finance Acts, checked only against OECD's credit totals; mortgage
  interest relief to 2012 as a maximum deduction rate; the pension deduction for a 40–49-year-old.
- **Italy:** Lazio and Rome as the reference region, their surcharges as a non-deductible contribution (part of Lazio's
  schedule for 2014–2021 inferred from OECD's figures, so the comparison isn't independent there); the 19 % credit on
  mortgage interest as a deduction saving at most 19 %, without its cap; the stamp duty on investments as a wealth tax
  beside the tax on their return; the property tax (IMU) left out.
- **Latvia:** the solidarity tax as the employee contribution continuing above the ceiling, and the top income tax rate
  it finances left out; the rule that contributions and the minimum lower only the income taxed at 20 % as a second
  bracket.
- **Lithuania:** the tax-exempt amount as an income deduction on the gross wage; from the state pension age nothing is
  taxed, as state pensions are exempt, so private pension payouts and wages after that age come out untaxed too.
- **Luxembourg:** tax class 1, 1a from the state pension age; interest before 2006 at a flat rate; the pension deduction
  at the limit under 40 in 2002–2016; amounts not indexed, as the tariff wasn't for long stretches.
- **Malta:** single rates; the €90 step of the 2016–2024 tax tables as a narrow band; from the state pension age the
  pension exemptions of each year; real estate untaxed, as the final tax on a property's transfer value can't be
  expressed.
- **The Netherlands:** health premiums left out (the ziekenfonds premium before 2006, the Zvw contribution after); a few
  figures of 2002 and 2004 estimated; the villataks left out.
- **Portugal:** the mortgage interest credit before 2012 as a deduction saving at most 30 %; the PPR credit and the
  solidarity contribution on pensions left out; 2026 with the rates of the decree of 4 November 2026, which applies to
  the whole year.
- **Slovakia:** the non-taxable part as an income deduction following the wage; investments taxed on their whole return
  at the dividend rate from 2017, which overtaxes price gains held over a year; from the state pension age nothing is
  taxed, as for Lithuania.
- **Slovenia:** the general allowance's cliffs of 2008–2017 as narrow ramps; gains taxed at the base rate, without the
  rate falling with the holding period; no ceiling on the contribution base.
- **Spain:** the default regional scale until 2024, then a blend of the four largest communities, as OECD does; the
  wealth tax at the state scale over all capital (Madrid and Andalucía rebate it fully) and the solidarity tax on large
  fortunes beside it, neither lowered by debts; a few parameters of 2003–2006 inferred from OECD's figures.

## Left out

- Countries with a currency of their own: they come with other currencies.
- Years before a country's first euro year, and the years before its complete figures could be established (see the
  table above).

## Where to look in the code

`src/InterestEngine.Data/` (the rate history has its own table in [rates.md](rates.md)):

| Location | What's there |
|---|---|
| `Country.cs` | The countries. |
| `TaxSystems/TaxSystemPresets.cs` | The presets: finding versions, reading files, building each system once. |
| `TaxSystems/TaxSystemFile.cs` | The format of a file, and its generated JSON code. |
| `TaxSystems/TaxSystemVersion.cs` | A version described. |
| `Source.cs`, `LocalizedText.cs` | A source and a note in English and Dutch, shared with the rate history. |
| `TaxSystems/TaxSystemData.cs` | The rules as plain values, `ToTaxSystem()` and `Copy()`. |
| `TaxSystems/PensionDeductionData.cs` | The deduction limit as a formula. |
| `TaxSystems/Countries/` | The files. |

The tests in `tests/InterestEngine.Data.Tests` check every file and version, the Dutch figures of 2025 and 2026 against
the rules written out in `TestSupport` (`Dutch2025`, and `Dutch2026` shared with the Tax tests), and the version of 2026
against the old preset (`Preset2026`). `TaxingWagesTests` checks every country's years (`TestSupport/Coverage.cs`) and
compares each version with OECD (`TestSupport/TaxingWages.csv` and its loader, `TestSupport/KnownGaps.cs`);
`PublishedExamplesTests` compares the countries OECD doesn't cover with `TestSupport/PublishedExamples.csv`.
