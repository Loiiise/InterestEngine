using InterestEngine.Data;

namespace InterestEngine.Runner;

/// <summary>
/// The names a settings file gives what it makes (<see cref="SettingsFile"/>): an engine is named after its page, an
/// inflation setting after where its figures come from, and a tax setting after the figures it's based on. The Runner and
/// the console app make them in English (<see cref="English"/>); the website makes them in the visitor's language.
/// </summary>
/// <remarks>
/// Names are compared without regard to case or the spaces around them (<see cref="Same"/>), are at most
/// <see cref="MaximumLength"/> characters, and can't be <see cref="All"/>, which the command line uses for every one.
/// </remarks>
public sealed class SettingsNames
{
    /// <summary>The longest name an item of a settings file can have.</summary>
    public const int MaximumLength = 60;

    /// <summary>The word the command line uses for every item of a list, so no item can have it as its name.</summary>
    public const string All = "all";

    private readonly Func<EngineKind, string> engine;
    private readonly Func<TaxChoice, string> tax;

    /// <summary>Creates names in a language of one's own.</summary>
    /// <param name="engine">The name of an engine of each kind, after its page.</param>
    /// <param name="inflation">The name of a new inflation setting.</param>
    /// <param name="tax">The name of a tax setting based on the figures given.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public SettingsNames(Func<EngineKind, string> engine, string inflation, Func<TaxChoice, string> tax)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(inflation);
        ArgumentNullException.ThrowIfNull(tax);
        this.engine = engine;
        Inflation = inflation;
        this.tax = tax;
    }

    /// <summary>
    /// The names in English: <i>Compound interest</i>, <i>Mortgage</i>, <i>Pension</i>, <i>Loan</i> and <i>Plan</i>;
    /// <i>Dutch history</i>; and <i>Netherlands (newest)</i>, <i>Germany 2025</i> or <i>Blank rules</i>.
    /// </summary>
    public static SettingsNames English { get; } = new(
        kind => kind switch
        {
            EngineKind.CompoundInterest => "Compound interest",
            EngineKind.Mortgage => "Mortgage",
            EngineKind.Pension => "Pension",
            EngineKind.Loan => "Loan",
            EngineKind.Plan => "Plan",
            _ => kind.ToString(),
        },
        "Dutch history",
        choice => choice.Kind switch
        {
            TaxChoiceKind.Country when choice.Year is { } year => $"{CountryName(choice.Country)} {year}",
            TaxChoiceKind.Country => $"{CountryName(choice.Country)} (newest)",
            _ => "Blank rules",
        });

    /// <summary>The name of a new inflation setting.</summary>
    public string Inflation { get; }

    /// <summary>The name of an engine of a kind, after its page.</summary>
    /// <param name="kind">The kind of engine.</param>
    public string Engine(EngineKind kind) => engine(kind);

    /// <summary>The name of a tax setting based on the figures given.</summary>
    /// <param name="choice">The figures.</param>
    /// <exception cref="ArgumentNullException"><paramref name="choice"/> is <see langword="null"/>.</exception>
    public string Tax(TaxChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return tax(choice);
    }

    /// <summary>A country's name in English: its name in the code, with a space before every capital but the first.</summary>
    private static string CountryName(Country country)
    {
        var code = country.ToString();
        var name = new System.Text.StringBuilder(code.Length + 4);
        foreach (var letter in code)
        {
            if (char.IsUpper(letter) && name.Length > 0)
            {
                name.Append(' ');
            }

            name.Append(letter);
        }

        return name.ToString();
    }

    /// <summary>Whether two names are the same, without regard to case or the spaces around them.</summary>
    /// <param name="first">A name.</param>
    /// <param name="second">Another name.</param>
    /// <returns><see langword="false"/> when either is <see langword="null"/>.</returns>
    public static bool Same(string? first, string? second) =>
        first is not null && second is not null && string.Equals(first.Trim(), second.Trim(), StringComparison.OrdinalIgnoreCase);
}
