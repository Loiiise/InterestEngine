namespace InterestEngine.Data.TaxSystems;

/// <summary>
/// One version of a country's tax system, described: the year of its figures, the date they were known on, where they come
/// from, what they leave out, and the rules themselves as plain values.
/// </summary>
public sealed class TaxSystemVersion
{
    /// <summary>The country.</summary>
    public required Country Country { get; init; }

    /// <summary>The calendar year of the figures.</summary>
    public required int Year { get; init; }

    /// <summary>
    /// The date the figures were known on, such as the day they were checked. Changes decided after it aren't in them.
    /// </summary>
    public required DateOnly KnownOn { get; init; }

    /// <summary>Where the figures come from, such as the tax authority's own pages and the laws they follow.</summary>
    public IReadOnlyList<TaxSource> Sources { get; init; } = [];

    /// <summary>What the version holds, in plain sentences, such as the laws its rules follow and how a rule was approximated.</summary>
    public IReadOnlyList<LocalizedText> Notes { get; init; } = [];

    /// <summary>What the version leaves out.</summary>
    public IReadOnlyList<LocalizedText> LeftOut { get; init; } = [];

    /// <summary>
    /// The rules, as plain values: <see cref="TaxSystemData.ToTaxSystem"/> builds the engines' system from them.
    /// </summary>
    public required TaxSystemData Rules { get; init; }
}
