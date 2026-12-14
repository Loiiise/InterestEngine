using System.Globalization;
using System.Text;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// The names of a run's files: the stamp of the time it started, the program's name, the run's name and what each file
/// holds, such as <c>2026-12-07-1432-interestengine-mortgage-minimum.csv</c>.
/// </summary>
internal static class RunNames
{
    /// <summary>
    /// The longest name: a file name can have 255 characters, and the longest a run makes adds 35 for the prefix with a
    /// number (<c>2026-12-07-1432-999-interestengine-</c>) and 25 for the longest ending, the raw accounts of the minimum
    /// scenario with <c>--save-raw-output</c> (<c>-accounts-minimum_raw.csv</c>).
    /// </summary>
    public const int LongestName = 195;

    /// <summary>The longest path, folder included, that Excel on Windows opens; a longer one gets a warning.</summary>
    public const int LongestPath = 218;

    /// <summary>What a refused name is told about the characters a name may use.</summary>
    public const string Characters =
        "A name uses the letters A to Z and a to z, the digits 0 to 9, '-' and '_', and starts with a letter or digit.";

    private static readonly string[] Extensions = [".csv", ".json", ".txt"];

    /// <summary>
    /// Why a name can't be used, or <see langword="null"/> when it can: it uses the letters A to Z and a to z, the digits,
    /// '-' and '_', starts with a letter or digit, isn't a device name Windows keeps, and has at most
    /// <see cref="LongestName"/> characters.
    /// </summary>
    public static string? Problem(string name)
    {
        if (name.Length == 0)
        {
            return $"--name '' can't be used: a name has at least one character. {Characters}";
        }

        if (name.Contains('/', StringComparison.Ordinal) || name.Contains('\\', StringComparison.Ordinal))
        {
            return $"--name '{name}' can't be used: a name has no folder. The folder goes in -o, like -o results --name house.";
        }

        foreach (var extension in Extensions)
        {
            if (name.EndsWith(extension, StringComparison.OrdinalIgnoreCase) && Problem(name[..^extension.Length]) is null)
            {
                return $"--name takes a name without extension, like --name {name[..^extension.Length]}: the program adds .csv, " +
                    ".json and .txt itself.";
            }
        }

        var others = new List<string>();
        foreach (var rune in name.EnumerateRunes())
        {
            if (!IsNameCharacter(rune) && Named(rune) is var named && !others.Contains(named))
            {
                others.Add(named);
            }
        }

        if (others.Count > 0)
        {
            return $"--name '{name}' can't be used: {Names.And(others)} can't be in a name. {Characters}";
        }

        if (name[0] is '-' or '_')
        {
            return $"--name '{name}' can't be used: it starts with '{name[0]}'. {Characters}";
        }

        if (IsDeviceName(name))
        {
            return $"--name '{name}' can't be used: Windows keeps that name for a device, even with an extension, so a file " +
                "can't have it there. Any other name will do.";
        }

        if (name.Length > LongestName)
        {
            return $"--name can't be used: it has {name.Length.ToString("N0", CultureInfo.InvariantCulture)} characters, " +
                $"and a name has at most {LongestName}, so every file name of a run fits in the 255 characters a file name can have.";
        }

        return null;
    }

    /// <summary>
    /// A name of a settings file written the way a file name has it, for the files of a command with more than one run:
    /// lowercase, accents dropped, and every run of other characters one '-', so Mortgage 2 becomes mortgage-2 and
    /// Lening Één (auto) becomes lening-een-auto. Empty when nothing of it is left.
    /// </summary>
    public static string Slug(string name)
    {
        var text = new StringBuilder(name.Length);
        var dash = false;
        foreach (var character in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(character);
            if (lower is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_')
            {
                text.Append(lower);
                dash = false;
            }
            else if (!dash && text.Length > 0)
            {
                text.Append('-');
                dash = true;
            }
        }

        var slug = text.ToString().TrimEnd('-');
        return IsDeviceName(slug) ? slug + "-run" : slug;
    }

    /// <summary>The stamp of a run that starts at a local time: <c>2026-12-07-1432</c>, to the minute and without a colon.</summary>
    public static string Stamp(DateTime localTime) => localTime.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture);

    private static bool IsNameCharacter(Rune rune) =>
        rune.Value is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-' or '_';

    /// <summary>A character as a refusal names it: in quotes, or by its code when it can't be seen, such as U+00A0.</summary>
    private static string Named(Rune rune)
    {
        var visible = rune.Value == ' ' || Rune.GetUnicodeCategory(rune) switch
        {
            UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator
                or UnicodeCategory.ParagraphSeparator or UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark
                or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned => false,
            _ => true,
        };
        return visible ? $"'{rune}'" : $"U+{rune.Value:X4}";
    }

    /// <summary>Whether Windows keeps the name for a device: CON, PRN, AUX, NUL, COM0 to COM9 or LPT0 to LPT9, in any case.</summary>
    private static bool IsDeviceName(string name) =>
        name.ToUpperInvariant() is "CON" or "PRN" or "AUX" or "NUL"
        || (name.Length == 4
            && (name.StartsWith("COM", StringComparison.OrdinalIgnoreCase) || name.StartsWith("LPT", StringComparison.OrdinalIgnoreCase))
            && char.IsAsciiDigit(name[3]));
}
