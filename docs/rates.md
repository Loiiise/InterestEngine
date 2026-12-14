# Rate history

The rates of the past, in `InterestEngine.Data.Rates`: for every country a yearly series of inflation and of the
interest rates the engines ask for, so a range can be based on what happened rather than on a guess. A series also gives
its statistics over a span of years, with a range an engine can take, and the history gives an estimate of how interest
rates move with inflation, in the terms of the random scenario (`RateMovement`).

The engines never see it: they still take a `Rate`. The history only says what a sensible one would be.

## What it holds

| `RateKind` | What it is | Source | Years |
|---|---|---|---|
| `Inflation` | The harmonised index of consumer prices (HICP): the change in the year's average prices | Eurostat, `prc_hicp_aind` | from 1999 |
| `Savings` | Savings accounts: households' deposits redeemable at notice of up to three months (*spaarrekening*) | ECB, MFI interest rate statistics (MIR) | from 2003 |
| `MortgageVariable` | New mortgages with a floating rate or a fixed-rate period of up to a year | ECB MIR | from 2003 |
| `MortgageFixed1To5Years` | New mortgages fixed for over 1 and up to 5 years | ECB MIR | from 2003 |
| `MortgageFixed5To10Years` | New mortgages fixed for over 5 and up to 10 years | ECB MIR | from 2003 |
| `MortgageFixedOver10Years` | New mortgages fixed for over 10 years | ECB MIR | from 2003 |
| `ConsumerCredit` | New loans for consumption, every fixed-rate period together, without revolving credit and credit cards | ECB MIR | from 2003 |

- **Why these sources.** Both are harmonised: every country measures the same thing the same way, and one table covers
  every country, so the figures can be compared and come from a single download rather than from a site per country.
  The HICP is also what the ECB's price target refers to. A country's own consumer price index can differ: the Dutch CPI
  counts the costs of living in one's own home, which the HICP leaves out, and rose 10.0 % in 2022 against the HICP's
  11.6 %.
- **Yearly values.** The HICP has a yearly figure of its own. The ECB's rates are monthly, and a year's figure is the
  average of its twelve months; a year that lacks a month is left out, as a gap. Yearly values are what a default and the
  movement need, as the random scenario's persistence is per year too.
- **Complete years only.** The last year is the last whole one, 2025 now; a year comes in when its December figures do.
- **Rates as the ECB reports them**: annual rates with compounding (effective). These are rates of *new* loans and
  deposits; the rates of everything outstanding, which national figures often show, move more slowly.
- **The euro area as a whole** is filed as `Country.EuropeanUnion`, with the countries that used the euro in each year
  (Eurostat's `EA`, the ECB's `U2`). It stands in for countries with too short a history, and for the EU's own staff.
- **Reusing the figures.** Eurostat and the ECB both allow it, commercially too, as long as their source is quoted.
  [../DATA-SOURCES.md](../DATA-SOURCES.md) sets out what that asks, and why the yearly interest rates here are
  described as averages worked out from the ECB's monthly series rather than as figures the ECB published.

## The history: `RateHistory`

| Member | Meaning |
|---|---|
| `Countries` | The countries with a history, in the order of `Country`. |
| `Kinds(country)` | The kinds of rates a country has a series of, in the order of `RateKind`; none for a country without a history. |
| `Series(country, kind)` | A country's series of one kind, the same instance every time. |
| `Movement(country, interest, fromYear?, toYear?)` | How one of a country's interest rates moved with its inflation (below). |
| `Movement(fromYear?, toYear?)` | The same for every interest rate of every country together, the euro area left out, as its rates are averages of the countries' own. |

An undefined country or kind gives an `ArgumentOutOfRangeException`, a country or kind without a series an
`ArgumentException`. The files are part of the assembly, read the first time a country is asked for, with JSON code
generated at compile time, as for the tax systems.

## A series: `RateSeries`

