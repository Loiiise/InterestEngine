using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>Whether a flag takes a value, and whether it can be given more than once.</summary>
internal enum FlagArity
{
    /// <summary>A switch: the flag alone, such as <c>--yearly</c>.</summary>
    Switch,

    /// <summary>A flag with one value, given once.</summary>
    Value,

    /// <summary>A flag with a value that can be given again, each time adding one, such as <c>--part</c>.</summary>
    Repeating,

    /// <summary>
    /// A flag with a list of values, given once: every word after it up to the next flag, a <c>--</c> or the end of the
    /// command, such as <c>--bands 50% 95%</c>.
    /// </summary>
    List,
}

/// <summary>Where help lists a flag.</summary>
internal enum FlagGroup
{
    /// <summary>One of an engine's values, given by its flag instead of its position.</summary>
    Value,

    /// <summary>A flag of one or some engines.</summary>
    Own,

    /// <summary>A flag every engine takes: inflation, the start year, the random futures and the base.</summary>
    EveryEngine,

    /// <summary>A flag about the files and the screen.</summary>
    Output,

    /// <summary>Help and the version.</summary>
    Program,
}

/// <summary>What a flag means for some engines: how its value is written, its default and its help.</summary>
internal sealed record FlagUse
{
    /// <summary>The engines this use is for.</summary>
    public required IReadOnlyList<EngineKind> Engines { get; init; }

    /// <summary>How its value is written in usage, such as <c>&lt;amount&gt;</c>; empty for a switch.</summary>
    public string Placeholder { get; init; } = "";

    /// <summary>What it is without the flag; empty when there's nothing to say.</summary>
    public string Default { get; init; } = "";

    /// <summary>What it does, in a few words, for an engine's list of flags.</summary>
    public required string Summary { get; init; }

    /// <summary>What it does, in full.</summary>
    public required string About { get; init; }

    /// <summary>How to write its value.</summary>
    public string Value { get; init; } = "";

    /// <summary>What it needs to count.</summary>
    public string Needs { get; init; } = "";

    /// <summary>The flags it works with.</summary>
    public string WorksWith { get; init; } = "";

    /// <summary>The files or columns it adds.</summary>
    public string Writes { get; init; } = "";

    /// <summary>A last paragraph.</summary>
    public string After { get; init; } = "";

    /// <summary>Commands that use it.</summary>
    public IReadOnlyList<string> Examples { get; init; } = [];
}

/// <summary>A flag of the command line: its name, its short name, whether it takes a value, and what it means per engine.</summary>
internal sealed class Flag
{
    /// <summary>Its name with the dashes: <c>--runs</c>.</summary>
    public required string Name { get; init; }

    /// <summary>Its short name, such as <c>-o</c>, if it has one.</summary>
    public string? Short { get; init; }

    /// <summary>Whether it takes a value or a list, and whether it can repeat.</summary>
    public FlagArity Arity { get; init; } = FlagArity.Value;

    /// <summary>Where help lists it.</summary>
    public required FlagGroup Group { get; init; }

    /// <summary>What it means, per engine.</summary>
    public required IReadOnlyList<FlagUse> Uses { get; init; }

    /// <summary>Whether it's a switch, which takes no value.</summary>
    public bool IsSwitch => Arity == FlagArity.Switch;

    /// <summary>What it means for an engine; <see langword="null"/> when the engine doesn't take it.</summary>
    public FlagUse? UseFor(EngineKind engine) => Uses.FirstOrDefault(use => use.Engines.Contains(engine));

    /// <summary>Whether an engine takes it.</summary>
    public bool IsFor(EngineKind engine) => UseFor(engine) is not null;

    /// <summary>The engines that take it, in the order help lists them.</summary>
    public IEnumerable<EngineKind> Engines => Uses.SelectMany(use => use.Engines).Distinct().OrderBy(Order);

    private static int Order(EngineKind kind) => kind switch
    {
        EngineKind.CompoundInterest => 0,
        EngineKind.Loan => 1,
        EngineKind.Mortgage => 2,
        EngineKind.Pension => 3,
        _ => 4,
    };
}

/// <summary>Every flag of the command line, with its help.</summary>
internal static class Flags
{
    private const string AmountValue =
        "an amount: digits, at most two decimals after a '.', no thousands separators but _ between digits if you like, like " +
        "350000, 350_000 or 1234.56";

    private const string RangeValue = "a rate with a %, like 5% or 4.25%, or a range lowest first, like 2%..8%";

    private const string GrowthValue =
        "none, to stay the same; inflation, to follow prices; a yearly rate, like 2%; or a rate and a share of inflation, " +
        "like 1%+inflation or 1%+50%inflation";

    private const string IncomeValue =
        "an amount, like 65000, or key=value pairs split by commas: amount=65000,growth=2%,from=2030,until=2055. growth is " +
        "written as --contribution-growth (inflation unless given); from and until are the calendar years it's earned " +
        "(every year unless given).";

    private const string TaxValue =
        "a country by its two-letter code or its name, with its newest rules unless a year follows, like nl:2025; or none, " +
        "to take taxes off. The countries: at, be, bg, hr, cy, ee, fi, fr, de, gr (or el), ie, it, lv, lt, lu, mt, nl, pt, " +
        "sk, si, es, and eu for the European Union; by name netherlands, germany, european-union and so on.";

    private const string ColumnNames =
        "The names are those on the first line of each table. 'interestengine help output' lists them, and the first line " +
        "of a run's own table shows them:\n\n  interestengine loan 15000 7.9% 5 -o - | head -n 1";

    private static readonly EngineKind[] Every =
        [EngineKind.CompoundInterest, EngineKind.Loan, EngineKind.Mortgage, EngineKind.Pension, EngineKind.Plan];
    private static readonly EngineKind[] Savings = [EngineKind.CompoundInterest];
    private static readonly EngineKind[] Loan = [EngineKind.Loan];
    private static readonly EngineKind[] Mortgage = [EngineKind.Mortgage];
    private static readonly EngineKind[] Pension = [EngineKind.Pension];
    private static readonly EngineKind[] Plan = [EngineKind.Plan];

