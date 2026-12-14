using InterestEngine.Web.Localization;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Formatting;

/// <summary>Words the pages share.</summary>
public static class Words
{
    /// <summary>A list in words: "a", "a and b", "a, b and c".</summary>
    public static string And(IStringLocalizer<UiText> L, IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        _ => L["{0} and {1}", string.Join(", ", items.Take(items.Count - 1)), items[^1]],
    };
}
