namespace InterestEngine.ConsoleApp;

/// <summary>The name a typo most likely meant: <c>mortage</c> for <c>mortgage</c>, <c>--rnus</c> for <c>--runs</c>.</summary>
internal static class Suggestions
{
    /// <summary>" Did you mean 'mortgage'?", or nothing when no name is close enough.</summary>
    /// <param name="typed">What was typed.</param>
    /// <param name="names">The names it may have meant.</param>
    public static string DidYouMean(string typed, IEnumerable<string> names) =>
        Closest(typed, names) is { } name ? $" Did you mean '{name}'?" : "";

    /// <summary>
    /// " Did you mean 'Germany 2025'?" for a name of a settings file, or nothing when none is close enough: the whole name a
    /// typo away, or its start, so Germny finds Germany 2025.
    /// </summary>
    /// <param name="typed">What was typed.</param>
    /// <param name="names">The names it may have meant.</param>
    public static string DidYouMeanName(string typed, IReadOnlyList<string> names)
    {
        var trimmed = typed.Trim();
        if (Closest(trimmed, names) is { } whole)
        {
            return $" Did you mean '{whole}'?";
        }

        if (trimmed.Length < 3)
        {
            return "";
        }

        var allowed = Math.Clamp(trimmed.Length / 3, 1, 3);
        string? closest = null;
        var best = int.MaxValue;
        foreach (var name in names)
        {
            for (var length = trimmed.Length - 1; length <= trimmed.Length + 1; length++)
            {
                if (length > name.Length)
                {
                    break;
                }

                var distance = Distance(trimmed.ToLowerInvariant(), name[..length].ToLowerInvariant());
                if (distance < best)
                {
                    best = distance;
                    closest = name;
                }
            }
        }

        return best <= allowed ? $" Did you mean '{closest}'?" : "";
    }

    /// <summary>The closest name, when it is a typo away: at most a third of the letters, and at most three, differ.</summary>
    public static string? Closest(string typed, IEnumerable<string> names)
    {
        var allowed = Math.Clamp(typed.TrimStart('-').Length / 3, 1, 3);
        string? closest = null;
        var best = int.MaxValue;
        foreach (var name in names)
        {
            var distance = Distance(typed.ToLowerInvariant(), name.ToLowerInvariant());
            if (distance < best)
            {
                best = distance;
                closest = name;
            }
        }

        return best <= allowed ? closest : null;
    }

    /// <summary>
    /// How many letters must be added, removed, changed or swapped with their neighbour to turn one word into the other
    /// (the optimal string alignment distance).
    /// </summary>
    private static int Distance(string first, string second)
    {
        var distances = new int[first.Length + 1, second.Length + 1];
        for (var i = 0; i <= first.Length; i++)
        {
            distances[i, 0] = i;
        }

        for (var j = 0; j <= second.Length; j++)
        {
            distances[0, j] = j;
        }

        for (var i = 1; i <= first.Length; i++)
        {
            for (var j = 1; j <= second.Length; j++)
            {
                var cost = first[i - 1] == second[j - 1] ? 0 : 1;
                var distance = Math.Min(
                    Math.Min(distances[i - 1, j] + 1, distances[i, j - 1] + 1),
                    distances[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && first[i - 1] == second[j - 2] && first[i - 2] == second[j - 1])
                {
                    distance = Math.Min(distance, distances[i - 2, j - 2] + 1);
                }

                distances[i, j] = distance;
            }
        }

        return distances[first.Length, second.Length];
    }
}
