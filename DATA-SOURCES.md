# Where the data comes from

The code in this repository is this project's own, under the [MIT license](LICENSE). The **figures** in
`src/InterestEngine.Data` are not: they are tax rules taken from published law and official tables, and statistics
published by Eurostat and the European Central Bank. This page says where each part comes from, what the sources
allow, and what you have to do if you reuse the data.

Every file names its own sources. A tax system (`TaxSystems/Countries/<Country>.json`) has a `sources` list for each
year's figures, and every rate series (`Rates/Countries/<Country>.json`) has one of its own, each with a title and a
link. Those lists are the reference; this page is the overview. [docs/data.md](docs/data.md) and
[docs/rates.md](docs/rates.md) explain how the figures are put together.

## Inflation and interest rates

| What | Source | What the source allows |
|---|---|---|
| Inflation (HICP) | Eurostat, *HICP — annual data, average rate of change, all items* ([`prc_hicp_aind`](https://ec.europa.eu/eurostat/databrowser/view/prc_hicp_aind/default/table)) | Reuse for commercial and non-commercial purposes, provided the source is acknowledged ([copyright notice](https://ec.europa.eu/eurostat/help/copyright-notice)) |
| Savings, mortgage and consumer-credit rates | ECB, MFI interest rate statistics (MIR), from the [ECB Data Portal](https://data.ecb.europa.eu) | All publicly available ESCB statistics may be reused free of charge on the condition that the source is quoted ([usage policy](https://www.ecb.europa.eu/stats/ecb_statistics/governance_and_quality_framework/html/usage_policy.en.html)) |

Both sources allow commercial use. Two things are worth knowing about them:

- **The yearly figures are worked out here, not quoted.** The ECB publishes these rates by the month; a year in this
  repository is the average of its months, and which months are missing is written down per country. The ECB's usage
  policy asks that its statistics not be presented as modified, so these series are described as what they are —
  yearly averages computed from the ECB's monthly series — and never as figures the ECB itself published. The HICP is
  the exception: Eurostat publishes a yearly figure, and it is kept exactly as published, to a tenth of a percent.
- **Eurostat's free reuse has edges.** Data belonging to third parties, and data for countries outside the EU, EFTA
  and the candidate countries, fall outside it. Everything used here is HICP for euro countries and the euro area, so
  it does not run into either.

## The tax systems

A tax rate, a bracket, a threshold or a credit is a fact of law, published by the state that levies it. The figures
were read from these kinds of source, and each year of each country cites the ones it was read from:

- **The tax authorities and the official gazettes** of the countries themselves: the Belastingdienst and
  wetten.overheid.nl for the Netherlands, gesetze-im-internet.de for Germany, Légifrance and BOFiP for France, the
  BOE for Spain, Revenue for Ireland, and their counterparts in the other euro countries.
- **EU law** for the EU's own staff: the Staff Regulations, the Commission's annual update proposals and the notices
  in the Official Journal, through [EUR-Lex](https://eur-lex.europa.eu).
- **Comparisons, to check what was read**: the OECD's *Taxing Wages* tables, the
  [EUROMOD](https://euromod-web.jrc.ec.europa.eu) country reports of the European Commission's Joint Research Centre,
  the IPP tax and benefit tables, and the published worked examples that the tests compare against. Where a figure and
  a comparison disagreed, the law decided.
- **Professional summaries** (PwC's Worldwide Tax Summaries, the large accountancy firms, national tax-advice sites)
  as a way to *find* a rule and to see how it is applied in practice, never as the authority for a figure.

The JSON files, their structure, the notes in them in English and Dutch, and the checks against published examples are
this project's own work, and are covered by the repository's license like the rest of it.

**France also cites [OpenFisca-France](https://github.com/openfisca/openfisca-france), which is AGPL-3.0.** It encodes
the same French law, parameter by parameter, and was a second reading of it: every French figure that cites OpenFisca
also cites Légifrance, service-public.fr, BOFiP, impots.gouv.fr or the IPP tables next to it. Nothing from that
repository is copied here — no code, no file, no format — so this project does not build on their software; the credit
is here because the project was genuinely useful.

## If you reuse the data

- **Keep the sources with it.** The `sources` lists travel with the figures; pass them on, and credit Eurostat and the
  ECB by name where you use their statistics.
- **Say so when you change a figure.** Both Eurostat and the ECB ask that altered data not be passed off as theirs,
  and it is the honest thing to do anyway.
- **Check before you rely on it.** These are hand-compiled figures of a hobby project. They are checked against
  published examples and kept as carefully as that allows, but tax rules change, sources get revised, and a
  transcription can be wrong. The figure next to its source link is where to start. Like the code, the data comes with
  no warranty of any kind.
