# InterestEngine.Plan

A household plan, month by month: one household's money moves over time across several engines. Its parts:
- **cash**;
- **pots** of savings, investments or loans, and **loans** with a term or a fixed payment;
- **pensions**;
- **homes** with their mortgages;
- an income and spending pattern;
- **milestones** such as a savings goal or buying a home;
- **rules** that decide where the money goes;
- optionally the household's **taxes**, for one taxpayer or for two **fiscal partners**.

It reports the household's net worth and every account, in every scenario and random run.

A typical question it answers: *save up to a goal, buy a house once there's enough for the down payment, then max out
the pension, while rent stops and the mortgage starts. What do we end up with, and how likely is it?*

`PlanCalculator` is an engine built from other engines (see [architecture.md](architecture.md)). It follows one
scenario. `ScenarioPlanCalculator` runs all four scenarios and the random runs, and is the one to use when any rate is
a range.

## Example

```csharp
var savings = new PotAccount
{
    Name = "Spaarrekening",
    Options = new() { Period = Period.Month, AnnualInterestRate = Rate.Range(0.01m, 0.03m), AssetClass = AssetClass.Savings },
};
var investments = new PotAccount
{
    Name = "Beleggingen",
    Options = new() { Period = Period.Month, AnnualInterestRate = Rate.Range(-0.02m, 0.10m), AssetClass = AssetClass.Investments },
};
var carLoan = new LoanAccount                                   // an annuity over 48 months; a debt in box 3
{
    Name = "Autolening", Principal = 15_000m,
    Options = new() { Period = Period.Month, AnnualInterestRate = Rate.Fixed(0.07m), TermInPeriods = 48 },
};
var pension = new PensionAccount
{
    Name = "Lijfrente",
    Options = new() { AnnualInterestRate = Rate.Range(0.02m, 0.08m), AccumulationYears = 30, PayoutYears = 20 },
};

var bank = new MortgageAccount                                  // no principal: borrows the rest of the price
{
    Name = "Bank",
    Options = new() { RepaymentType = MortgageRepaymentType.Annuity, AnnualInterestRate = 0.04m },
};
var family = new MortgageAccount
{
    Name = "Familielening", Principal = 30_000m,
    Options = new() { RepaymentType = MortgageRepaymentType.Linear, AnnualInterestRate = 0.02m },
};

var saved = new Goal { Name = "Spaardoel", Accounts = [savings], Amount = 50_000m };
var house = new HomePurchase
{
    Name = "Huis gekocht",
    Home = new() { Name = "Huis", Value = 350_000m, YearlyCostShare = 0.01m, Mortgages = [bank, family] },
    DownPaymentShare = 0.05m, CostsShare = 0.04m, PaidFrom = [savings], NotBefore = Moment.At(saved),
};

var options = new PlanOptions
{
    AnnualInflationRate = Rate.Range(0.01m, 0.04m),
    Taxation = new Taxation { System = TaxSystemPresets.For(Country.Netherlands, 2026), StartYear = 2026, Income = [new Income { Amount = 65_000m }] },
    CashFlow = new CashFlow
    {
        NetIncomeFromTaxation = true,                            // the salary comes in net, worked out from the gross income
        Rent = new() { Name = "Huur", MonthlyAmount = 1_300m },  // stops once the own home is bought
        LivingCosts = new() { Name = "Levensonderhoud", MonthlyAmount = 1_500m },
    },
    Accounts = [savings, investments, carLoan, pension],
    Milestones = [saved, house],
    Allocation =
    [
        new Save { Account = savings, Until = Moment.At(house) },
        new ContributeToPension { Account = pension, From = Moment.At(house), PaidFrom = [investments] },  // no amount: max out
        new Save { Account = investments, From = Moment.At(house) },
    ],
    Withdrawals = [savings, investments],
};

var months = new ScenarioPlanCalculator(options).CalculatePeriods(startingAmount: 10_000m, periods: 40 * 12);
var boughtIn = months.Select(m => m.Average).FirstOrDefault(r => r.Milestones.Contains(house))?.PeriodNumber;
var netWorthP10 = months[^1].RandomRuns.Distribution(r => r.ClosingBalance.Real).Percentile(10m);
var years = months.Chunk(12).Select(year => year.Summarize()).ToList();                  // forty yearly results
var totalTaxes = months.Summarize().RandomRuns.Distribution(r => r.Taxes.Real).Median;   // over whole runs
```

