using InterestEngine.Data;

namespace InterestEngine.Runner;

/// <summary>The figures tax rules are based on: those of a country, of a year or the newest; or nothing, to fill in from scratch.</summary>
/// <remarks>Two choices are equal when all their values are.</remarks>
public sealed record TaxChoice
{
    /// <summary>What kind of figures they are; a country's unless set.</summary>
    public TaxChoiceKind Kind { get; set; } = TaxChoiceKind.Country;

    /// <summary>The country, for <see cref="TaxChoiceKind.Country"/>; the Netherlands unless set.</summary>
    public Country Country { get; set; } = Country.Netherlands;

    /// <summary>
    /// The year of the country's figures; <see langword="null"/> (the default) for the newest, which moves on when the
    /// program gets newer figures.
    /// </summary>
    public int? Year { get; set; }

    /// <summary>The newest figures of a country.</summary>
    /// <param name="country">The country.</param>
    public static TaxChoice Newest(Country country) => new() { Country = country };

    /// <summary>A country's figures of a year, or the newest from before it.</summary>
    /// <param name="country">The country.</param>
    /// <param name="year">The year of the figures.</param>
    public static TaxChoice Of(Country country, int year) => new() { Country = country, Year = year };

    /// <summary>No rules at all, to fill in from scratch.</summary>
    public static TaxChoice Blank() => new() { Kind = TaxChoiceKind.Blank };
}

/// <summary>The kinds of <see cref="TaxChoice"/>.</summary>
public enum TaxChoiceKind
{
    /// <summary>The figures of a country, as the program has them (<c>TaxSystemPresets</c>).</summary>
    Country,

    /// <summary>No rules at all, to fill in from scratch.</summary>
    Blank,
}