A `RateSeries` is one kind of rate of one country: its `Years` (a `YearRate` each, oldest first, with gaps where a year's
figures weren't complete), `FirstYear` and `LastYear`, `KnownOn`, `Sources` and `Notes` (in English and Dutch).
`In(year)` gives the rate of a year, or `null` in a gap or outside the series. A series can also be made from figures of
one's own, to summarize them or estimate their movement.

`Summarize(fromYear?, toYear?)` describes a span of years, the whole series unless told otherwise, as a `RateSummary`:

| Figure | Meaning |
|---|---|
| `FromYear`, `ToYear`, `Count` | The first and last year with a rate in the span, and how many it has. |
| `Average` | The arithmetic mean of the yearly rates. |
| `Compounded` | The yearly rate that compounds to what the years did together; for inflation, the yearly rise in prices over the span. |
| `StandardDeviation` | Of a sample, divided by `Count` − 1. |
| `Lowest`, `Highest`, `Percentile10`, `Median`, `Percentile90` | As the bands of the random runs work them out (`Distribution`). |
| `SuggestedRange` | The range an engine can take (below). |

A span needs at least two years with a rate.

### From history to a range

An engine reads a range as every value in it equally likely, every year. So the suggested range is the one whose middle
80 % covers the middle 80 % of history: its 10th and 90th percentiles are history's.

minimum = P10 − (P90 − P10) / 8, maximum = P90 + (P90 − P10) / 8

A single crisis year then doesn't stretch it. Dutch inflation of 1999–2025 averaged 2.4 % and suggests 0.2–4.4 %
(exactly 0.245–4.395 %). A range with the same average and spread would be −1.4–6.2 %, as 2022's 11.6 % alone widens it
by more than two points, and lowest to highest would be 0.1–11.6 %: the worst case would then be 2022 every year. The
library gives the exact values; a page rounds them when it uses them.

## How rates move: `MovementEstimate`

The random scenario gives each rate a hidden position that keeps a share of itself every year (*persistence*) and takes a
fresh shock it partly shares with inflation (*correlation*), and places the position in the rate's range by the normal
distribution (see [core.md](core.md)). The estimate looks at history the same way, so what it finds means the same thing
to the engine:

1. It takes the years where both inflation and the interest rate have a value.
2. It turns each series into positions: it ranks the rates and takes the standard normal quantile of (rank − ½) / n, with
   Core's `StandardNormal`, the function the moving paths use the other way round. Ties share their average rank.
3. The **persistence** is the correlation of a position with the one a year before, over every pair of consecutive years
   of both series together, kept between 0 and 1.
4. The **correlation** is the correlation of the two series' shocks (a year's position minus the persistence times the
   one before), kept between −1 and 1.

Both are rounded to four decimals, and a correlation that can't be worked out, of a rate that never changed, counts as 0.
It needs at least three pairs of consecutive years.

`MovementEstimate.Of(inflation, interest, fromYear?, toYear?)` estimates one pair; `Pooled(pairs, …)` several together:
each pair ranks its own years, and then every pair of consecutive years counts the same. With some 23 years a country's
own estimate is noisy, so the pooled one is the one to rely on; every interest series counts, so a country's four
mortgage series weigh more than its one savings rate.

The engine has one persistence for both rates, while history shows interest rates changing more slowly than inflation,
which jumps back after a shock: over 2003–2025 a Dutch or euro-area interest rate keeps 0.73–0.85 of its position a year
later, inflation 0.50–0.64. The estimate is the average the engine can hold.

**The default movement.** Pooled over every country, 2003–2025, the history gives a correlation of 0.196 and a
persistence of 0.578. Rounded to 0.05, that is Core's `RateMovement.Default`: a correlation of 0.2 and a persistence of
0.6. In the same year, interest followed prices only a little, as central banks and banks react to inflation with a
delay, and a rate kept part of where it was for a year or two. Core doesn't read the history, so the rounded values are
constants there, and `RateHistoryTests` checks that the pooled estimate still rounds to them, so newer figures that move
it make the test say so. The website says what the default is based on.

## On the website

The Runner turns the history into suggestions for a page's rates (see [runner.md](runner.md#rate-suggestions)): an
inflation setting's inflation and custom movement, a savings pot's return, a loan's rate and a mortgage's follow-up rate
by its fixed-rate period, each rounded to a tenth of a point (the movement to 0.05), from the country and span of years
chosen on the Settings page. A country with fewer than ten years of a rate gets the euro area's figures. The first
inflation setting, *Dutch history*, starts as what the Dutch history of every year suggests, with the default movement.

## The files

`src/InterestEngine.Data/Rates/Countries/Netherlands.json`, one per country, named after its `Country` value, written as
the tax files are: names in camelCase, choices by name, a property the format doesn't have refused, comments and
trailing commas allowed.

```json
{
  "country": "Netherlands",
  "knownOn": "2026-11-30",
  "series": [
    {
      "kind": "Inflation",
      "sources": [ { "title": "Eurostat: HICP, annual data, average rate of change, all items (prc_hicp_aind)", "url": "https://ec.europa.eu/eurostat/…" } ],
      "notes": [ { "en": "The harmonised index of consumer prices (HICP): …", "nl": "De geharmoniseerde consumentenprijsindex (HICP): …" } ],
      "years": [ { "year": 1999, "rate": 0.02 }, { "year": 2000, "rate": 0.023 }, … ]
    },
    …
  ]
}
```

