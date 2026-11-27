using System.Globalization;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Localization;

/// <summary>
/// Changes the case of a text's first letter. Resource names are case-insensitive, so "Interest" and "interest" can't
/// both be keys; the lowercase use takes the capitalized key and lowers its first letter, in every language.
/// </summary>
public static class TextCasing
{
    /// <summary>The text with its first letter in lowercase: "Interest" becomes "interest", "Rente" becomes "rente".</summary>
    public static string ToLowerFirst(this LocalizedString text) =>
        text.Value.Length == 0 ? text.Value : char.ToLower(text.Value[0], CultureInfo.CurrentCulture) + text.Value[1..];
}
