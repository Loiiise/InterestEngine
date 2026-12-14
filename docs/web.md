# InterestEngine.Web

The website: a static Blazor WebAssembly site that runs every calculation in the visitor's own browser. There's no
server code, so `dotnet publish` writes plain files that any static host can serve, and nothing anyone types ever
leaves their device. Every change on `main` that passes CI is released as an image that serves those files (see
[Deploying](#deploying)). It has eight pages: Home, the four engines (compound interest, mortgage, pension and loan), the
plan, Settings, where everything the others share is set once, and Export, which takes everything set on the others to
another device as a file or a link.

The site holds no financial logic of its own. Everything that can go wrong without a browser lives in
`InterestEngine.Runner` (see [runner.md](runner.md)): the settings, their checks, the calculations and the reports.
The site edits those settings, shows their problems in the visitor's language, starts the calculations and draws the
reports. The console app stands on the same Runner (see [console.md](console.md)), so a command calculates what a page
does, and the home page offers it for calculations too long for a browser.

## Running it

```bash
dotnet run --project src/InterestEngine.Web
```

The site is then on `http://localhost:5280`. A debug build runs the engines in the interpreter, which is many times
slower than the published site: a thousand futures can take minutes instead of seconds.

To build what gets deployed:

```bash
dotnet publish src/InterestEngine.Web -c Release -o published
```

`published/wwwroot` is the whole site. The publish compiles the engines ahead of time (AOT) to WebAssembly, so they
run at 1.4–2× their native time instead of 10–16× in the interpreter. That needs the `wasm-tools` workload
(`dotnet workload install wasm-tools`) and takes a few minutes. The workload belongs to the SDK that installs it, so
`global.json` pins the .NET 10 SDK: where a newer SDK is installed as well, a CI runner for example, it would
otherwise be picked and ask for the WebAssembly tools of its own band (`wasm-tools-net10`), though every project
targets net10.0. CI installs it and publishes the site in its Release job, because only a publish trims and compiles
ahead of time, so only a publish shows that what gets deployed is sound.

To run the site the way the server does, in the image the deploy builds (see [Deploying](#deploying)):

```bash
docker compose up --build
```

The site is then on `http://localhost:8080`.

## Deploying

Every change on `main` that passes CI is released: the site is built into a container image, pushed to GitHub's
container registry (GHCR) and started on the server. Two workflows in `.github/workflows` do it.

- **CI** (`ci.yml`) restores, builds and tests the solution in Debug and Release, on every push and pull request to
  `main`. The Release job also publishes the site, and the console app for linux-x64 compiled ahead of time, so code
  that can't be compiled that way fails on its branch. The console app's release, which runs these same tests first
  (`workflow_call`), has a workflow of its own (see [console.md](console.md#releasing)); the site's image never contains
  the program. Warnings fail it: `Directory.Build.props` already makes the compiler's warnings errors, and
  `/warnaserror` on the restore, the build and the publish does the same for NuGet's (a vulnerable or mismatched
  package), MSBuild's, and the trimming and AOT warnings only a publish raises. A warning that only scrolls by in a log
  is one nobody reads.
- **Build and deploy** (`deploy.yml`) runs only after CI has passed on a push to `main`, or when started by hand. It
  checks out the commit CI tested, not whatever `main` has moved on to since, builds the image and pushes it as
  `ghcr.io/loiiise/interestengine`, tagged `latest` and with the commit's hash. Then it connects to the server over
  SSH, pulls the image and starts the new container. One deploy runs at a time, so two quick merges can't race each
  other to `latest`.

**The image** (`Dockerfile`) has two stages. The first publishes the site in the .NET SDK image, with the `wasm-tools`
workload and Python, which emscripten's linker (`emcc`) needs for the ahead-of-time compilation and the SDK image
doesn't carry. The second is a plain `caddy:2-alpine` file server with `wwwroot` copied in: a standalone WebAssembly
site is static files, so the image carries no .NET at all, and nothing a visitor types ever reaches it.

**The server in the image** (`Caddyfile`) listens on port 8080 and does three things a static site needs:

- an address that isn't a file, such as `/mortgage` after a refresh, gets `index.html`, so the router in the browser
  can take over; but not under `/_framework/`, where a missing file means the browser holds the file list of another
  deploy, and a 404 fails where it shows instead of an integrity check failing on the loading screen;
- the `.br` and `.gz` files the publish writes next to every file are served as they are, which makes the download
  several times smaller;
- only files whose name carries their content hash (most of `/_framework/`) are cached for good; everything else,
  `index.html`, `dotnet.js` and `blazor.webassembly.js` among them, is checked again on every visit, so a new deploy
  always arrives.

It has no password and no TLS: the site is public on purpose, as there's nothing behind it to guard, and the server's
own edge terminates TLS in front of it.

**The healthcheck.** The image checks itself: the start page has to come back with a 200, which shows that Caddy took
its configuration and that the site is in the image. The deploy starts the container with `docker compose up -d
--wait`, so a container that never turns healthy ends as a failed deploy, with its state and logs in the output,
rather than as a site that answers with errors.

**What lives in another repository.** How the server runs the site isn't described here: the stack file at
`~/InterestEngine/docker-compose.yml`, the route to the container and its TLS live in another repository, which puts
them on the server on its own deploys. That stack names the image and port 8080, so changing either is a change in
both repositories, together. Until the stack file is on the server, a deploy pushes the image and stops there,
successfully: there is nothing yet to start. (`docker-compose.yml` in this repository is only for running the image
locally.)

**What the deploy needs.** Three Actions secrets in this repository: `VPS_HOST`, `VPS_USER` and `VPS_SSH_KEY`, the
server, the user to connect as and its private key. Pushing the image needs nothing extra: the workflow's own
`GITHUB_TOKEN` may write packages, and the image's `org.opencontainers.image.source` label links the package on GHCR
to this repository.

## The pages

**The home page** says what the site works out and why it shows ranges, with a card per calculator and the plan. Its
section "Free, open, and yours to run" (`#run-yourself`) points to the code on GitHub and offers the console app for
calculations too long for a browser: what it's for, that it runs a file exported here with every engine and every
combination of its prices and tax rules at once (`interestengine from-settings my-settings.json`), a download button for
the newest release and a link to [console.md](console.md), with the build from the code folded away under them. The red
note of a long calculation links there (see [The estimate](#how-a-calculation-runs)).

Every engine page has the same anatomy:

- **A header** with the engine's icon, one plain sentence on what it's for, and "How does this work?", which folds out
  a few bullets.
- **The picker**, above the settings, shows the page's engines, one at a time (*Mortgage*, *Mortgage 2*). **New**
  starts from the page's example, **Copy** copies the one shown, the name field renames it, and **Delete** asks first
  and is off for the last one (`ItemPicker`). A name is needed, at most 60 characters, not another engine's, and not
  *all*, which the console app uses for every one. Switching engines forgets the results, which wait for Calculate, and
  the page opens on the engine it showed last.
- **The settings**, in two layers. "Your situation" holds the essentials anyone can fill in, with the page's worked
  example as the defaults. Under them, **the shared line** says what the engine takes from the Settings page: the prices
  and, when it pays taxes, the tax rules it uses, by name, the start year and the random futures, with a link there.
  When a setting there has a problem, the line says so instead, as the page can't calculate until it's fixed there.
  "Advanced settings" are folded away, with a summary line that says what they're set to, so the assumptions are visible
  without opening them: what the rates vary by, what grows with prices and what is taxed, joined with "·" and worded the
  same on every page (`Summaries`). Opened, they stand in groups under a heading each, named by what the page has to
  assume: compound interest asks about the ups and downs, what you add, taxes and the details; a mortgage about the
  loan, what happens after the fixed period, the home and taxes; a pension about when you retire. The first group,
  "Prices, taxes and currency", picks the engine's prices and tax rules from the Settings page's lists, each by its name
  (prices with their range), and its currency (`EnginePicks`). A rate is asked as an expected rate in the essentials,
  and how much it varies under Advanced; together they make the engine's range (a `RateSetting`).
- **The results**, which only appear after Calculate. Their header stays in view and holds the button, the time
  estimate and the progress. After a calculation, changing a setting doesn't recalculate: the results dim, a line says
  they belong to the previous settings, and the button says Recalculate.
- **The first disclaimer** at the foot of every page. The second sits at the foot of the menu.

The menu is always in view whole: it's as tall as the window and stays put while a long page scrolls. In a short
window, such as a small laptop's, its spacing tightens so all of it still fits, and only in a shorter one still does it
scroll on its own. On a phone it becomes a top bar that stays in view, with a drawer as tall as the window.

The results are one sentence with the main outcome, three or four tiles, a chart card with tabs, and a table: each
chart's accessible twin, which can be downloaded as CSV. "In today's money" shows every amount in money of the first
year. A plan starts in today's money, since over forty years nominal amounts say little.

**Random futures are optional.** With a range, a page shows three cases unless asked for more: the *expected* case,
with every rate in the middle of its range, between the *worst* and the *best case*, with every rate at its edge every
single year. That's quick on any device. "Try random futures" on the Settings page turns on the random runs, for
every page and the plan, with a few lines on what they add; so does "Turn on random futures" in the note under a chart
without them, which says how rarely the edges are reached, and which turns them on on the Settings page too. With
random futures the results speak of what's *most likely*, and of the likely and the wide range across the futures. The
pages word and draw the three kinds alike (`Spread`, `SpreadText`): one outcome with fixed rates, the cases, or the
futures. The site keeps those two bands; other bands are the console app's (`--bands`, see
[console.md](console.md#bands)). With random futures on, a page needs at least 100 of them, so that ten lie outside the
wide range on each side, and the Settings page says so under the number, and under the plan's own (*At least 100, so
that at least ten futures fall outside the wide range on each side.*; *Minstens 100, zodat er aan elke kant minstens
tien toekomsten buiten de brede bandbreedte vallen.*).

**The plan builder** edits a `PlanSettings` in sections: the basics, the household and its taxes, income and spending,
accounts, homes, milestones (in order), and where the money goes (the rules, in order, and the withdrawals). The basics
carry the same picker and picks as an engine page, and the same shared line: the start year and the random futures come
from the Settings page, and the prices and tax rules from its lists, so a plan assumes what the calculators do. Each
item is a one-line summary that opens into its editor, with its essentials first and the rest under "More options".
Pickers only offer what's valid: a rule saves into a pot, a "not before" offers only earlier milestones. Removing an
item that others use asks first and lists them (`PlanSettings.UsesOf`), and then takes out what can't stay without it
(`PlanSettings.Remove`). The rail beside the builder holds Calculate with its estimate first, so it's always in reach,
then the checks, then the plan written out in words, generated from the settings so you can check it says what you
meant, the tax rules it uses included. The Results tab stays empty until you calculate.

## The Settings page

What the calculations share, or pick from, is set here once, so a change reaches every engine that uses it. It edits
the Runner's `GeneralSettings` and the two lists of settings (see [runner.md](runner.md#shared-settings-and-lists)), and
every engine takes a copy of the shared settings and of the settings it names when it opens (`ApplyTo`), which keeps
each engine's own settings a whole description of its calculation. The menu has Settings below Plan, as it applies to
the plan too, and Export below Settings.

**Every calculator.** The first card holds the random futures, with the number a plan tries, the start year, and the
history the rates are suggested from. "Reset to defaults" puts this card back and leaves the lists as they are, as
those have their own way back.

**History of rates.** A country (the euro area first) and a span of years, the whole series unless picked, under which a
chart draws the country's inflation per year with the suggested range as a band, the years outside it in another color.
Every rate the history covers then shows what history suggests, in a line under it with **Use**, which fills in the
range; nothing changes by itself, and once the range is the suggestion the line says *in use*. The line names where the
figures are from, and says so when the chosen country has too few years and the euro area's stand in (see
[rates.md](rates.md)):

- prices, in the card below;
- the movement of the random futures, when they move a custom way: how much the rates moved together and stayed put;
- a savings pot's return, on the compound interest page and in the plan, when the pot counts as savings;
- a loan's rate, on the loan page and for a plan's loans;
- a mortgage's follow-up rate, for its fixed-rate period and in its convention, on the mortgage page and in the plan.

**Prices and how rates move.** The second card is the list of inflation settings, *Dutch history* to start with, with
the same picker as an engine page and a line that names the engines using the one shown (*Used by Compound interest,
Mortgage and Plan.*), or says none does yet. Each holds how prices rise (a loan takes the middle of the range) and how
the rates move in the random futures, both with their history line and **Use**. The defaults say what they're based on:
under prices, that the range comes from Dutch prices over every year of the history; under how the rates move, when
they move the default way ("As in the history of the euro countries"), the years it was estimated from and what its two
figures mean (see [rates.md](rates.md)). The movement sits with the prices because it describes the economy, as the
range does, and comes from the same history.

**Tax rules.** The third card is the list of tax settings, with the same picker and line, starting with the newest
Dutch figures (*Netherlands (newest)*).

- **"Figures of"** offers the countries with figures and blank rules to fill in from scratch. For a country, "Of the
  year" picks a year, or the newest, which moves on as newer figures reach the site. A name the visitor didn't type
  follows the figures picked, so *Netherlands (newest)* becomes *Germany (newest)*; a name they typed stays.
- **A status line** under it says where the rules come from: for a country, the date its figures were known on, with
  what they hold and leave out and their sources folded away; for blank rules, that nothing is taxed until rules are
  added.
- **Every value can be changed**, and the engines that use the rules calculate with the change at once. The status line
  then says the rules were changed and what they were made from, with **Undo changes**. Picking other figures asks
  before it replaces changes. To keep rules of one's own next to a country's, **Copy** them and change the copy: what
  saving a preset did before the lists (see [runner.md](runner.md#tax-settings)).
- **The rules editor** shows every rule, folded by kind with a summary line as the advanced settings are: the income tax
  (box 1) with its brackets, tax credits (*heffingskortingen*), social contributions and deductions; the income tax
  from the state pension age; the own home; the taxes on capital (box 3) per kind of asset; how debts lower them; the
  pension deduction limit (*jaarruimte*); and how the amounts grow. A rule holds for the years it names, always when it
  names none, so "Rules for other years" adds the rules of a later span. Every value shows its own problem, by the same
  paths as the Runner's checks (`TaxRulesChecks`).

**The lists.** A new engine takes the first of each list, so the first is the default. Deleting a setting that engines
use asks first and says where they move: *Delete "Belgium 2026"? Mortgage 2 and Plan then use "Netherlands (newest)".*
The last of a list can't be deleted, so every engine always has a setting to use, and an engine on the website never
names one that isn't there.

An engine that has its taxes switched off doesn't mention them in its shared line, but it still names a tax setting, so
switching its taxes on uses it.

## The Export page

Everything set on the site can be taken to another device, kept, or run in the console app: the Settings page, every
inflation and tax setting, and every engine of every page. The page has a card to export and a card to import, side by
side when there's room, and above them, in view rather than folded away, the note that results aren't in the file:
after an import every page calculates again, and though the random futures start from the same seed, they can come out
slightly differently, for example when the site was updated in between. The Runner does the work (`SettingsFile`, see
[runner.md](runner.md#settings-files)); the page hands it what this browser holds, and stores what an import gives back.

**Export.** "What goes in the file" lists the parts: the Settings page, the prices, the tax rules and every page, each
with how many items it has and their names. A list opens with its arrow, with a checkbox per item, and the list's own
checkbox ticks them all (`ItemTree`). Everything is ticked unless unticked, such as everything but one plan when sharing
it. Each item says what it is: an engine whether it's the example or settings of one's own, a setting how many engines
use it. A setting that a ticked engine uses is ticked with it and can't be unticked, with *goes with Mortgage 2*, so a
file always runs on its own (`SettingsFile.Only`).

- **Export settings** hands over `interestengine-settings-<day>.json`, made in the page as a table's CSV is
  (`interestEngine.saveFile`), never uploaded.
- **Copy link** copies a link to this page that carries the same items after `#settings=`. The browser never sends that
  part of an address to a server, so the site never sees it. The page says how long the link is, and above 2,000
  characters that some apps cut long messages short and the file always works. Above 32,768 characters, the most
  Chrome's address bar shows, Copy link is off, and the page says to export the file instead or leave something out; a
  country's tax rules take about 1,200 characters of a link. When the browser refuses the clipboard, the link shows in a
  box to copy by hand.
- A line under the buttons says that the file and the link hold every amount filled in, to keep as any financial
  document.
- **The console app** is named under it, as the faster way on one's own computer: the command that runs the file,
  `interestengine from-settings interestengine-settings-<day>.json`, every engine in it and every combination of its
  settings at once, with a link to its download.

**Import.** A file is chosen or dropped on the dashed area (Blazor's `InputFile`, read in the page, at most 5 MB): one
exported on this site, on this device or another, or written by the console app (`--save-settings`). Or a link is
opened: it lands on this page, which reads what it carries and takes it out of the address (`history.replaceState`), so
it doesn't stay in view or get read again on a reload. A link opened while the page is open is read too. Nothing
changes until Import.

- **The list** shows the file's items in the same tree, ticked, each with what it holds and what importing it does here
  (`ItemComparison`): *the same as here*, *new here*, or *would replace your own settings here* in amber. An item that
  can't be imported says why, by its name or its number in its list, without a checkbox. A setting that a ticked engine
  uses goes with it, as on export, so an engine runs as it did where it was exported.
- **Items join by name.** An item replaces the one here with the same name, where it is in its list, and the others are
  added at the end. Tax rules that differ from what their figures give on this site count as changed, so the file's
  rules stay as they were written (see [runner.md](runner.md#comparing-and-importing)).
- **Import asks first** when it would replace settings of one's own here, naming them, as the Settings page asks before
  other figures replace changed rules. Otherwise it imports at once.
- **After an import** a line names what was imported, with a link to each page, and every page shows the first engine
  of its kind the file brought. **Undo** puts back what was here before, and the engines the pages showed, until the
  page is left: the page keeps a copy of everything here from just before the import. The pages wait for Calculate, as
  for a returning visitor.
- **A file or link that can't be read** gets one sentence: not a settings file of this site, or a link that may have been
  cut short; made by a newer version of the site, to reload and try again; or too large.

What the site holds is in `SettingsStore` (`Here`), which stores every list under its own key (see
[Remembering](#remembering)) and on an import renews what it holds in memory (`Replace`), so the pages and the Export
page agree.

## How a calculation runs

1. **Checks.** The page checks its settings on every change (`Check()`), and every field shows its own problem by the
   setting's path. While a setting has a problem, Calculate is disabled. Anything an engine still rejects shows as an
   error card with the engine's own (English) message.
2. **Calculate.** The page calls its runner (`…Runner.RunAsync`) with a progress sink. The runner hands control back to
   the browser between runs, about every 40 ms, so the page keeps drawing, the progress bar moves and Cancel responds.
   Provisional results fill in and sharpen while the runs come in ("based on 240 of 1,000 futures").
3. **Results.** The finished report replaces the provisional one. A page compares the report's snapshot with the
   current settings to tell whether the results are still up to date.

The calculation state is a `Calculation<TSettings, TReport>`, shared by the results panel and the plan's rail: it runs
only when asked, can be cancelled, keeps the last report, and says whether that report still belongs to the settings.

**The estimate.** Before you press Calculate, the results header says how long it will take on this device
(`RunEstimate`). Up to 15 seconds that's all; up to 90 an amber note says it may take a while; above that a red note
says it runs up to twice as fast on one's own computer: export the settings and run them with the console app, with
links to the Export page and the home page's download. It is only as good as what it knows of the device
(`DeviceSpeed`):

- **A first measurement.** The first estimate measures this device with a short sample of random futures, about 60
  milliseconds of them (`RunEstimate.MeasureDevice`), so even a first visit gets an estimate that fits. A development
  build runs some hundred times slower than the published site, and its estimates follow.
- **Learning.** Every calculation with random futures that ran a quarter of a second or more measures the device again,
  a cancelled one by the futures it finished. A calculation without them doesn't: a period of the three cases costs less
  than one of a random future, so it would make the next long estimate too short.
- **Only in sight.** A browser slows a hidden page down, so a calculation teaches nothing when the page went out of
  sight while it ran, behind another tab for example.

## Remembering

Everything set on the site is remembered in the browser's own storage (`localStorage`), as the versioned JSON of
`RunnerJson`, and "Reset to example" puts the page's example back in the engine shown. Results are never remembered: a
returning visitor finds their numbers filled in and the page waiting for Calculate. The language, the theme and the
device factor are remembered too. A browser may refuse storage, in a private window for example; the site then works
on and simply doesn't remember.

`SettingsStore` keeps the site's settings file in memory (`Here`) and stores it a list per key, each written as a
settings file that holds only that list. So it's read item by item, as an import is, and an item that can't be read,
such as one written by a later version, costs only itself.

| Key | What it holds |
|---|---|
| `interestengine.settings.general` | the shared settings |
| `interestengine.settings.inflation` | the inflation settings |
| `interestengine.settings.taxes` | the tax settings |
| `interestengine.settings.<page>` | that page's engines, by its key from `SettingsStore.KeyOf`: `compound-interest`, `mortgage`, `pension`, `loan` or `plan` |
| `interestengine.shown.<page>` | the engine the page showed last |

The Export page reads and writes the same storage. The language, the theme and the device factor stay with the device:
they aren't exported.

- **The names are made in the visitor's language** (`SiteNames`): a Dutch visitor's first mortgage is *Hypotheek*, and
  their prices *Nederlands verleden*. A name stays as it was made when the language changes, as it's the visitor's to
  change; the console app makes its names in English.
- **Version 1 is converted once.** What the site stored before the lists, the shared settings with prices, movement,
  currency and one set of tax rules, the presets of one's own under `interestengine.taxpresets`, and one page's settings
  per key, is read by the Runner as a settings file of version 1, imported over the site's defaults and stored the new
  way, and the old presets key is removed. So the presets become tax settings and every page's settings an engine, and
  nothing is lost.
- **The countries' figures are never stored**: they always come from the site itself, so when it starts, rules that
  weren't changed are brought in line with their figures (`TaxFigures.Refresh`), and a correction or a newer year
  reaches every visitor. Changed rules stay as they are.
- **Nothing is ever missing.** When the site starts, an empty list gets its default, a missing kind of engine its
  example, and an engine whose setting is gone the first of the list, so every page can show an engine and calculate.

## Languages

- **English and Dutch.** On the first visit the site takes the first of the browser's preferred languages
  (`navigator.languages`) that it has, and English when there's none. The choice at the foot of the menu is remembered
  and wins from then on.
- **Before the runtime starts.** The runtime runs in one culture from start to end, so `index.html` works the language
  out first and starts Blazor in it (`Blazor.start({ applicationCulture })`). It also sets `<html lang>` and
  translates the few words on the loading screen. A new choice therefore reloads the site.
- **Short strings** use `IStringLocalizer<UiText>` with English as the key language: the code holds the English text,
  and `UiText.nl.resx` the Dutch. A missing translation shows readable English. Resource names don't tell case apart,
  so where a text is needed with a lowercase first letter ("interest" next to "Interest"), the code takes the
  capitalized key and lowers its first letter (`ToLowerFirst`).
- **Long texts** (the main page, "How does this work?", the disclaimers) use named keys in `ContentText.resx` and
  `ContentText.nl.resx`. A few hold a little markup, such as a link or a Dutch term in italics.
- **Messages for the checks** are written here (`IssueText`), from the issue's rule and limit: the Runner names the
  setting and the rule only.
- **Numbers follow the language:** €1,234.56 in English, € 1.234,56 in Dutch (`Formats`). In English, the Dutch terms
  stay in parentheses, as in these docs.

A new language is an entry in `UiLanguage.Supported` and in the list in `index.html`, and two resource files.

## Light and dark

All colors are tokens in `app.css`, with a light set on `:root` and a dark set on `:root[data-theme="dark"]`. A few
lines in `index.html` set the theme before anything is drawn (the stored choice, or else the device's own setting), so
a dark page doesn't flash white while the site loads. The switch at the foot of the menu changes and remembers it.
Dark isn't light turned upside down: the surfaces are deep teal-greys, the accent turns lighter, and shadows mostly
give way to hairlines.

## Charts

The charts are SVG drawn by one Razor component (`BandChart`): bands, lines, stacked bars and markers on one y axis,
with a crosshair and a tooltip that show every value at the point under the pointer. They use the theme's color
tokens, so they follow light and dark without being drawn again, and need no JavaScript: the pointer is followed by an
invisible slice per point. Bands carry plain names: *most likely* for the median, *likely range* for half of the
futures, and *wide range* for 8 in 10. The extremes (the worst or best rate every year) hide behind a checkbox there,
as they lie far outside every future. Without random futures there is one band, from the worst to the best case,
around the expected line. A legend is there whenever a chart has two series or more.

The history's chart (`HistoryChart`) is a small SVG of its own: a bar per year, with the suggested range as a band.

## Left out

- Going back after a failed deploy. A container that doesn't turn healthy is left as it is, for its logs, and the
  previous one is already gone; going back means reverting on `main`, or starting an older image by its hash on the
  server by hand.
- A preview of a pull request somewhere to try it: only `main` is deployed.
- The Inter font isn't bundled yet; the site falls back on the system font. Bundling it means adding its files under
  `wwwroot/fonts` and a `@font-face` in `app.css`.
- An account's own engine table in the plan's results: the table shows each account's balance, not its engine's
  figures.
- Spreading the runs over Web Workers. The runs don't depend on each other, so they could be, without changing a number.
- Other bands than the likely and the wide range. The Runner measures any band a front end asks for, and the console
  app writes them; a chart would need a color and a name for each, and a page a way to pick them.
- A QR code of a settings link, to move from a laptop to a phone: the examples, at about 3,000 characters, would just
  fit one, and it needs a library.
- Running every combination of the lists, as the console app does: `SettingsFile.Runs` is in the Runner, so a page can
  follow. Until then the Export page points to the console app.
- Reordering a list: the first stays the default for new engines.
- Other open tabs of the site keep the settings they had in memory after an import until they're reloaded, and could
  write them back, as when two tabs are edited at once.
- Other currencies, and returns of shares, bonds and homes from the past: they wait for the engines and the data.

## Where to look in the code

`src/InterestEngine.Web/`:

| Location | What's there |
|---|---|
| `Program.cs`, `App.razor`, `_Imports.razor` | Startup, routing and the shared usings. |
| `Layout/MainLayout.razor` | The menu (with Settings below Plan and Export below Settings, the theme switch, the language choice and the second disclaimer), the phone's top bar and drawer, and the first disclaimer. |
| `Pages/Home.razor`, `Pillar.razor`, `EngineCard.razor` | The main page, with the console app's download under "Free, open, and yours to run". |
| `Pages/Engines/` | The four engine pages and their results, `EnginePageBase` (the engine shown and its picker, taking over its settings, checking, resetting, turning random futures on), `Paths` (which path a table shows), `Spread` and `SpreadText` (a figure's value and range, and how they're drawn and worded, for fixed rates, the three cases or the futures) and `Summaries` (the summary lines under Advanced, and the shared line). |
| `Pages/SettingsPage.razor` | The Settings page: the shared settings, the history and its movement line, the prices and the tax rules with their pickers, "used by", the figures and the status line, and deleting a setting that engines use. |
| `Pages/ExportPage.razor` | The Export page: the items to export and the settings that go with them, the file and the link, reading a file or a link, the list of what it holds and does here, asking first, importing and undo. |
| `Components/History/` | `HistoryHint` (what history suggests for a rate, with Use), `HistoryChart` (a series per year with the suggested range) and `HistoryText` (the euro area's name, the kinds of rates, the line, and where the default inflation and movement come from). |
| `Pages/Taxes/` | The rules editor: `TaxRulesEditor` (the folded sections), `IncomeTaxEditor`, `CapitalTaxEditor`, `BracketsEditor` and `YearsFields`, and `TaxText` (the countries' names, where the rules come from, and the summary lines). |
| `Pages/Plan/` | The plan builder: `PlanPage`, the item and its editors, the moment and pot pickers, `PlanRail`, `PlanWords` (the plan in words), `PlanText` (summaries, item names, "used by") and `PlanResults`. |
| `Components/` | The page header, the settings card and its groups, the picker of a list (`ItemPicker`), an engine's picks of prices, tax rules and currency (`EnginePicks`), the tree of items to export or import (`ItemTree`, `ItemRows`), the shared line (`SharedLine`), the form fields (`Components/Forms`, random futures in `ScenarioFields`, how rates move in `MovementFields`, and `IssueLine` for the problems of a whole rule), and the results: `Calculation`, `ResultsPanel`, the estimate, `BandChart`, tiles, tables and the note under a chart without random futures (`CasesNote`) (`Components/Results`). |
| `Formatting/` | `Formats` (amounts, rates, months), `IssueText` (the check messages), `Words` (lists joined with "and") and `FieldUnit`. |
| `Localization/` | The languages, the marker classes of the resource files, `TextCasing`, and `SiteNames` (the names a new item gets, in the visitor's language). |
| `Browser/` | Storage (also the clipboard and the address after `#`), the theme, the language, the remembered settings with a key per list and the engine each page shows (`SettingsStore`, which also converts version 1 once), the helpers on the Runner's engine lists the store needs (`EngineListsExtensions`), and the device factor (`DeviceSpeed`). |
| `Resources/Localization/` | `UiText.nl.resx`, `ContentText.resx` and `ContentText.nl.resx`. |
| `wwwroot/` | `index.html` (theme and language before the runtime starts), `css/app.css`, `js/site.js` and the logos under `img/logo`. |

At the root of the repository, the release:

| Location | What's there |
|---|---|
| `.github/workflows/ci.yml` | CI: restore, build, test and publish, the console app compiled ahead of time included, with warnings as errors. The console app's release runs it too. |
| `.github/workflows/release.yml` | The console app's release, on a version tag: the tests, a native program per platform and a GitHub release (see [console.md](console.md#releasing)). |
| `.github/workflows/deploy.yml` | Build and deploy: the image to GHCR, then the server over SSH. |
| `Dockerfile`, `.dockerignore` | The image: the publish, then the file server with the site in it, and its healthcheck. |
| `Caddyfile` | The file server's configuration: routes in the browser, the pre-compressed files and caching. |
| `docker-compose.yml` | Builds and runs the image locally, on port 8080. |

The site isn't unit-tested: what can go wrong without a browser is tested in `tests/InterestEngine.Runner.Tests`, and
the site itself is checked in the browser, page by page, in both languages, both themes and at phone width.
