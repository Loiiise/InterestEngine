using System.Globalization;

namespace InterestEngine.Web.Localization;

/// <summary>The languages the site comes in. A new one is an entry here, in index.html, and two resource files.</summary>
public static class UiLanguage
{
    /// <summary>In the order the switch offers them: the code, and the short label on the switch.</summary>
    public static IReadOnlyList<(string Code, string Label)> Supported { get; } = [("en", "EN"), ("nl", "NL")];

    /// <summary>The language when the browser prefers none of them.</summary>
    public const string Default = "en";

    /// <summary>The language the site is shown in: the culture index.html started the runtime in.</summary>
    public static string Current => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    /// <summary>Whether the site comes in the language.</summary>
    public static bool IsSupported(string code) => Supported.Any(language => language.Code == code);
}