## The building blocks

### Cash

**`CashOptions`** is the current account: every income comes in here and every expense goes out, and whatever the rules
don't move stays here.

| Option | Meaning |
|---|---|
| `AnnualInterestRate` | 0 % unless set. It is also charged when cash goes below zero, which happens when nothing covers a shortfall. |
| `Reserve`, `ReserveIndexation` | What cash keeps before any `Save` or `ContributeToPension` takes something. It doesn't hold back spending. |
| `AssetClass` | In a taxed plan, the box 3 class of cash; `null` (the default) leaves it untaxed. |

The **starting amount** of a calculation is the cash at the start.

### Cash flow

**`CashFlow`** holds:

| Member | Meaning |
|---|---|
| `Income` | A list of incomes. |
| `Rent` | Paid only in months without an own home. |
| `LivingCosts` | Always paid: food, energy, insurance (*kosten van levensonderhoud*). |
| `OtherExpenses` | A list of other spending. |
| `NetIncomeFromTaxation` | When true, a twelfth of the year's gross `Taxation.Income`, minus the income tax on it alone (social contributions included, where the system has them), comes in every month as one more income; with a fiscal partner, the partner's net income too. |

Each **`CashFlowItem`**:
- has a `MonthlyAmount` in money of year 1;
- follows its `Indexation` (inflation unless set);
- applies from `From` up to, not including, `Until` (see Moments below).

A **`RealTarget`** (`MonthlyAmount`, `Years`) makes an item rise by the same percentage above inflation at each of its
first `Years` yearly raises after it starts, land exactly on the target, then follow inflation: a salary that grows
and then levels off. An item with a real target keeps inflation as its indexation.

Without `NetIncomeFromTaxation`, `Income` holds the net income. The gross `Taxation.Income` then only decides the rate
at which the plan's own items are taxed.

### Moments and windows

A **`Moment`** is the start of a month:

| Moment | Month |
|---|---|
| `Moment.Start` | Month 1. |
| `Moment.Month(n)` | Month *n*. |
| `Moment.Year(n)` | The first month of year *n*. |
| `Moment.At(milestone)` | The month a milestone is reached. In a run that never reaches it, it never comes. |
| `Moment.Never` | Never. |

Windows (`From`/`Until` of items and rules) include the month of `From` and stop before the month of `Until`.

### Accounts

`PlanOptions.Accounts` holds pots, loans and pensions, each with a unique `Name`, referenced by object (value equality).

- **`PotAccount`** (`Options`: monthly `CompoundInterestOptions`; `StartingBalance`): savings or investments, or a
  **loan** when it starts below zero.
  - A loan pot is charged interest on its debt, and deposits pay it off.
  - The plan never withdraws from a pot below zero.
  - A loan pot has no term or payment of its own: a `Repay` rule pays it off. A loan with a term or a fixed payment is
    a `LoanAccount`.
  - In a taxed plan its `Options.AssetClass` makes it one of the household's holdings in box 3. Without one it is
    untaxed, and a box 3 debt in a year it starts below zero, as a loan pot does.
- **`LoanAccount`** (`Options`: `LoanOptions`; `Principal`): a loan with a term or a fixed payment of its own, such as
  a personal loan, a car loan or a revolving credit (see [loan.md](loan.md)).
  - Its options must be monthly and leave the inflation unset.
  - `Principal` is the debt at the start of the plan. The loan runs from month 1 and its term counts from there, so a
    loan that's already running goes in with the term it has left.
  - Its payment is handled like a mortgage's: set aside before any optional rule, paid from cash at the end of the
    month, and covered by `Withdrawals`.
  - Its rate, fixed or a range, is placed at the plan's market position like every rate.
  - In a taxed plan it is a box 3 debt; its interest isn't deductible in the income tax.
  - A loan taken out during the plan isn't covered: no milestone borrows.
- **`PensionAccount`** (`Options`: `PensionOptions`; `StartingBalance`): a lijfrente running from plan year 1, so its
  accumulation and payout years are plan years. A plan can hold several. `HeldByPartner` makes it the fiscal partner's
  (see Taxes below).

The plan decides every deposit and withdrawal and shares its inflation and taxation with the accounts. So an account's
options must leave its own contributions at 0, and its inflation and taxation unset.

### Homes and mortgages