- `knownOn` is the day the figures were downloaded; it holds for every series of the file.
- The HICP is kept as Eurostat publishes it, to a tenth of a percent; the ECB's yearly averages to a thousandth of a
  percent.
- A script turns the downloaded tables into the files; it isn't part of the solution, as the files are what the library
  reads and the tests check.

## Coverage

Inflation goes back to 1999 for every country, also before it used the euro: prices in a country's own currency still
describe its economy, and the notes say from which year the euro applies. Interest rates go back to 2003, when the ECB's
statistics were harmonised, or to the country's first euro year when that is later, as rates in another currency
followed another central bank. Beyond that:

- **A year that lacks a month is a gap.** The ECB leaves months out where too few loans were made to publish them, and a
  year's average of fewer than twelve months would mislead. The notes list the gaps.
- **A series needs at least four years**, three of them following on from the year before, to be summarized and to
  give a movement; a shorter one is left out, and a page then takes the euro area's.
- **Savings accounts.** Where savings accounts at notice cover fewer than ten of a country's euro years, the rate on
  households' deposits with an agreed maturity of up to a year stands in for them, as the notes say.
- **Some series end before 2025**, where the ECB stopped publishing them.

| Country | Inflation | Interest rates | Remarks |
|---|---|---|---|
|| Finland | 1999–2025 | 2003–2025, all six; consumer credit without 2018 | About 95 % of housing loans follow the Euribor, so the fixed-rate mortgage series rest on few loans. |
|| Greece | 1999–2025, the drachma until 2000 | 2003–2025; mortgages fixed 1–5 years without 2012–2022, 5–10 years without 2011–2021, over 10 years without 2010–2021; consumer credit without 2015 | Savings: deposits fixed for up to a year, as the ECB has Greek savings accounts only for 2010–2013. |
|| Ireland | 1999–2025 | savings and mortgages fixed 1–5 and 5–10 years 2018–2025, variable mortgages and consumer credit 2003–2025; none fixed over 10 years | The ECB's Irish savings and fixed-rate series start in July 2017. Until October 2025 the rates were estimated from a sample of banks. With fewer than ten years, savings and fixed-rate suggestions take the euro area's. |
|| Slovenia | 1999–2025, the tolar until 2006 | 2007–2025, all six | Almost all new mortgages are fixed, so the variable rate rests on few loans. |
|| Estonia | 1999–2025, the kroon until 2010 | savings, variable mortgages and consumer credit 2011–2025; mortgages fixed 1–5 years from 2012, 5–10 years from 2013, over 10 years from 2014 without 2016–2020 and 2024 | Housing loans are nearly all floating, so the fixed-rate series rest on few loans; consumer loans are often fixed. |
|| Latvia | 1999–2025, the lats until 2013 | 2014–2025; mortgages fixed 5–10 years 2016–2025 without 2018; none fixed over 10 years | Nearly 90 % of loans are variable; the fixed mortgage rates, 6–14 %, lie far above the variable one. |
|| Lithuania | 1999–2025, the litas until 2014 | 2015–2025, all six | The long fixed-rate mortgage series swing by up to two points a year. |
|| Slovakia | 1999–2025, the koruna until 2008 | 2009–2025, all six | Fixed for 1–5 years was the usual mortgage (91 % of new loans in 2021); over 5 years was rare until 2021. |
|| Bulgaria | 1999–2025, the lev until 2025 | none | It uses the euro since 2026, so it has no complete euro year of interest rates yet; its suggestions take the euro area's. |
|| Croatia | 1999–2025, the kuna until 2022 | none | It uses the euro since 2023: three years, too few for a series; its suggestions take the euro area's. |
|| Cyprus | 1999–2025, the pound until 2007 | savings and variable mortgages 2008–2025, consumer credit 2009–2025; no fixed-rate mortgages | Until 2022 nearly all mortgages were variable; by March 2026 only 12.2 % of new ones were. Deposit rates are among the lowest in the euro area. |
|| Malta | 1999–2025, the lira until 2007 | savings 2008–2023, variable mortgages 2008–2025, mortgages fixed 1–5 years 2014–2025 without 2017, consumer credit 2018–2025 | Savings accounts at notice have nearly disappeared, so that series stops in 2024. Mortgage rates hardly followed the ECB's rises of 2022–2024. |
| Austria | 1999–2025 | savings 2015–2025, the rest 2003–2025 | The ECB's Austrian savings accounts start in February 2014. The OeNB notes a break in the reporting from January 2017. |
| Belgium | 1999–2025 | savings and mortgages 2007–2025, consumer credit 2003–2025 | The ECB's Belgian savings and mortgage series start in October 2006. |
| European Union (the euro area) | 1999–2025 | 2003–2025, all six | |
| France | 1999–2025 | 2003–2025, all six | Savings accounts are mostly regulated (*livret A*, LDDS, LEP), whose rate the state sets, so they follow policy more than the market. |
| Germany | 1999–2025 | 2003–2025, all six | |
| Italy | 1999–2025 | 2003–2025, all six | |
| Luxembourg | 1999–2025 | savings, variable mortgages and consumer credit 2003–2025; mortgages fixed 1–5 years 2012–2022, 5–10 years 2012–2023, over 10 years 2009–2025 | 2013 is missing from every loan, and 2005 from consumer credit. Most mortgages are variable, so the fixed ones are few. The HICP counts what people from across the border buy, fuel and tobacco above all. |
| Netherlands | 1999–2025 | 2003–2025, savings and the four mortgage rates | No consumer credit: the ECB publishes no total for new Dutch consumer loans, and the partial series it has stop in July 2017. |
| Portugal | 1999–2025 | 2003–2025; mortgages fixed 1–5 and 5–10 years without 2006–2011, over 10 years 2004–2025 without 2006–2011 and 2013 | Savings: deposits fixed for up to a year, as the ECB's Portuguese savings accounts stop in 2006. Most mortgages follow the Euribor, so few are fixed. |
| Spain | 1999–2025 | 2003–2025, all six | Savings: deposits fixed for up to a year, as the ECB's Spanish savings accounts stop in 2005. The 5–10-year mortgage rate, 6–7.8 % in 2003–2012, rests on few loans, as nearly all mortgages were variable. |

