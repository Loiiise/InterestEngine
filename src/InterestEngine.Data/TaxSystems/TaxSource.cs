namespace InterestEngine.Data.TaxSystems;

/// <summary>A source of the figures of a version, such as a page of the tax authority or a law.</summary>
/// <param name="Title">What it is, such as <c>Belastingdienst: tarieven box 1 2026</c>.</param>
/// <param name="Url">Where it can be read.</param>
public sealed record TaxSource(string Title, string Url);
