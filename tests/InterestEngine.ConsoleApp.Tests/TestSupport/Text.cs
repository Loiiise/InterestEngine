using System.Text.RegularExpressions;

namespace InterestEngine.ConsoleApp.Tests.TestSupport;

/// <summary>Helpers for the program's texts.</summary>
internal static partial class Text
{
    /// <summary>The disclaimer that ends help and every summary, in words, whatever its line breaks.</summary>
    public const string Disclaimer =
        "Not financial advice: this tool runs calculations based on your input. Although presets and approximations of " +
        "historic data are included in the program, these are merely indicators and give no guarantee about the past or " +
        "the future.";

    /// <summary>What a refused name is told about the characters a name may use.</summary>
    public const string NameCharacters =
        "A name uses the letters A to Z and a to z, the digits 0 to 9, '-' and '_', and starts with a letter or digit.";

    /// <summary>The lines of a text that ends each line with '\n', without the empty one after the last.</summary>
    public static IReadOnlyList<string> Lines(string text)
    {
        var lines = text.Split('\n');
        return lines[^1].Length == 0 ? lines[..^1] : lines;
    }

    /// <summary>The text with every run of white space, line ends included, as one space, and trimmed.</summary>
    public static string Words(string text) => Spaces().Replace(text, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