- **`Home`**:
  - has a `Name`, a `Value` (money of year 1; the price for a purchase), a `ValueIndexation` (inflation unless set; any
    `Indexation`, so the value can also grow without following inflation) and `Mortgages`;
  - `IsOwnHome` (true unless set) marks the home lived in; a plan has one own home at most, as homes can't be sold
    yet;
  - `YearlyCostShare` is the running costs (maintenance, insurance, OZB) as a share of the value, paid monthly while
    owned.
- **`PlanOptions.Homes`** are owned from the start; a `HomePurchase` milestone buys one later.
- **`MortgageAccount`** (`Options`: `MortgageOptions`; `Principal`) belongs to exactly one home.
  - For a home owned from the start, `Principal` is the debt still owed and must be set.
  - For a purchase, `Principal` is an amount in money of year 1 that grows with the home's value, and exactly one
    mortgage leaves it unset and borrows the rest.
  - A mortgage's months (term, fixed-rate periods, deduction months) count from its own first month.
  - Its options must leave `HomeValue` at 0, as the value of its home counts. So `Of(mortgage).HomeValue` is 0 and its
    `Equity` is minus the debt; the homes' value is in `PlanPeriodResult.HomeValue`, worked out the same way a
    mortgage works out its own.
  - Loan parts at one lender belong in `MortgageOptions.AdditionalParts`; separate mortgages are for separate loans,
    such as a family loan.

### Milestones

`PlanOptions.Milestones` are checked **every month, in list order**, after the year-start indexation and before any
money moves, on the balances at that moment. A milestone can wait (`NotBefore`) for a moment, including `At` a
milestone *earlier in the list*; both can then be reached in the same month. A reached milestone stays reached, and the
month's result lists it in `Milestones`.

- **`Goal`**: `Accounts` (pots) together hold at least `Amount` (indexed by `AmountIndexation`, inflation unless set).
- **`HomePurchase`**: buys `Home` once its `PaidFrom` pots hold the own funds.
  1. **Own funds** = price × (`DownPaymentShare` + `CostsShare`), where the price is the home's value of that year.
     Only positive balances count.
  2. The own funds are withdrawn from `PaidFrom` in order. The costs (*kosten koper*) count as `Expenses`; the down
     payment goes into the home.
  3. Each mortgage with a principal borrows principal × the home's value index, and the one without borrows price ×
     (1 − down payment) − the others. The principals of a mortgage's `AdditionalParts` grow with the same index, so
     every amount of the purchase stays in money of year 1. That is also why a home whose value fell can still be
     bought: its loan parts shrink with it, rather than leaving the main part less than nothing.
  4. From that month the home counts in net worth, its running costs are paid, and rent stops if it is the own home.

### Rules

`PlanOptions.Allocation` moves money out of cash. Every rule has a `From`/`Until` window.

- **`Repay`** (`Account`, a loan pot; `MonthlyAmount`; `Indexation`, none unless set) is a commitment.
  - It is paid with the spending, before any optional rule, wherever it is listed.
  - It never pays more than the loan owes.
- **`Save`** (`Account`; `Share` of cash above the reserve, 1 unless set; optional `MonthlyAmount` and `Target`
  balance, indexed by `AmountsIndexation`) is optional.
  - It takes its share of what cash holds above the reserve, with the month's mortgage and loan payments set aside, up
    to the monthly amount and up to the target.
  - It can top up a finite wish from its `PaidFrom` pots.
