using System.Text;

namespace InterestEngine.ConsoleApp;

/// <summary>How the program writes names and lists in its texts.</summary>
internal static class Names
{
    /// <summary>A name in kebab-case, as a command writes a choice: <c>InterestOnly</c> as <c>interest-only</c>.</summary>
    public static string Kebab(string name)
    {
        var kebab = new StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            if (char.IsUpper(name[index]) && index > 0)
            {
                kebab.Append('-');
            }

            kebab.Append(char.ToLowerInvariant(name[index]));
        }

        return kebab.ToString();
    }

    /// <summary>A list joined with commas and a last "or": "annuity, linear or interest-only".</summary>
    public static string Or(IEnumerable<string> items) => Join(items, "or");

    /// <summary>A list joined with commas and a last "and": "' ', '.' and '+'".</summary>
    public static string And(IEnumerable<string> items) => Join(items, "and");

    private static string Join(IEnumerable<string> items, string last)
    {
        var list = items.ToList();
        return list.Count switch
        {
            0 => "",
            1 => list[0],
            _ => $"{string.Join(", ", list.Take(list.Count - 1))} {last} {list[^1]}",
        };
    }
}
