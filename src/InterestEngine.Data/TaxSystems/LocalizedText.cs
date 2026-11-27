namespace InterestEngine.Data.TaxSystems;

/// <summary>A text in the languages of the website: English always, and Dutch where it is written.</summary>
/// <param name="En">The English text.</param>
/// <param name="Nl">The Dutch text; <see langword="null"/> when there is none, and then the English is shown.</param>
public sealed record LocalizedText(string En, string? Nl = null)
{
    /// <summary>The text in a language, by its two-letter code.</summary>
    /// <param name="language">The language's code, such as <c>en</c> or <c>nl</c>, in any case.</param>
    /// <returns>The Dutch text for <c>nl</c> when it has one, and the English text otherwise.</returns>
    public string In(string language) =>
        Nl is not null && string.Equals(language, "nl", StringComparison.OrdinalIgnoreCase) ? Nl : En;
}