- **`ContributeToPension`** (`Account`; `YearlyAmount`; `AmountIndexation`; `PaidFrom`) is optional too.
  - In the **first month of every plan year** in its window that is one of the pension's accumulation years, it
    contributes from cash above the reserve, then from `PaidFrom`.
  - Without a `YearlyAmount` it **maxes out**: it contributes the year's deduction limit of the pension's holder minus
    what earlier contributions that year, to that holder's pensions, took of it. That needs a taxation with a
    `PensionDeductionLimit`, even one whose rules tax nothing otherwise: that's how the console app runs a plan without
    taxes (see [console.md](console.md#a-plan-without-taxes)).
  - A window starting mid-year first contributes the next January.
- **`Withdrawals`** (pots, in order) refill cash *to zero* when spending, repayments, and mortgage and loan payments take
  it below zero. Each pot gives what it holds; a pot below zero gives nothing. What's still missing takes cash below zero.

The optional rules (`Save` and `ContributeToPension`) take their turns in list order.

## A month, step by step

1. **New year.** At the start of every year after the first, every amount follows its indexation with the inflation of
   the year before:
   - cash flow items (and real targets), the reserve, the rules' amounts and targets;
   - goals, home values (the change counts as return);
   - in a taxed plan the tax year moves on too (each partner's), and the year's net own income is worked out.
2. **Milestones** are checked in order; a purchase buys its home and takes out its mortgages.
3. **Mortgages and loans** work out their payment, due at the end of the month.
4. **Money in and out.**
   - The income comes in, the net own income included, and the spending goes out: rent (if no own home), living
     costs, other expenses and the homes' running costs.
   - The repayments are paid, and the mortgage and loan payments are set aside.
   - `Withdrawals` refill what cash can't pay.
5. **Optional rules.** The `Save` rules, and in the first month of a year the `ContributeToPension` rules, take their
   turns in order.
6. **Engines step.** Cash, every pot, every mortgage and every loan calculate the month; every pension calculates its
   year in the year's last month. The plan's money moves at the start of the month, so it earns the month's interest;
   mortgage and loan payments and pension payouts move at its end.
7. **Year end.** In a taxed plan, at the end of the year's last month, the taxes are settled (see Taxes below).

## The market

The plan starts **one rate path per simulation**:

- Every month the path picks the inflation, which every account shares.
- When any account's rate is a range, the path also picks one **position** from 0 to 1, and every range is placed at
  it: minimum + (maximum − minimum) × position. The ranges are savings and investment rates, loan rates, mortgage
  follow-up rates, pension returns and the cash rate. All rates move together, as one market factor.
- In `Minimum` every rate is at its minimum (the cheapest mortgage included) and inflation at its maximum.

A plan's bad case comes from the percentiles of its random runs, not from `Minimum`. A plan with one pot reproduces the
compound interest calculator exactly, seeded random runs included.

## Pensions inside a monthly plan

The pension engine is yearly; the plan steps it at the end of every plan year:

- **The year's return** is the annual rate itself when it stayed the same all year, and otherwise the twelve monthly
  rates compounded. Inflation is worked out the same way.
- **The contribution** is decided in month 1 and handed to the engine through
  `PensionCalculator.StartSimulation(start, contributions)`.
- **Between year ends** the plan values the pension at what it held plus the return of the months so far.
- **Payouts** come into cash at the end of month 12.

## Taxes

With `PlanOptions.Taxation`, the plan pays the household's taxes. They are settled at the end of every plan year
(`Taxation.StartYear` is the calendar year of plan year 1). This section describes one taxpayer; a household of two
fiscal partners adds the partner's calculation (see Fiscal partners below).

- **Income tax (box 1).** One calculation a year, so everything shares the brackets. It covers:
  - the own income (`Taxation.Income`);
  - minus the deductible part of the year's pension contributions. All pensions share one deduction limit, used in the
    order the contributions are made; a pension's starting balance counts as deducted.
  - plus the taxable part of the payouts. What pays back contributions that weren't deducted comes back tax-free
    (*saldomethode*), per pension.
  - the own home's imputed rent, only for the months it was owned that year;
  - the deductible interest of the own home's mortgages over the year.

  What that changes in the tax on the own income alone (the settlement) is paid from cash, or refunded into it.
  Mortgages of other homes aren't deductible.
- **Taxes on capital (box 3).** One calculation a year for the household (`TaxSystem.CapitalTaxOn`, see
  [tax.md](tax.md)), paid from cash: each rule over the asset classes it covers, and rules alike across the classes as
  one tax with one allowance and one tariff, as box 3 is. It is reported in `PlanPeriodResult.CapitalTax`, with what the
  tariffs applied to and the taxes added up.
  - **Holdings.** Every pot and cash with an asset class, and every home that isn't the own home, from the first
    1 January it is owned. Each counts with what it held on 1 January and its return of the year: its interest, or for a
    home its change in value. Money the plan moves in and out isn't a return. Cash calculates December after the taxes,
    as it pays them, so the plan works out cash's December interest beforehand the way its engine does.
  - **Debts.** The loans, the pots without an asset class that start the year below zero, and the mortgages of the homes
    that aren't the own home, with what they owe on 1 January and the interest charged during the year. How much of it
    counts is up to the system's debt rules: the Dutch rules of 2026 count the debts above €3,800 until 2028, and from 2029 the
    interest on all of them. A mortgage taken out during a year counts from the next 1 January, and its interest at once.
    The own home's mortgages count in the income tax instead.
  - **Losses** carried forward are the household's, from year to year.
  - **Realized gains.** Each pot's engine keeps only the taxes on the gains its withdrawals realize; the plan pays them
    from cash. Cash pays none, because moving money out of cash isn't a sale.
  - **No account pays from itself**, so a pot emptied during a year counts with what it held on 1 January, and cash pays.
- **The engines run untaxed.** The pension and mortgage engines inside the plan run untaxed: `Of(pension).TaxRefund`
  and `Of(mortgage).TaxBenefit` stay 0, though `Of(mortgage).DeductibleInterest` is filled. The joint figures are in
  `PlanPeriodResult.IncomeTax` and `PlanPeriodResult.CapitalTax`.

Left out:
- the parts of the own home's mortgages that aren't deductible, which box 3 counts as debts;
- cash below zero as a debt;
- under the bill, the realized gain on real estate keeps an allowance of its own, and debts don't lower it;
- refunds come at the year end, not monthly through a provisional assessment.

### Fiscal partners

`PlanOptions.FiscalPartner` is a second `Taxation`: the partner's own incomes, state pension year and pension accrual,
under the same system and from the same start year as `PlanOptions.Taxation`. The money stays the household's: one
cash account, one set of rules and milestones. Only the taxes change.

```csharp
var options = new PlanOptions
{
    Taxation = new Taxation { System = TaxSystemPresets.For(Country.Netherlands, 2026), StartYear = 2026, Income = [new Income { Amount = 70_000m }] },
    FiscalPartner = new Taxation
    {
        System = TaxSystemPresets.For(Country.Netherlands, 2026), StartYear = 2026, Income = [new Income { Amount = 30_000m }], StatePensionYear = 2045,
    },
    Accounts = [pension, partnerPension],                       // partnerPension has HeldByPartner = true
    Allocation = [new ContributeToPension { Account = pension }, new ContributeToPension { Account = partnerPension }],
    // …
};
```

- **Box 1, one calculation per partner.** Each partner is taxed on their own income, in their own brackets, at their
  own state pension age.
  - **Pensions.** A pension is the first taxpayer's unless `HeldByPartner` is set. Its contributions are deducted, and
    its payouts taxed, in its holder's calculation. Each partner has a deduction limit of their own, worked out from
    their own income and pension accrual, and shared only by their own pensions; max out fills the holder's limit.
  - **The own home.** Its imputed rent and deductible interest go to one partner every year: the one with whom the two
    calculations together come out lowest, and the first taxpayer when it is the same. That isn't always the higher
    earner: under the Dutch rules a partner whose general tax credit still phases out can gain more from the
    deduction, and once the Wet Hillen is gone the imputed rent of a paid-off home costs less at the lower rate.
  - Each partner's settlement is paid from cash, or refunded into it.
- **Box 3, every amount doubled.** The household's box 3 is calculated with every amount of the capital taxes twice as
  high: the allowance, the brackets of the tariff and of a deemed return, the loss threshold and the debt threshold.
  That is exactly the tax of half the capital and half the debts for each partner, and because the rates only rise
  with the amount, half each is the split that leaves the least tax.
- **Net income.** With `NetIncomeFromTaxation` both partners' net incomes come in.

Left out: splitting the own home between the partners, and tax credits one partner passes on to the other.

## Results

**`PlanPeriodResult`** reports the household's **net worth**: cash + pots + pensions + homes − loans − mortgages.

| Property | Meaning |
|---|---|
| `OpeningBalance`, `ClosingBalance` | Net worth. |
| `Adjustment` | Money from outside, net: `Income` − `Expenses` − `Taxes` + adjustments passed in. Moving money between accounts, or into a home, doesn't change it, apart from the costs of buying. |
| `Interest` | The return of everything: interest on cash and pots, pension returns, the homes' change in value, minus interest on loans, mortgages and cash below zero. |
| `InterestRate` | That return over the net worth it was earned on (opening plus what came in at the start); 0 when that isn't positive. |
| `Income`, `Expenses` | Of the month, deflated at its start. `Expenses` includes running costs and the costs of buying a home, not repayments, mortgage payments or contributions. |
| `Cash` | The cash account's `CompoundInterestPeriodResult`. |
| `Accounts` | A `PlanAccountResults`: every account in the order of `PlanOptions.Accounts`, then the mortgages (homes owned from the start, then purchases in milestone order). Index it by account. |
| `HomeValue` | Every home owned at the end of the month. |
| `Milestones` | A `ReachedMilestones`: those reached this month. |
| `Taxes` | All taxes of the month, refunds below zero, all paid from cash: in month 12 the settlement (both partners'), the household's box 3, and the pots' taxes on realized gains. |
| `IncomeTax` | A `PlanIncomeTax` in month 12 of a taxed plan, `null` otherwise. It holds `OwnIncome`, `DeductedContributions`, `TaxablePayouts`, `ImputedRent`, `DeductibleInterest`, `ExcessImputedRentDeduction`, `TaxableIncome`, `Tax`, `TaxOnOwnIncome` and `Settlement`. With a fiscal partner, the first taxpayer's. |
| `PartnerIncomeTax` | The fiscal partner's `PlanIncomeTax` in month 12, `null` otherwise and without a partner. The own-home figures are filled in the years the partner takes the own home. |
| `CapitalTax` | A `PlanCapitalTax` in month 12 of a taxed plan, `null` otherwise: the household's box 3, also with a fiscal partner. It holds `Capital` and `Debts` (on 1 January, the debts before any threshold), `DebtInterest` and `Return` (of the year), `TaxableAmount`, `Tax` and `LossesCarriedForward`. |
| `Of(account)` | The account engine's own typed result: every month for pots and loans, from the purchase for mortgages, month 12 for pensions, `null` otherwise. A mortgage's own result has no home value: `HomeValue` 0 and `Equity` minus the debt. |

**`PlanAccountResult`** is one account as the plan sees it. Mortgages and loans count below zero. Its fields are
`Account`, `OpeningBalance`, `Deposits`, `Withdrawals`, `Interest`, `ClosingBalance` and `EngineResult`, with:

> opening + deposits − withdrawals + interest = closing.

No account pays a tax from itself: the plan pays every tax from cash.

- A mortgage's `Withdrawals` are what it borrowed, and its `Deposits` its payments.
- A loan's `Deposits` are its payments, and its `Withdrawals` are 0: it starts at minus its principal.
- A pension's `Withdrawals` are its payouts.
- Before its purchase, a mortgage reports zeros.

### Summaries

`months.Summarize()` gives one `PlanPeriodResult` for any run of consecutive months; on the results of
`ScenarioPlanCalculator` it gives one per scenario and random run (see [core.md](core.md)). Net worth combines like
every result. Of the plan's own figures:

- `Income`, `Expenses` and `Taxes` are summed, and `HomeValue` is the last month's.
- `Cash` is summarized as a pot.
- Every account is summarized on its own: the first opening balance, the last closing balance, and the deposits,
  withdrawals and interest summed, so opening + deposits − withdrawals + interest = closing still holds.
- An account's `EngineResult`, and so `Of(account)`, is the summary of the engine results reported in the months covered,
  or `null` when there are none.
  - A pension's covers the plan years whose month 12 is among them: months 7–18 give year 1.
  - A mortgage's starts at its purchase.
- `Milestones` lists every milestone reached in the months covered, in order.
- `IncomeTax` and `PartnerIncomeTax` are summed figure by figure over the year ends among them, and are `null` without
  one.
- `CapitalTax` combines over the same year ends: `Capital` and `Debts` are the first year's, as they are positions on
  1 January, `LossesCarriedForward` is the last year's, and the interest, return, taxable amount and tax are summed.
- `InterestRate` is the monthly return on net worth compounded. A month in which net worth wasn't positive has rate 0,
  so it counts as a month without growth.
- Months of different plans, with other accounts, are rejected.

## Checked when the calculator is created

Beyond each account's own options:

- **Names and references.**
  - Names are unique.
  - Every account a rule, milestone or withdrawal names is in the plan, and named once where it matters.
  - A milestone only waits for one earlier in the list.
  - A mortgage belongs to exactly one home.
- **Homes and purchases.**
  - There is one own home at most.
  - A purchase's principals fit in the price left after the down payment, and a mortgage's loan parts fit in what it
    borrows, both in money of year 1.
  - A purchase without mortgages pays the whole price.
  - A mortgage leaves its home value at 0, as the value of its home counts.
- **Loans.** A loan has options, is monthly, has no inflation of its own and a positive principal; its engine checks the
  rest of its options.
- **Rules.** A `Save` with `PaidFrom` has an amount or a target.
- **Taxes.**
  - The taxation is valid.
  - In a year with a debt rule, its rules on holdings agree across the asset classes, as debts count against capital
    taxed as one: one per class, differing only in their deemed return. In any year, at most one tax that carries losses
    forward, as the household keeps one pool of losses. Rules on realized gains aren't checked.
  - `NetIncomeFromTaxation` and a max-out contribution need a taxation, and max out also a deduction limit. The plan's
    settings in the Runner catch both before (`RequiresTaxes`, `RequiresDeductionLimit`, see
    [runner.md](runner.md#the-plan)).
  - Asset classes are defined values (checked only in a taxed plan).
  - A fiscal partner needs a taxation, is a valid taxation, and has the same system and start year; two systems are
    the same when their rules are equal.
  - A pension held by the partner needs a partner.
- **Ranges.** A range needs a rate selector, or `ScenarioPlanCalculator`; a loan's rate counts too.

`PlanCalculator`'s constructor documents every exception.

## Design decisions

- **The plan owns the money.** Engines keep their own schedules (mortgage payments, pension payouts), but the plan makes
  every other deposit and withdrawal. Accounts with contributions of their own are rejected.
- **One currency per plan.** The plan calculates in `PlanOptions.Currency` (`EUR` unless set): its cash, its own
  result and the holdings of the household's box 3 are in it. Each account's engine calculates in the currency of the
  account's own options. Checking that it is the plan's, and accounts in other currencies, wait for currency
  conversion; with `EUR` the only currency, they can't differ.
- **Rules are plain data**, with no callbacks, so a web form can build a plan. The plan page's `PlanSettings` does:
  its items refer to each other by id, and it maps them onto these records (see [runner.md](runner.md#the-plan)).
- **One market factor** for all rate ranges. Separate correlations per account would need a Core change.
- **Commitments come before choices.** Spending, repayments, and mortgage and loan payments are paid before any
  optional rule, and a shortfall comes from `Withdrawals`.
- **The plan simulates a strategy you describe; it doesn't search for the best one.**
- **Memory.** Every month of every account in every run is kept. Many runs over decades take a lot of memory, so use
  fewer runs when that matters.

## Where to look in the code

`src/InterestEngine.Plan/`:

| File | What's in it |
|---|---|
| `PlanCalculator.cs` | The constructor turns the options into slots and engines: pots, loans, pensions, homes and their mortgages in result order, cash-flow items, rules and turns. Also the private records, `GainsTaxation`, the taxes on realized gains a pot's engine keeps, and `ForPartners`, the doubled capital taxes of fiscal partners. |
| `PlanCalculator.Validation.cs` | Every check, in the order the exceptions are documented. |
| `PlanCalculator.Simulation.cs` | `Amounts`, the year's indexed amounts and real targets. `Month`, the money of one month as it moves. `Simulation`: `Next` and, in month order, `StartMonth`/`StartTaxYear`/`StartCapitalYear` (the box 3 figures on 1 January), `ReachMilestones`/`Buy`, `PayMortgages`/`PayLoans`, `Move` (spending, repayments, withdrawals, turns), `Save`, `Contribute`/`Deduct` (per taxpayer), `GrowPension`, `SettleYear` (one income tax per taxpayer, the choice of the own home, and `CapitalTaxOf`, the household's box 3) and `Report`. |
| `Moment.cs` | Moments and windows. |
| `PlanAccountResults.cs`, `ReachedMilestones.cs` | Collections with value equality. |
| `PlanPeriodResult.cs`, `PlanAccountResult.cs`, `PlanIncomeTax.cs`, `PlanCapitalTax.cs` | The results, and how they combine in a summary of several months (`Combine`). |

The tests in `tests/InterestEngine.Plan.Tests` cover:
- one area per file: cash flow, saving, repaying, withdrawals, milestones, homes, purchases, mortgages, loans, pensions,
  the tax areas (income tax, capital taxes and their debts, max out), net income, validation, fiscal partners (income tax,
  pensions, capital taxes, validation), and summaries (`SummaryTests`);
- parity with the standalone engines;
- generated consistency suites (`FullPlanConsistencyTests`, `TaxedPlanConsistencyTests`, `PartnerPlanConsistencyTests`).

Shorthands are in `TestSupport/Plans.cs` and `TestSupport/PlanTaxes.cs`.
