namespace InterestEngine.Data;

/// <summary>
/// A source of figures, such as a page of a tax authority, a law, or a statistics table: every tax system version and
/// every rate series names its own.
/// </summary>
/// <param name="Title">What it is, such as <c>Belastingdienst: tarieven box 1 2026</c>.</param>
/// <param name="Url">Where it can be read.</param>
public sealed record Source(string Title, string Url);