**The checks.** The tests read every file: each series covers the years `TestSupport/RateCoverage.cs` lists, ends with
the last complete year, names its sources (https), has notes in English and Dutch, holds rates between −5 % and 50 %,
and can be summarized, and every interest rate gives a movement. The figures are compared with what the countries' own
statistics offices and the ECB published apart from the databases they come from (`TestSupport/PublishedRates.csv`),
within a tenth of a point. For inflation they are the European Commission's economic forecast of spring 2026, whose
country tables give every member's HICP for 2022–2025, and figures of the statistics offices (CBS, INE Portugal, INSEE,
Destatis) and the central banks' annual reports (NBB, BCL). Yearly interest rates are hardly published apart from the
ECB's database; the Austrian central bank (OeNB) publishes its own yearly averages of the same statistics, which check
the averaging of the mortgage and consumer-credit rates. A few years of every Dutch and euro-area series are pinned to
the download.

## Left out

- **Returns on shares and bonds, and house prices.** Pensions and investments ask for returns, and the home value for
  house prices, but they need data of another kind (index levels with dividends) whose open sources stop early or
  forbid commercial use.
- **Replaying the past**: a calculation that runs on the actual rates of past years. The engines already take a rate per
  period (`PeriodInput`), so it would need monthly series rather than a rebuild.
- **A delay** between inflation and interest rates, which history shows: in the euro area an interest rate follows
  inflation more closely a year later (a correlation of 0.41–0.62) than in the same year (0.23–0.38). The random scenario
  moves both at once.
- Interest rates before 2003, when the ECB's statistics were harmonised, and countries with a currency of their own.

## Where to look in the code

`src/InterestEngine.Data/Rates/`:

| Location | What's there |
|---|---|
| `RateHistory.cs` | The history: finding series, reading files, the pooled movement. |
| `RateSeries.cs`, `YearRate.cs`, `RateSummary.cs` | A series, a year's rate, and the summary with the suggested range. |
| `MovementEstimate.cs` | The estimate of correlation and persistence. |
| `RateKind.cs` | The kinds of rates. |
| `RateHistoryFile.cs` | The format of a file, and its generated JSON code. |
| `Countries/` | The files. |

The tests in `tests/InterestEngine.Data.Tests/Rates` check the series and summaries on round, hand-checked rates
(`RateSeriesTests`, `RateSummaryTests`), the movement on series whose answer is known by construction and on long series
generated the way the random scenario moves rates (`MovementEstimateTests`, with `TestSupport/Series.cs`), the history
and the default movement it gives Core (`RateHistoryTests`), every file (`RateFilesTests`), the published figures (`PublishedRatesTests`) and the Dutch and
euro-area figures (`DutchAndEuroAreaRatesTests`).
