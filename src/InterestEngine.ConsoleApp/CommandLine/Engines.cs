using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>A value an engine can't do without: its place in the command and the flag that names it.</summary>
/// <param name="Placeholder">How usage writes it: <c>&lt;starting amount&gt;</c>.</param>
/// <param name="Flag">The flag that gives it by name: <c>--starting-amount</c>.</param>
/// <param name="About">What it is, for help.</param>
internal sealed record ValueSlot(string Placeholder, string Flag, string About);

/// <summary>An engine as a command names it: the first word, its values in their order, and what it calculates.</summary>
internal sealed record EngineInfo(EngineKind Kind, string Name, string? Alias, string Summary, string About, string Example, IReadOnlyList<ValueSlot> Values)
{
    /// <summary>How a command for the engine is written: <c>interestengine loan &lt;amount&gt; &lt;rate&gt; &lt;term&gt;</c>.</summary>
    public string Usage => $"interestengine {Name} {string.Join(' ', Values.Select(value => value.Placeholder))}";

    /// <summary>The engine's value that a flag gives, if the flag names one.</summary>
    public ValueSlot? ValueOf(string flag) => Values.FirstOrDefault(value => value.Flag == flag);
}

/// <summary>The engines a command can run.</summary>
internal static class Engines
{
    /// <summary>Compound interest, also called savings.</summary>
    public static readonly EngineInfo CompoundInterest = new(
        EngineKind.CompoundInterest,
        "compound-interest",
        "savings",
        "savings or investments that grow",
        "Savings or investments that grow: a starting amount and a yearly return, and with --contribution money that goes " +
        "in (or comes out) each month or year. A return written as a range, like 2%..8%, adds a minimum and a maximum " +
        "scenario, and --runs random futures in between.",
        "interestengine savings 10000 5% 30 --contribution 200",
        [
            new("<starting amount>", "--starting-amount", "what's in the pot at the start, like 10000"),
            new("<return>", "--return", "the yearly return, or a range, like 5% or 2%..8%"),
            new("<years>", "--years", "how many years, in whole years, like 30"),
        ]);

    /// <summary>The loan.</summary>
    public static readonly EngineInfo Loan = new(
        EngineKind.Loan,
        "loan",
        null,
        "a loan with a term or a fixed payment",
        "A loan paid back over a term, as an annuity, linearly or with the interest only, or with a fixed payment that " +
        "runs until it's paid off (--payment). A loan is never taxed.",
        "interestengine loan 15000 7.9% 5",
        [
            new("<amount>", "--amount", "what's borrowed, like 15000"),
            new("<rate>", "--rate", "the yearly rate, or a range, like 7.9% or 5%..9%"),
            new("<term>", "--term", "how long it runs, in years unless it says m, like 5, 5y or 60m"),
        ]);

    /// <summary>The Dutch mortgage.</summary>
    public static readonly EngineInfo Mortgage = new(
        EngineKind.Mortgage,
        "mortgage",
        null,
        "a Dutch mortgage (hypotheek)",
        "A Dutch mortgage (hypotheek) of 30 years unless --term says otherwise, with the rate fixed for the whole term or " +
        "for a fixed-rate period (rentevaste periode) and a follow-up rate after it, loan parts (leningdelen), the home's " +
        "value and, with --tax, the interest deduction (hypotheekrenteaftrek) and the imputed rent (eigenwoningforfait).",
        "interestengine mortgage 350000 4% --fixed-period 10y --follow-up-rate 3%..6%",
        [
            new("<amount>", "--amount", "the whole mortgage, every part included, like 350000"),
            new("<rate>", "--rate", "the rate of the fixed period, like 4%; a range belongs to --follow-up-rate"),
        ]);

    /// <summary>The pension: a lijfrente next to investing the same money.</summary>
    public static readonly EngineInfo Pension = new(
        EngineKind.Pension,
        "pension",
        null,
        "a lijfrente, next to investing the same money",
        "A pension of your own (lijfrente): a yearly contribution during the saving years, then a payout each year. With " +
        "--tax it deducts the contributions now, taxes the payouts later, and compares that with investing the same money " +
        "in box 3 next to it. It counts in years.",
        "interestengine pension 5000 2%..8% 25 20 --tax nl --salary 60000",
        [
            new("<contribution>", "--contribution", "what goes in each year, like 5000"),
            new("<return>", "--return", "the yearly return, or a range, like 5% or 2%..8%"),
            new("<saving years>", "--saving-years", "how many years it's paid in, like 25"),
            new("<payout years>", "--payout-years", "how many years it pays out, like 20"),
        ]);

    /// <summary>A household's plan, from a settings file or the website's example.</summary>
    public static readonly EngineInfo Plan = new(
        EngineKind.Plan,
        "plan",
        null,
        "a household's plan, from a settings file",
        "A household's plan, month by month: income and expenses, savings, investments, loans and pensions, homes with their " +
        "mortgages, milestones and the rules that move money between them, with the taxes of you and a fiscal partner. A " +
        "plan is too big for flags, so it reads a settings file made on the website's Export page or by --save-settings, or " +
        "a share link. --example runs the website's example plan.",
        "interestengine plan --example",
        [
            new("<settings file or link>", "--settings", "a website settings file with a plan, a share link, or - for standard input"),
        ]);

    /// <summary>Every engine, in the order help lists them.</summary>
    public static readonly IReadOnlyList<EngineInfo> All = [CompoundInterest, Loan, Mortgage, Pension, Plan];

    /// <summary>The engine a word names, by its name or its other name, in any case.</summary>
    public static EngineInfo? Find(string word) =>
        All.FirstOrDefault(engine =>
            string.Equals(engine.Name, word, StringComparison.OrdinalIgnoreCase)
            || string.Equals(engine.Alias, word, StringComparison.OrdinalIgnoreCase));

    /// <summary>The engine of a kind.</summary>
    public static EngineInfo Of(EngineKind kind) => All.First(engine => engine.Kind == kind);

    /// <summary>Every name a command can start with.</summary>
    public static IEnumerable<string> Words => All.SelectMany(engine => engine.Alias is { } alias ? [engine.Name, alias] : new[] { engine.Name });
}
