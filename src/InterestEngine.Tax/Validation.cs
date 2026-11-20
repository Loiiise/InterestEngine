namespace InterestEngine.Tax;

/// <summary>The checks the tax settings share, each throwing for the parameter the settings came in.</summary>
internal static class Validation
{
    /// <summary>Checks that a list and every item in it are there.</summary>
    public static IReadOnlyList<T> Items<T>(IReadOnlyList<T>? items, string description, string? paramName)
        where T : class
    {
        if (items is null)
        {
            throw new ArgumentException($"The list of {description} is null.", paramName);
        }

        foreach (var item in items)
        {
            if (item is null)
            {
                throw new ArgumentException($"One of the {description} is null.", paramName);
            }
        }

        return items;
    }

    /// <summary>Checks that the years of a range are 1 or more, and that it doesn't end before it starts.</summary>
    public static void Years(IYearRange range, string description, string? paramName)
    {
        if (range.FromYear is < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, range.FromYear, $"The first year of {description} is less than 1.");
        }

        if (range.UntilYear is < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, range.UntilYear, $"The last year of {description} is less than 1.");
        }

        if (range.FromYear > range.UntilYear)
        {
            throw new ArgumentException($"The first year of {description} comes after its last.", paramName);
        }
    }

    /// <summary>Checks that no two rules of a timeline apply in the same year.</summary>
    public static void NoOverlap(IReadOnlyList<IYearRange> rules, string description, string? paramName)
    {
        for (var first = 0; first < rules.Count; first++)
        {
            for (var second = first + 1; second < rules.Count; second++)
            {
                if (rules[first].Overlaps(rules[second]))
                {
                    throw new ArgumentException($"Two {description} apply in the same year.", paramName);
                }
            }
        }
    }

    /// <summary>
    /// Checks that brackets are there and that every rate is 0 or more, and at most 1 when <paramref name="atMostOne"/>.
    /// </summary>
    public static void Rates(Brackets? brackets, bool atMostOne, string description, string? paramName)
    {
        if (brackets is null)
        {
            throw new ArgumentException($"The brackets of {description} are null.", paramName);
        }

        foreach (var bracket in brackets)
        {
            if (atMostOne)
            {
                Fraction(bracket.Rate, $"A rate of {description}", paramName);
            }
            else
            {
                NotNegative(bracket.Rate, $"A rate of {description}", paramName);
            }
        }
    }

    /// <summary>Checks that an amount is 0 or more.</summary>
    public static void NotNegative(decimal value, string description, string? paramName)
    {
        if (value < 0m)
        {
            throw new ArgumentOutOfRangeException(paramName, value, $"{description} is negative.");
        }
    }

    /// <summary>Checks that a share or rate is from 0 to 1.</summary>
    public static void Fraction(decimal value, string description, string? paramName)
    {
        if (value is < 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(paramName, value, $"{description} is not from 0 to 1.");
        }
    }
}