    /// <summary>Every flag, in the order help lists them.</summary>
    public static readonly IReadOnlyList<Flag> All =
    [
        // The engines' values, by their flags.
        new()
        {
            Name = "--starting-amount",
            Group = FlagGroup.Value,
            Uses =
            [
                new()
                {
                    Engines = Savings,
                    Placeholder = "<amount>",
                    Default = "the first value",
                    Summary = "what's in the pot at the start",
                    About = "What's in the pot when the calculation starts. It's compound-interest's first value, <starting amount>: give it by its position or by this flag, not both.",
                    Value = AmountValue,
                    Examples = ["interestengine savings 10000 5% 30", "interestengine savings --starting-amount 10000 --return 5% --years 30"],
                },
            ],
        },
        new()
        {
            Name = "--return",
            Group = FlagGroup.Value,
            Uses =
            [
                new()
                {
                    Engines = Savings,
                    Placeholder = "<rate or range>",
                    Default = "the second value",
                    Summary = "the yearly return",
                    About = "The yearly return on the pot, before taxes. A range, like 2%..8%, is the uncertain return of investments: it adds a minimum and a maximum scenario next to the expected path at its midpoint, and with --runs random futures in between. It's compound-interest's second value, <return>.",
                    Value = RangeValue,
                    Writes = "<name>-minimum.csv and <name>-maximum.csv, with a range",
                    Examples = ["interestengine savings 10000 5% 30", "interestengine savings 10000 2%..8% 30 --runs 1000"],
                },
                new()
                {
                    Engines = Pension,
                    Placeholder = "<rate or range>",
                    Default = "the second value",
                    Summary = "the yearly return on the pot",
                    About = "The yearly return on the pension pot, and with --tax on the money invested next to it. A range, like 2%..8%, adds a minimum and a maximum scenario, and with --runs random futures. It's pension's second value, <return>.",
                    Value = RangeValue,
                    Writes = "<name>-minimum.csv and <name>-maximum.csv, with a range",
                    Examples = ["interestengine pension 5000 5% 25 20", "interestengine pension 5000 2%..8% 25 20 --runs 1000"],
                },
            ],
        },
        new()
        {
            Name = "--years",
            Group = FlagGroup.Value,
            Uses =
            [
                new()
                {
                    Engines = Savings,
                    Placeholder = "<duration>",
                    Default = "the third value",
                    Summary = "how many years",
                    About = "How many years the pot grows. It's compound-interest's third value, <years>. There's no upper limit: a long calculation says beforehand how long it will take.",
                    Value = "whole years: 30 or 30y, or months that make whole years, like 24m",
                    Examples = ["interestengine savings 10000 5% 30", "interestengine savings 10000 5% --years 40"],
                },
                new()
                {
                    Engines = Plan,
                    Placeholder = "<duration>",
                    Default = "the file's",
                    Summary = "how many years",
                    About = "How many years the plan runs, from January of its start year, in place of the years the settings file or the example gives.",
                    Value = "whole years: 30 or 30y, or months that make whole years, like 24m",
                    Examples = ["interestengine plan my-plan.json --years 30"],
                },
            ],
        },
        new()
        {
            Name = "--amount",
            Group = FlagGroup.Value,
            Uses =
            [
                new()
                {
                    Engines = Loan,
                    Placeholder = "<amount>",
                    Default = "the first value",
                    Summary = "what's borrowed",
                    About = "What's borrowed. It's loan's first value, <amount>: give it by its position or by this flag, not both.",
                    Value = AmountValue,
                    Examples = ["interestengine loan 15000 7.9% 5", "interestengine loan --amount 15000 --rate 7.9% --term 5"],
                },
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<amount>",
                    Default = "the first value",
                    Summary = "the whole mortgage",
                    About = "The whole mortgage, every loan part included: with --part, the main part is what's left after the parts. It's mortgage's first value, <amount>.",
                    Value = AmountValue,
                    Examples = ["interestengine mortgage 350000 4%", "interestengine mortgage --amount 350000 --rate 4%"],
                },
            ],
        },
        new()
        {
            Name = "--rate",
            Group = FlagGroup.Value,
            Uses =
            [
                new()
                {
                    Engines = Loan,
                    Placeholder = "<rate or range>",
                    Default = "the second value",
                    Summary = "the yearly rate",
                    About = "The loan's yearly rate. A range, like 5%..9%, adds a minimum and a maximum scenario, and with --runs random futures. It's loan's second value, <rate>; --rate-convention says what a yearly rate means per month.",
                    Value = RangeValue,
                    Examples = ["interestengine loan 15000 7.9% 5", "interestengine loan 15000 5%..9% 5 --runs 1000"],
                },
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<rate>",
                    Default = "the second value",
                    Summary = "the rate of the fixed period",
                    About = "The mortgage's yearly rate, fixed for the whole term or, with --fixed-period, for the fixed-rate period (rentevaste periode). It's one rate, as it's agreed: the rate after the fixed period, which may be a range, is --follow-up-rate. It's mortgage's second value, <rate>.",
                    Value = "a rate with a %, like 4% or 3.85%",
                    Examples = ["interestengine mortgage 350000 4%", "interestengine mortgage 350000 4% --fixed-period 10y --follow-up-rate 3%..6%"],
                },
            ],
        },
        new()
        {
            Name = "--term",
            Group = FlagGroup.Value,
            Uses =
            [
                new()
                {
                    Engines = Loan,
                    Placeholder = "<duration>",
                    Default = "the third value",
                    Summary = "how long it runs",
                    About = "How long the loan runs. With a fixed payment (--payment) it's how long the table goes on: the loan runs until it's paid off, and the summary says when. It's loan's third value, <term>.",
                    Value = "years unless it says m: 5 or 5y for five years, 60m or 18m for months",
                    Examples = ["interestengine loan 15000 7.9% 5", "interestengine loan 15000 7.9% 18m"],
                },
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<duration>",
                    Default = "30y",
                    Summary = "how long it runs",
                    About = "How long the mortgage runs: 30 years unless this says otherwise, as nearly every Dutch mortgage does. A loan part has a term of its own (term= in --part).",
                    Value = "whole years: 25 or 25y, or months that make whole years, like 300m",
                    Examples = ["interestengine mortgage 350000 4% --term 25"],
                },
            ],
        },
        new()
        {
            Name = "--contribution",
            Group = FlagGroup.Value,
            Uses =
            [
                new()
                {
                    Engines = Savings,
                    Placeholder = "<amount>",
                    Default = "0",
                    Summary = "each period; below zero a withdrawal",
                    About = "What goes into the pot each period: each month, or each year with --period year. Below zero it's a withdrawal, taken out each period until the pot is empty; the files then add shortfall and planned_contribution.",
                    Value = "an amount, like 200, or -500 for a withdrawal",
                    WorksWith = "--contribution-growth, how it grows each year; --contribution-timing, at the start or the end of the period",
                    Examples = ["interestengine savings 10000 5% 30 --contribution 200", "interestengine savings 100000 3% 30 --contribution -500"],
                },
                new()
                {
                    Engines = Pension,
                    Placeholder = "<amount>",
                    Default = "the first value",
                    Summary = "what goes in each year",
                    About = "What goes into the pension each year of saving. It's pension's first value, <contribution>. With --tax, what fits in the room to deduct (jaarruimte) is deducted from your taxable income.",
                    Value = AmountValue,
                    WorksWith = "--contribution-growth, how it grows each year",
                    Examples = ["interestengine pension 5000 5% 25 20", "interestengine pension --contribution 5000 --return 5% --saving-years 25 --payout-years 20"],
                },
            ],
        },
        new()
        {
            Name = "--saving-years",
            Group = FlagGroup.Value,
            Uses =
            [
                new()
                {
                    Engines = Pension,
                    Placeholder = "<duration>",
                    Default = "the third value",
                    Summary = "how many years it's paid in",
                    About = "How many years contributions go in before the payouts start. It's pension's third value, <saving years>; 0 starts the payouts at once, from --starting-capital.",
                    Value = "whole years: 25 or 25y",
                    Examples = ["interestengine pension 5000 5% 25 20", "interestengine pension 0 5% 0 20 --starting-capital 100000"],
                },
            ],
        },
        new()
        {
            Name = "--payout-years",
            Group = FlagGroup.Value,
            Uses =
            [
                new()
                {
                    Engines = Pension,
                    Placeholder = "<duration>",
                    Default = "the fourth value",
                    Summary = "how many years it pays out",
                    About = "How many years the pension pays out after the saving years: the pot is spread over them. It's pension's fourth value, <payout years>.",
                    Value = "whole years: 20 or 20y",
                    Examples = ["interestengine pension 5000 5% 25 20"],
                },
            ],
        },
        new()
        {
            Name = "--starting-cash",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Plan,
                    Placeholder = "<amount>",
                    Default = "the file's",
                    Summary = "the cash at the start",
                    About = "The cash the plan starts with, on the current account (betaalrekening) next to the accounts, in place of what the settings file or the example says. The plan's rules move it to the accounts from there.",
                    Value = AmountValue,
                    Examples = ["interestengine plan my-plan.json --starting-cash 5000"],
                },
            ],
        },

        // The engines' own flags.
        new()
        {
            Name = "--period",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Savings,
                    Placeholder = "month|year",
                    Default = "month",
                    Summary = "how often money goes in and interest comes",
                    About = "How often money goes in and interest is added: each month or each year. With a year every row is a year, so --yearly has nothing to add up.",
                    Value = "month or year",
                    Examples = ["interestengine savings 10000 5% 30 --contribution 2400 --period year"],
                },
                new()
                {
                    Engines = Loan,
                    Placeholder = "month|year",
                    Default = "month",
                    Summary = "how often it's paid; yearly needs whole years",
                    About = "How often the loan is paid: each month or each year. Paid yearly, the term must be whole years, and every row is a year.",
                    Value = "month or year",
                    Examples = ["interestengine loan 15000 7.9% 5 --period year"],
                },
            ],
        },
        new()
        {
            Name = "--contribution-growth",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = [EngineKind.CompoundInterest, EngineKind.Pension],
                    Placeholder = "<growth>",
                    Default = "none",
                    Summary = "how the contribution grows each year",
                    About = "How the contribution changes from one year to the next: it stays the same unless this says otherwise. It only counts when there is a contribution.",
                    Value = GrowthValue,
                    Needs = "a contribution: --contribution for compound-interest, <contribution> above 0 for pension",
                    Examples = ["interestengine savings 10000 5% 30 --contribution 200 --contribution-growth inflation", "interestengine pension 5000 5% 25 20 --contribution-growth 2%"],
                },
            ],
        },
        new()
        {
            Name = "--contribution-timing",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Savings,
                    Placeholder = "start|end",
                    Default = "start",
                    Summary = "when in the period the contribution goes in",
                    About = "When the contribution goes in: at the start of each period, so it earns that period's interest, or at the end. It only counts when there is a contribution.",
                    Value = "start or end",
                    Needs = "--contribution",
                    Examples = ["interestengine savings 10000 5% 30 --contribution 200 --contribution-timing end"],
                },
            ],
        },
        new()
        {
            Name = "--rate-convention",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = [EngineKind.CompoundInterest, EngineKind.Loan],
                    Placeholder = "effective|nominal",
                    Default = "effective",
                    Summary = "what a yearly rate means per period",
                    About = "What a yearly rate means per month. effective: the monthly rate compounds to the yearly one, so 5% a year is 0.407% a month. nominal: the yearly rate divided by 12, 0.417% a month, so a year comes to a little more than the rate.",
                    Value = "effective or nominal",
                    Examples = ["interestengine savings 10000 5% 30 --rate-convention nominal"],
                },
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "nominal|effective",
                    Default = "nominal",
                    Summary = "what a yearly rate means per month",
                    About = "What a yearly rate means per month. nominal: the yearly rate divided by 12, the way Dutch mortgages quote their rates, so that's the default. effective: the monthly rate compounds to the yearly one.",
                    Value = "nominal or effective",
                    Examples = ["interestengine mortgage 350000 4% --rate-convention effective"],
                },
            ],
        },
        new()
        {
            Name = "--tax",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Savings,
                    Placeholder = "<country>[:<year>]",
                    Default = "none",
                    Summary = "box 3 on the pot",
                    About = "Taxes the pot as the country's rules tax capital: box 3 on the pot, as the website's compound interest page does. The rules come from the website's presets; --asset-class says how box 3 sees the pot.",
                    Value = TaxValue,
                    WorksWith = "--asset-class",
                    Writes = "the tax, total_tax and deferred_tax columns",
                    Examples = ["interestengine savings 100000 5% 10 --tax nl", "interestengine savings 100000 5% 10 --tax nl:2025 --asset-class savings"],
                },
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<country>[:<year>]",
                    Default = "none",
                    Summary = "the interest deduction (hypotheekrenteaftrek) and the imputed rent",
                    About = "Taxes the mortgage as the country's rules do: the interest deduction (hypotheekrenteaftrek) against your income, and the imputed rent (eigenwoningforfait) on the home's value. The rules come from the website's presets.",
                    Value = TaxValue,
                    Needs = "--income, for the tax on your income, and --home-value, for the imputed rent",
                    WorksWith = "--other-income, --state-pension-year, --deduction-period",
                    Writes = "imputed_rent, excess_imputed_rent_deduction, tax_benefit, net_payment, total_tax_benefit and total_net_payments",
                    Examples = ["interestengine mortgage 350000 4% --tax nl --income 65000 --home-value 400000"],
                },
                new()
                {
                    Engines = Pension,
                    Placeholder = "<country>[:<year>]",
                    Default = "none",
                    Summary = "the deduction now, the tax on the payouts later, and the money invested next to it",
                    About = "Taxes the pension as the country's rules do: the contributions are deducted now, within the room to deduct (jaarruimte), the payouts are taxed later, and the same money invested in box 3 next to it shows what the pension adds. The rules come from the website's presets.",
                    Value = TaxValue,
                    Needs = "--salary, for the room to deduct",
                    WorksWith = "--state-pension, --state-pension-year, --pension-accrual, --other-income, --alternative-asset-class",
                    Writes = "the tax columns, advantage, and the alternative's columns, alternative_opening_balance to alternative_deferred_tax",
                    Examples = ["interestengine pension 5000 5% 25 20 --tax nl --salary 60000"],
                },
                new()
                {
                    Engines = Plan,
                    Placeholder = "<country>[:<year>]",
                    Default = "the file's",
                    Summary = "the household's taxes, or none to take them off",
                    About = "Taxes the plan with the country's rules from the website's presets, in place of the rules of the settings file or the example: the income tax of you and a fiscal partner, with the own home (eigen woning) and the pensions, and box 3 on what the household owns, settled once a year. --tax none takes the taxes off. A net salary worked out from the gross income, or a contribution without an amount, which pays the most that can be deducted, needs taxes: such a plan runs on rules that tax nothing, so the net salary is the whole gross income and the contribution still pays the room to deduct (jaarruimte) of the plan's rules, without the tax benefit.",
                    Value = TaxValue,
                    Writes = "the taxes column and <name>-taxes.csv",
                    Examples = ["interestengine plan my-plan.json --tax nl:2025", "interestengine plan --example --tax none"],
                },
            ],
        },
        new()
        {
            Name = "--asset-class",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Savings,
                    Placeholder = "savings|investments|real-estate",
                    Default = "investments",
                    Summary = "how box 3 sees the pot",
                    About = "How box 3 sees the pot: as savings, investments or real estate, which the rules can tax at different rates. It only counts when the pot is taxed.",
                    Value = "savings, investments or real-estate",
                    Needs = "--tax",
                    Examples = ["interestengine savings 100000 1.5% 10 --tax nl --asset-class savings"],
                },
            ],
        },
        new()
        {
            Name = "--repayment",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Loan,
                    Placeholder = "annuity|linear|interest-only|fixed-payment",
                    Default = "annuity",
                    Summary = "how it's paid back",
                    About = "How the loan is paid back. annuity: the same payment every period; linear: the same repayment every period, so the payments fall; interest-only: only the interest, and the whole amount at the end; fixed-payment: a payment you choose (--payment) until it's paid off. --payment alone makes it a fixed-payment loan.",
                    Value = "annuity, linear, interest-only or fixed-payment",
                    Examples = ["interestengine loan 15000 7.9% 5 --repayment linear"],
                },
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "annuity|linear|interest-only",
                    Default = "annuity",
                    Summary = "how the main part is paid back",
                    About = "How the main part is paid back. annuity: the same payment every month while the rate stays; linear: the same repayment every month; interest-only (aflossingsvrij): only the interest, and the whole part at the end. A loan part has its own (repayment= in --part).",
                    Value = "annuity, linear or interest-only",
                    Examples = ["interestengine mortgage 350000 4% --repayment linear"],
                },
            ],
        },
        new()
        {
            Name = "--payment",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Loan,
                    Placeholder = "<amount>",
                    Summary = "a fixed payment each period; makes it a fixed-payment loan",
                    About = "Pays this much each period until the loan is paid off: it makes the loan a fixed-payment loan, unless --repayment says otherwise, which is refused. The term is then how long the table goes on, and the summary says in which month the loan is paid off.",
                    Value = AmountValue,
                    Examples = ["interestengine loan 15000 7.9% 10 --payment 300"],
                },
            ],
        },
        new()
        {
            Name = "--fixed-period",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<duration>",
                    Default = "the whole term",
                    Summary = "the fixed-rate period (rentevaste periode); 1m makes the rate variable",
                    About = "How long the rate stays fixed: the fixed-rate period (rentevaste periode). After it the rate is --follow-up-rate, which this needs. 1m makes the rate variable from the second month.",
                    Value = "years unless it says m: 10, 10y or 18m",
                    Needs = "--follow-up-rate",
                    Examples = ["interestengine mortgage 350000 4% --fixed-period 10y --follow-up-rate 3%..6%"],
                },
            ],
        },
        new()
        {
            Name = "--follow-up-rate",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<rate or range>",
                    Summary = "the rate after the fixed period; needed with --fixed-period",
                    About = "The rate after the fixed-rate period, which nobody knows yet: a range, like 3%..6%, adds a minimum and a maximum scenario, and with --runs random futures. It counts for the main part after --fixed-period, and for each loan part after its own fixed-period=.",
                    Value = RangeValue,
                    Needs = "--fixed-period, or a fixed-period= in --part",
                    Examples = ["interestengine mortgage 350000 4% --fixed-period 10y --follow-up-rate 3%..6% --runs 1000"],
                },
            ],
        },
        new()
        {
            Name = "--deduction-period",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<duration>",
                    Default = "as the rules allow",
                    Summary = "how long the interest is deductible",
                    About = "How long the main part's interest is deductible, counted from the start: the Dutch rules allow 30 years from when a mortgage began, so a mortgage that moved from an earlier home may have less left. It changes the result when the mortgage is taxed.",
                    Value = "years unless it says m: 20, 20y or 240m",
                    Examples = ["interestengine mortgage 350000 4% --tax nl --income 65000 --home-value 400000 --deduction-period 20y"],
                },
            ],
        },
        new()
        {
            Name = "--part",
            Group = FlagGroup.Own,
            Arity = FlagArity.Repeating,
            Uses =
            [
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<part>",
                    Summary = "another loan part (leningdeel); can repeat",
                    About = "Adds a loan part (leningdeel) next to the main part that <amount> and <rate> describe, as many Dutch mortgages have: say an interest-only part from before 2013 next to an annuity part. Each part has its own principal, rate, repayment and term, and comes out of <amount>: the main part is what's left. Give it once per part.",
                    Value =
                        "key=value pairs, split by commas:\n" +
                        "  principal=50000           what's borrowed in this part      needed\n" +
                        "  rate=3.5%                 its yearly rate                   needed\n" +
                        "  repayment=interest-only   annuity, linear or interest-only  annuity\n" +
                        "  term=30y                  how long it runs, whole years     30y\n" +
                        "  fixed-period=10y          its fixed-rate period; after it,  the whole term\n" +
                        "                            --follow-up-rate\n" +
                        "  deduction-period=20y      how long its interest is          as the rules allow\n" +
                        "                            deductible",
                    Writes = "<name>-parts.csv, a row per part per month; part 1 is the main part",
                    Examples = ["interestengine mortgage 250000 4% --part principal=100000,rate=3.5%,repayment=interest-only"],
                },
            ],
        },
        new()
        {
            Name = "--home-value",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<amount>",
                    Default = "none",
                    Summary = "what the home is worth in the first year; adds the home value and equity",
                    About = "What the home is worth in the first year. It adds the home's value and the equity (overwaarde) to the files and the summary, and a taxed mortgage needs it for the imputed rent (eigenwoningforfait).",
                    Value = AmountValue,
                    WorksWith = "--home-value-growth",
                    Writes = "home_value and equity",
                    Examples = ["interestengine mortgage 350000 4% --home-value 400000"],
                },
            ],
        },
        new()
        {
            Name = "--home-value-growth",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<growth>",
                    Default = "inflation",
                    Summary = "how the home's value grows",
                    About = "How the home's value changes each year: with inflation unless this says otherwise. It only counts when there is a home value.",
                    Value = GrowthValue,
                    Needs = "--home-value",
                    Examples = ["interestengine mortgage 350000 4% --home-value 400000 --home-value-growth 2%"],
                },
            ],
        },
        new()
        {
            Name = "--income",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<income>",
                    Summary = "your income; needed with --tax",
                    About = "Your income from work in the first year, which the interest deduction lowers the tax on. A taxed mortgage needs it. It follows inflation unless growth= says otherwise.",
                    Value = IncomeValue,
                    Needs = "--tax",
                    Examples = ["interestengine mortgage 350000 4% --tax nl --income 65000 --home-value 400000", "interestengine mortgage 350000 4% --tax nl --income amount=65000,growth=2% --home-value 400000"],
                },
            ],
        },
        new()
        {
            Name = "--other-income",
            Group = FlagGroup.Own,
            Arity = FlagArity.Repeating,
            Uses =
            [
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<income>",
                    Summary = "another income; can repeat",
                    About = "Another income in the same tax return, such as a second job, which changes the bracket the interest deduction falls in. Give it once per income.",
                    Value = IncomeValue,
                    Needs = "--tax",
                    Examples = ["interestengine mortgage 350000 4% --tax nl --income 65000 --home-value 400000 --other-income 12000"],
                },
                new()
                {
                    Engines = Pension,
                    Placeholder = "<income>",
                    Summary = "another income; can repeat",
                    About = "Another income in the years of the pension, such as a part-time job after retiring, which changes the tax on the contributions' deduction and on the payouts. Give it once per income.",
                    Value = IncomeValue,
                    Needs = "--tax",
                    Examples = ["interestengine pension 5000 5% 25 20 --tax nl --salary 60000 --other-income amount=8000,from=2051,until=2055"],
                },
            ],
        },
        new()
        {
            Name = "--state-pension-year",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Mortgage,
                    Placeholder = "<year>",
                    Default = "never",
                    Summary = "the first year at the state pension age (AOW), with its lower tax",
                    About = "The first calendar year at the state pension age (AOW), from when the lower tax rates of pensioners count. Without it the whole mortgage is taxed at the rates before that age.",
                    Value = "a year, like 2050",
                    Needs = "--tax",
                    Examples = ["interestengine mortgage 350000 4% --tax nl --income 65000 --home-value 400000 --state-pension-year 2050"],
                },
                new()
                {
                    Engines = Pension,
                    Placeholder = "<year>",
                    Default = "the first payout year",
                    Summary = "the first year of the state pension (AOW)",
                    About = "The first calendar year of the state pension (AOW), from when --state-pension is paid and the lower tax rates of pensioners count. Unless set, it's the first year of the payouts.",
                    Value = "a year, like 2052",
                    Needs = "--tax",
                    Examples = ["interestengine pension 5000 5% 25 20 --tax nl --salary 60000 --state-pension 19500 --state-pension-year 2052"],
                },
            ],
        },
        new()
        {
            Name = "--starting-capital",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Pension,
                    Placeholder = "<amount>",
                    Default = "0",
                    Summary = "already in the pot",
                    About = "What's already in the pension pot when the calculation starts, say from an earlier lijfrente.",
                    Value = AmountValue,
                    Examples = ["interestengine pension 5000 5% 25 20 --starting-capital 10000"],
                },
            ],
        },
        new()
        {
            Name = "--salary",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Pension,
                    Placeholder = "<amount>",
                    Summary = "your salary; needed with --tax, for the room to deduct (jaarruimte)",
                    About = "Your yearly salary during the saving years. A taxed pension needs it: the room to deduct (jaarruimte) comes from it, and so does the rate the contribution is deducted at. It follows inflation.",
                    Value = AmountValue,
                    Needs = "--tax",
                    Examples = ["interestengine pension 5000 5% 25 20 --tax nl --salary 60000"],
                },
            ],
        },
        new()
        {
            Name = "--state-pension",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Pension,
                    Placeholder = "<amount>",
                    Default = "0",
                    Summary = "a year, from the state pension age",
                    About = "The state pension (AOW) a year, in money of the first year, from --state-pension-year on. It counts in the tax on the payouts, and follows inflation.",
                    Value = AmountValue,
                    Needs = "--tax",
                    Examples = ["interestengine pension 5000 5% 25 20 --tax nl --salary 60000 --state-pension 19500"],
                },
            ],
        },
        new()
        {
            Name = "--pension-accrual",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Pension,
                    Placeholder = "<amount>",
                    Default = "0",
                    Summary = "the employer pension's yearly accrual (pensioenaangroei)",
                    About = "What your employer's pension adds each year (pensioenaangroei, the factor A on your pension statement). It makes the room to deduct smaller.",
                    Value = AmountValue,
                    Needs = "--tax",
                    Examples = ["interestengine pension 5000 5% 25 20 --tax nl --salary 60000 --pension-accrual 1500"],
                },
            ],
        },
        new()
        {
            Name = "--alternative-asset-class",
            Group = FlagGroup.Own,
            Uses =
            [
                new()
                {
                    Engines = Pension,
                    Placeholder = "savings|investments|real-estate",
                    Default = "investments",
                    Summary = "the money invested instead",
                    About = "How box 3 sees the money invested next to the pension, the alternative it's compared with: as savings, investments or real estate.",
                    Value = "savings, investments or real-estate",
                    Needs = "--tax",
                    Examples = ["interestengine pension 5000 5% 25 20 --tax nl --salary 60000 --alternative-asset-class savings"],
                },
            ],
        },
        new()
        {
            Name = "--negative-debt",
            Group = FlagGroup.Own,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = [EngineKind.Loan, EngineKind.Mortgage],
                    Summary = "the debt below zero, as the plan shows it",
                    About = "Writes the debt below zero, as the plan does, where a debt counts against what you own: opening_balance, adjustment, interest, closing_balance, total_adjustments and total_interest turn over, with their _real twins. Payments, repayments and the tax columns stay as they are. In the percentiles file the order turns over too: P10 becomes the largest debt.",
                    Examples = ["interestengine loan 15000 7.9% 5 --negative-debt"],
                },
            ],
        },

        // Every engine.
        new()
        {
            Name = "--inflation",
            Group = FlagGroup.EveryEngine,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<rate or range>",
                    Default = "none",
                    Summary = "a year; adds the columns in today's money",
                    About = "Inflation a year. It adds the inflation columns and every money column again in today's money (_real), and a line in today's money to the summary. A range, like 1%..3%, adds a minimum scenario (the lowest rates with the highest inflation) and a maximum one (the other way round), and with --runs random futures. The loan takes one rate, as it only uses inflation for amounts in today's money.",
                    Value = "a rate, like 2%, or a range lowest first, like 1%..3%",
                    Writes = "inflation_rate, real_interest_rate, price_index and the _real columns",
                    Examples = ["interestengine savings 10000 5% 30 --inflation 2%", "interestengine mortgage 350000 4% --inflation 1%..3%"],
                },
            ],
        },
        new()
        {
            Name = "--start-year",
            Group = FlagGroup.EveryEngine,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<year>",
                    Default = "this year",
                    Summary = "the first calendar year",
                    About = "The calendar year the calculation starts in, in January: the year column counts from it, and tax rules and incomes go by calendar year.",
                    Value = "a year, like 2030",
                    Examples = ["interestengine savings 10000 5% 30 --start-year 2030"],
                },
            ],
        },
        new()
        {
            Name = "--runs",
            Group = FlagGroup.EveryEngine,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<number>",
                    Default = "off",
                    Summary = "random futures; 0 turns them off",
                    About = "Runs this many random futures next to the scenarios. In each future, every rate you gave as a range takes its own value each year, somewhere in that range. The spread of the outcomes then shows what's most likely: the summary gives the median, the likely range (P25 to P75) and the wide range (P10 to P90, 8 in 10 futures), and the percentiles file has them for every year. --bands picks other bands.",
                    Value = "a whole number, at least 100, so that ten futures lie beyond each edge of the wide range; wider --bands need more. 1000 is a good start; more futures make the percentiles steadier and take longer. 0 turns them off.",
                    Needs = "a rate written as a range: --return 2%..8%, --rate 5%..9%, --inflation 1%..3% or --follow-up-rate 3%..6%",
                    WorksWith = "--bands, which bands of the futures the summary and the percentiles file give; --seed, where the futures start (the same seed gives the same futures); --movement, how the rates move together from year to year; --correlation and --persistence, a movement of your own",
                    Writes = "<name>-percentiles.csv",
                    After = "A long run says beforehand how long it will take and how much memory it needs, and shows its progress.",
                    Examples = ["interestengine savings 10000 2%..8% 30 --contribution 200 --runs 1000", "interestengine mortgage 350000 4% --fixed-period 10y --follow-up-rate 3%..6% --runs 1000 --seed 7"],
                },
            ],
        },
        new()
        {
            Name = "--bands",
            Group = FlagGroup.EveryEngine,
            Arity = FlagArity.List,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<share>...|fan",
                    Default = "50% 80%",
                    Summary = "the bands of the random futures: shares, or fan",
                    About = "Which bands of the random futures the summary and the percentiles file give. A band is the middle share of the futures: 95% leaves 2.5% of them below it and 2.5% above, so it runs from P2.5 to P97.5. The median is always there. A band shows how far the futures spread, given the ranges you wrote; it isn't a confidence interval, and says nothing of how likely those ranges are.\n\nfan gives six bands at once, for a fan chart: 50% 80% 90% 95% 98% 99%.",
                    Value = "shares with a %, split by spaces, above 0% and below 100% in steps of 0.1%, in any order: 50% 95% or 99.9%; or fan",
                    Needs = "--runs, with ten futures beyond each edge of every band (see below)",
                    Writes = "two columns per band around the median in <name>-percentiles.csv, with every percentile's decimals in its name, like closing_balance_p2_5 and closing_balance_p97_5; and in a plan's <name>-milestones.csv, like period_p2_5",
                    After = "A band needs ten futures beyond each of its edges, or the edge is a guess: 2,000 futures for every percent left outside it, and at least 100, which the standard bands need. The summary shows two bands at most, the narrowest and the widest; the percentiles file has every band.\n\n  band     edges              futures\n  50%      P25 to P75             100\n  80%      P10 to P90             100\n  90%      P5 to P95              200\n  95%      P2.5 to P97.5          400\n  98%      P1 to P99            1,000\n  99%      P0.5 to P99.5        2,000\n  99.9%    P0.05 to P99.95     20,000\n\nA percentiles file of more than 16,384 columns is written in full, and said beforehand: a spreadsheet only opens the first 16,384.",
                    Examples = ["interestengine savings 10000 2%..8% 30 --runs 1000 --bands 50% 95%", "interestengine savings 10000 2%..8% 30 --runs 2000 --bands fan"],
                },
            ],
        },
        new()
        {
            Name = "--seed",
            Group = FlagGroup.EveryEngine,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<number>",
                    Default = "42",
                    Summary = "the same seed gives the same futures",
                    About = "Where the random futures start: the same seed gives the same futures, so a run can be repeated exactly, and another seed shows how much the percentiles still move.",
                    Value = "a whole number, like 7",
                    Needs = "--runs",
                    Examples = ["interestengine savings 10000 2%..8% 30 --runs 1000 --seed 7"],
                },
            ],
        },
        new()
        {
            Name = "--movement",
            Group = FlagGroup.EveryEngine,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "default|independent",
                    Default = "default",
                    Summary = "how the rates move together from year to year",
                    About = "How the rates of the random futures move from year to year. default: a rate tends to stay near last year's (persistence 0.6) and the rates move a little together (correlation 0.2), as history shows; independent: every rate takes a new value each year, on its own. --correlation and --persistence make a movement of your own instead.",
                    Value = "default or independent",
                    Needs = "--runs",
                    Examples = ["interestengine savings 10000 2%..8% 30 --runs 1000 --movement independent"],
                },
            ],
        },
        new()
        {
            Name = "--correlation",
            Group = FlagGroup.EveryEngine,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<-1 to 1>",
                    Default = "0.2",
                    Summary = "a movement of your own: how much the rates move together",
                    About = "How much the rates of the random futures move together, from -1 (always opposite ways) to 1 (always together): a movement of your own, with --persistence, instead of --movement.",
                    Value = "a number from -1 to 1, like 0.5",
                    Needs = "--runs",
                    Examples = ["interestengine savings 10000 2%..8% 30 --inflation 1%..3% --runs 1000 --correlation 0.5"],
                },
            ],
        },
        new()
        {
            Name = "--persistence",
            Group = FlagGroup.EveryEngine,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<0 to 1>",
                    Default = "0.6",
                    Summary = "a movement of your own: how much a rate stays near last year's",
                    About = "How much a rate of the random futures stays near last year's, from 0 (a new value each year) to 1 (it hardly moves): a movement of your own, with --correlation, instead of --movement.",
                    Value = "a number from 0 to 1, like 0.6",
                    Needs = "--runs",
                    Examples = ["interestengine savings 10000 2%..8% 30 --runs 1000 --persistence 0.9"],
                },
            ],
        },
        new()
        {
            Name = "--example",
            Group = FlagGroup.EveryEngine,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "start from the website's example",
                    About = "Starts from the website's example for the engine, as a first visitor sees the page, with the website's shared settings: the Dutch inflation history (0.2% to 4.4%), the newest Dutch tax rules and the start year 2026. Values and flags then change it, so the values are optional.",
                    Examples = ["interestengine mortgage --example", "interestengine mortgage --example --income 70000 --fixed-period 5y"],
                },
            ],
        },
        new()
        {
            Name = "--settings",
            Short = "-s",
            Group = FlagGroup.EveryEngine,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<file, link or ->",
                    Default = "none",
                    Summary = "start from a website settings file",
                    About = "Starts from an engine of the command's kind in a settings file of the website, the one its Export page writes, or in a share link, with the shared settings and the inflation and tax setting it names. The first of its kind runs, unless --engine-settings picks others. - reads the file from standard input. Values and flags then change it, so the values are optional. The plan and from-settings take the file as their value too.",
                    Value = "a file, like my-settings.json, a share link with #settings= in it, or -",
                    WorksWith = "--engine-settings, --tax-settings and --inflation-settings, which pick from it; --save-settings, which writes such a file",
                    Examples = ["interestengine mortgage --settings my-settings.json --income 70000", "interestengine plan my-plan.json", "interestengine from-settings my-settings.json"],
                },
            ],
        },

        new()
        {
            Name = "--engine-settings",
            Group = FlagGroup.EveryEngine,
            Arity = FlagArity.List,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<name>... | all",
                    Default = "the first of its kind; every engine for from-settings",
                    Summary = "the engines of the settings file to run, by name, or all",
                    About = "Picks the engines of the settings file to run, by their names in the file, in the order named; all runs every one. An engine command takes engines of its own kind, and without the flag it runs the first of its kind, saying so when the file has more; from-settings runs every engine without it. Each engine runs with the tax and inflation setting it names, unless --tax-settings or --inflation-settings picks others, and every engine runs under every setting picked.",
                    Value = "names as the file has them, case and the spaces around them aside, split by spaces: a name with a space goes in quotes, like 'Mortgage 2'; or all, alone",
                    Needs = "--settings <file>, or --example",
                    WorksWith = "--tax-settings and --inflation-settings",
                    After = "A command with more than one run lists them first, checks every one before the first calculates, and names each run's files after its engine: 2026-12-07-1432-interestengine-mortgage-2.csv. The list ends at the next flag.",
                    Examples =
                    [
                        "interestengine mortgage -s my-settings.json --engine-settings 'Mortgage 2'",
                        "interestengine mortgage -s my-settings.json --engine-settings all",
                        "interestengine from-settings my-settings.json --engine-settings Mortgage Pension",
                    ],
                },
            ],
        },
        new()
        {
            Name = "--tax-settings",
            Group = FlagGroup.EveryEngine,
            Arity = FlagArity.List,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<name>... | all",
                    Default = "the tax setting each engine names",
                    Summary = "the tax settings of the settings file to run under, by name, or all",
                    About = "Runs every engine under each tax setting of the settings file it names, in the order named, in place of the tax setting each engine names; all runs under every one. A loan isn't taxed, so its runs under different tax settings come out the same, and an engine whose taxes are off runs untaxed. --tax still wins: it gives every run the same rules.",
                    Value = "names as the file has them, split by spaces, a name with a space in quotes, like 'Germany 2025'; or all, alone",
                    Needs = "--settings <file>, or --example",
                    WorksWith = "--engine-settings and --inflation-settings",
                    After = "With more than one tax setting, each run's files have its tax setting's name after the engine's: mortgage-germany-2025.csv.",
                    Examples =
                    [
                        "interestengine mortgage -s my-settings.json --tax-settings all",
                        "interestengine from-settings my-settings.json --tax-settings 'Netherlands (newest)' 'Germany 2025'",
                    ],
                },
            ],
        },
        new()
        {
            Name = "--inflation-settings",
            Group = FlagGroup.EveryEngine,
            Arity = FlagArity.List,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<name>... | all",
                    Default = "the inflation setting each engine names",
                    Summary = "the inflation settings of the settings file to run under, by name, or all",
                    About = "Runs every engine under each inflation setting of the settings file it names, in the order named, in place of the inflation setting each engine names; all runs under every one. An inflation setting brings its inflation and how the rates move in the random futures. --inflation, --movement, --correlation and --persistence still win.",
                    Value = "names as the file has them, split by spaces, a name with a space in quotes, like 'Dutch history'; or all, alone",
                    Needs = "--settings <file>, or --example",
                    WorksWith = "--engine-settings and --tax-settings",
                    After = "With more than one inflation setting, each run's files end in its inflation setting's name: loan-dutch-history.csv.",
                    Examples =
                    [
                        "interestengine savings -s my-settings.json --inflation-settings all",
                        "interestengine from-settings my-settings.json --inflation-settings 'Dutch history' 'Sticky high prices' --runs 2000",
                    ],
                },
            ],
        },

        // The files and the screen.
        new()
        {
            Name = "--output",
            Short = "-o",
            Group = FlagGroup.Output,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<folder or ->",
                    Default = "the current folder",
                    Summary = "where the files go, made if it isn't there; - for standard output",
                    About = "The folder the files go in, made when it isn't there. It can be any folder your system allows, spaces and all. - writes the expected table to standard output instead, and no files; the summary then goes to standard error.",
                    Value = "a folder, like results or ~/finance/2026, or -",
                    Examples = ["interestengine loan 15000 7.9% 5 -o results", "interestengine loan 15000 7.9% 5 -o - | cut -d ';' -f 1,8"],
                },
            ],
        },
        new()
        {
            Name = "--name",
            Group = FlagGroup.Output,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<name>",
                    Default = "the engine",
                    Summary = "the run's name in its files",
                    About = $"The run's name in its file names, in the engine's place: --name house writes 2026-12-07-1432-interestengine-house.csv. Don't type an extension: the program adds .csv, .json or .txt itself. {RunNames.Characters} It isn't one of the names Windows keeps for devices (CON, PRN, AUX, NUL, COM0 to COM9, LPT0 to LPT9), and has at most {RunNames.LongestName} characters, so every file name of a run fits.",
                    Value = "a name, like house, plan-a or Plan_2",
                    Examples = ["interestengine mortgage --example --name house"],
                },
            ],
        },
        new()
        {
            Name = "--run-folder",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "the run's files in a folder of their own, named with the prefix",
                    About = "Puts the run's files in a folder of their own, named with the prefix, and gives the files short names inside it: 2026-12-07-1432-interestengine-mortgage/mortgage.csv.",
                    Examples = ["interestengine mortgage --example --run-folder"],
                },
            ],
        },
        new()
        {
            Name = "--no-prefix",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "no time stamp: short names, which the next run replaces",
                    About = "Leaves the time stamp out of the file names: mortgage.csv instead of 2026-12-07-1432-interestengine-mortgage.csv. The next run with the same name replaces the files, as you then ask for fixed names; without it no run ever replaces a file.",
                    Examples = ["interestengine mortgage --example --no-prefix"],
                },
            ],
        },
        new()
        {
            Name = "--no-tables",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "no CSV files: only the summary",
                    About = "Writes no CSV files, only the summary on the screen. The flags about tables (--separator, --decimal, --yearly, --exact, --columns, --drop-columns and --save-raw-output) don't count then; --save-settings and --save-summary still write their files.",
                    Examples = ["interestengine mortgage --example --no-tables"],
                },
            ],
        },
        new()
        {
            Name = "--save-settings",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "also a website settings file of what ran",
                    About = "Also writes the settings the command ran as a settings file of the website: the shared settings (the start year, inflation, the random futures and the tax choice) and the engine's page. The website's Export page imports it, and --settings reads it again, so it holds the command to keep, edit or run later.",
                    Writes = "<name>-settings.json",
                    Examples = ["interestengine mortgage --example --income 70000 --save-settings", "interestengine plan --example --no-tables --save-settings"],
                },
            ],
        },
        new()
        {
            Name = "--save-summary",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "also the summary as a text file",
                    About = "Also writes the summary to a text file, after the command and the time it started, so you can check up on a run later. It's written with --quiet too, and with --no-tables it's the only file. Together with --save-settings it's everything needed to run it again.",
                    Writes = "<name>-summary.txt",
                    Examples = ["interestengine mortgage --example --save-summary", "interestengine loan 15000 7.9% 5 --no-tables --save-summary"],
                },
            ],
        },
        new()
        {
            Name = "--separator",
            Group = FlagGroup.Output,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<character or tab>",
                    Default = ";",
                    Summary = "what separates the fields",
                    About = "What separates the fields of the files: ;, which spreadsheets in Dutch and most European settings split on, unless this says otherwise. Any one character but the decimal mark, a quote or a line end, or tab for a tab.",
                    Value = "one character, like , or |, or tab",
                    Examples = ["interestengine loan 15000 7.9% 5 --separator ,", "interestengine loan 15000 7.9% 5 --separator tab"],
                },
            ],
        },
        new()
        {
            Name = "--decimal",
            Group = FlagGroup.Output,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<. or ,>",
                    Default = ".",
                    Summary = "the decimal mark in the files",
                    About = "The decimal mark in the files: . unless this says ,. Excel set to Dutch doesn't read 15000.00 as a number, so --decimal , is what it wants. There's never a thousands separator, and values on the command line are always written with a '.'.",
                    Value = ". or ,",
                    Examples = ["interestengine loan 15000 7.9% 5 --decimal ,"],
                },
            ],
        },
        new()
        {
            Name = "--yearly",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "a row per year instead of per month",
                    About = "Writes a row per year instead of per month, adding up each year's months the way the website's yearly table does: money that comes and goes is summed, the balances are the year's first opening and last closing balance, the totals are the last month's, and the rates compound. A loan of 18 months has a last row of six months. The percentiles file stays as it is, and a yearly engine has nothing to add up.",
                    Examples = ["interestengine savings 10000 5% 30 --contribution 200 --yearly"],
                },
            ],
        },
        new()
        {
            Name = "--exact",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "every digit instead of cents",
                    About = "Writes every digit the engine has, instead of amounts to cents and rates and the price index to eight decimals. Everything is calculated with every digit either way: a number is rounded only when it's written.",
                    Examples = ["interestengine loan 15000 7.9% 5 --exact"],
                },
            ],
        },
        new()
        {
            Name = "--columns",
            Group = FlagGroup.Output,
            Arity = FlagArity.List,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<column>...",
                    Summary = "only these columns, in the order named",
                    About = "Writes only the columns it names, in the order named, in every table the run writes, the table -o - writes included. A table keeps the named columns it has; one left with none of them is written empty. A name that no table of the run has, or one named twice, is said before the run starts, and the run goes on.",
                    Value = "the names of the columns, split by spaces, in any case, like period closing_balance; the list ends at the next flag",
                    WorksWith = "--save-raw-output, which writes every table whole as well; not with --drop-columns, as one of the two picks the columns",
                    After = ColumnNames,
                    Examples = ["interestengine loan 15000 7.9% 5 --columns period closing_balance", "interestengine plan --example --columns period account closing_balance"],
                },
            ],
        },
        new()
        {
            Name = "--drop-columns",
            Group = FlagGroup.Output,
            Arity = FlagArity.List,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Placeholder = "<column>...",
                    Summary = "every column but these",
                    About = "Writes every column but the ones it names, in the table's own order, in every table the run writes, the table -o - writes included. A table left with no column is written empty. A name that no table of the run has, or one named twice, is said before the run starts, and the run goes on.",
                    Value = "the names of the columns, split by spaces, in any case, like currency interest_rate; the list ends at the next flag",
                    WorksWith = "--save-raw-output, which writes every table whole as well; not with --columns, as one of the two picks the columns",
                    After = ColumnNames,
                    Examples = ["interestengine loan 15000 7.9% 5 --drop-columns currency interest_rate"],
                },
            ],
        },
        new()
        {
            Name = "--save-raw-output",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "every table whole as well, in a _raw file",
                    About = "Writes every table twice: with the columns --columns or --drop-columns picked, and whole, as a run without them writes it, in a file with _raw before .csv. Without either of them the two are the same, which is said before the run starts; both are written.",
                    WorksWith = "--columns and --drop-columns",
                    Writes = "<name>_raw.csv next to <name>.csv, and so on for every table, like <name>-accounts_raw.csv and <name>-percentiles_raw.csv",
                    Examples = ["interestengine loan 15000 7.9% 5 --columns period closing_balance --save-raw-output"],
                },
            ],
        },
        new()
        {
            Name = "--verbose",
            Short = "-v",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "every step on its own line, with the time",
                    About = "Puts every step on its own line on standard error, with the time: the settings in words, the scenarios, the random futures every second, and every file written. No line is updated in place, so it reads well in a log.",
                    Examples = ["interestengine savings 10000 2%..8% 30 --runs 1000 --verbose"],
                },
            ],
        },
        new()
        {
            Name = "--quiet",
            Short = "-q",
            Group = FlagGroup.Output,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "nothing but errors",
                    About = "Shows nothing but errors: no warning before a long run, no progress and no summary. The exit code still says how it went.",
                    Examples = ["interestengine loan 15000 7.9% 5 -q"],
                },
            ],
        },

        // Help and the version.
        new()
        {
            Name = "--help",
            Short = "-h",
            Group = FlagGroup.Program,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "the engine's help",
                    About = "Shows help: after an engine the engine's help, whatever else the command says, and alone the overview. 'interestengine help <flag>' explains a flag.",
                    Examples = ["interestengine loan --help", "interestengine help --runs"],
                },
            ],
        },
        new()
        {
            Name = "--version",
            Group = FlagGroup.Program,
            Arity = FlagArity.Switch,
            Uses =
            [
                new()
                {
                    Engines = Every,
                    Summary = "the program's version",
                    About = "Shows the program's version and the commit it was built from, like interestengine 1.0.0+3f2a9c1. A build of your own says 0.0.0-dev.",
                    Examples = ["interestengine --version"],
                },
            ],
        },
    ];

    /// <summary>The flag a word names: its name with or without the dashes, or its short name.</summary>
    public static Flag? Find(string word)
    {
        foreach (var flag in All)
        {
            if (flag.Name == word || (flag.Short is { } shortName && shortName == word))
            {
                return flag;
            }
        }

        return null;
    }

    /// <summary>The flag a word names, its dashes optional, as <c>help runs</c> writes it.</summary>
    public static Flag? FindForHelp(string word) =>
        Find(word) ?? (word.StartsWith('-') ? null : Find("--" + word) ?? Find("-" + word));

    /// <summary>The flags of an engine in a group, in the order help lists them.</summary>
    public static IEnumerable<Flag> Of(EngineKind engine, FlagGroup group) =>
        All.Where(flag => flag.Group == group && flag.IsFor(engine));
}
