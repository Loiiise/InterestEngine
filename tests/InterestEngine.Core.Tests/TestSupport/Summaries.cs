using System.Reflection;

namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>How a money figure of a result combines in a summary of several periods.</summary>
internal enum Rule
{
    /// <summary>Money that moves in the periods: the figures of the periods added up, nominal and real alike.</summary>
    Sum,

    /// <summary>A figure of the start: the first period's.</summary>
    First,

    /// <summary>A figure of a moment at the end, such as a balance or a running total: the last period's.</summary>
    Last,
}

/// <summary>Shorthands and checks for summaries of several periods (<c>PeriodResultExtensions.Summarize</c>).</summary>
internal static class Summaries
{
    /// <summary>How the money figures every period result has combine.</summary>
    public static IReadOnlyDictionary<string, Rule> BaseRules { get; } = new Dictionary<string, Rule>
    {
        [nameof(PeriodResult.OpeningBalance)] = Rule.First,
        [nameof(PeriodResult.Adjustment)] = Rule.Sum,
        [nameof(PeriodResult.Interest)] = Rule.Sum,
        [nameof(PeriodResult.ClosingBalance)] = Rule.Last,
        [nameof(PeriodResult.TotalAdjustments)] = Rule.Last,
        [nameof(PeriodResult.TotalInterest)] = Rule.Last,
    };

    /// <summary>
    /// The figures of a period with recognisable values, which differ per period number. They needn't add up: the
    /// tests that use them are about how each figure combines, not about how an engine works it out.
    /// </summary>
    public static PeriodResult Figures(
        int periodNumber,
        decimal interestRate = 0.01m,
        decimal inflationRate = 0.005m,
        int periodCount = 1)
    {
        var seed = periodNumber * 100m;
        return new PeriodResult
        {
            PeriodNumber = periodNumber,
            PeriodCount = periodCount,
            Currency = Currency.EUR,
            InterestRate = interestRate,
            InflationRate = inflationRate,
            RealInterestRate = (1m + interestRate) / (1m + inflationRate) - 1m,
            PriceIndex = 1m + periodNumber / 100m,
            OpeningBalance = new Amount(seed + 1m, seed + 0.5m),
            Adjustment = new Amount(seed + 2m, seed + 1.5m),
            Interest = new Amount(seed + 3m, seed + 2.5m),
            ClosingBalance = new Amount(seed + 4m, seed + 3.5m),
            TotalAdjustments = new Amount(seed + 5m, seed + 4.5m),
            TotalInterest = new Amount(seed + 6m, seed + 5.5m),
        };
    }

    /// <summary>Every public money figure of a result type, its own and those it inherits.</summary>
    public static IReadOnlyList<PropertyInfo> AmountFigures(Type type) =>
        [.. type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.PropertyType == typeof(Amount))];

    /// <summary>
    /// Gives every money figure of two results a value of its own, so a summary of the two shows which rule each figure
    /// followed: the first gets (1,000 + i, 500 + i) and the second (20,000 + 10i, 7,000 + 10i) for the i-th figure.
    /// The results are changed in place; they must be fresh instances.
    /// </summary>
    public static void GiveDistinctAmounts<TResult>(TResult first, TResult second)
        where TResult : PeriodResult
    {
        var figures = AmountFigures(typeof(TResult));
        for (var index = 0; index < figures.Count; index++)
        {
            figures[index].SetValue(first, new Amount(1_000m + index, 500m + index));
            figures[index].SetValue(second, new Amount(20_000m + 10m * index, 7_000m + 10m * index));
        }
    }

    /// <summary>
    /// Checks that the rules name every money figure of the result type, the base figures included, and that every
    /// figure of the summary of <paramref name="first"/> and <paramref name="second"/> followed its rule.
    /// </summary>
    /// <param name="summary">The summary of the two results.</param>
    /// <param name="first">The first result.</param>
    /// <param name="second">The result of the period right after it.</param>
    /// <param name="ownRules">The rules of the figures the result type adds to <see cref="PeriodResult"/>.</param>
    public static void ShouldFollowRules<TResult>(
        this TResult summary,
        TResult first,
        TResult second,
        IReadOnlyDictionary<string, Rule> ownRules)
        where TResult : PeriodResult
    {
        var rules = BaseRules.Concat(ownRules).ToDictionary(rule => rule.Key, rule => rule.Value);
        var figures = AmountFigures(typeof(TResult));

        figures.Select(figure => figure.Name).Order().ShouldBe(
            rules.Keys.Order(),
            customMessage: $"every money figure of {typeof(TResult).Name} needs a rule, and every rule a figure");

        foreach (var figure in figures)
        {
            var a = (Amount)figure.GetValue(first)!;
            var b = (Amount)figure.GetValue(second)!;
            var expected = rules[figure.Name] switch
            {
                Rule.Sum => new Amount(a.Nominal + b.Nominal, a.Real + b.Real),
                Rule.First => a,
                _ => b,
            };

            ((Amount)figure.GetValue(summary)!).ShouldBe(expected, $"{figure.Name} should follow {rules[figure.Name]}");
        }
    }

    /// <summary>Compares an amount to 20 significant digits, nominal and real.</summary>
    public static void ShouldBeApproximately(this Amount actual, Amount expected, decimal? scale = null, string? figure = null)
    {
        var nominalMagnitude = Math.Max(Math.Abs(scale ?? expected.Nominal), 1m);
        var realMagnitude = Math.Max(Math.Abs(scale ?? expected.Real), 1m);
        actual.Nominal.ShouldBe(expected.Nominal, nominalMagnitude * 1e-20m, $"{figure} (nominal)");
        actual.Real.ShouldBe(expected.Real, realMagnitude * 1e-20m, $"{figure} (real)");
    }

    /// <summary>
    /// Compares two results figure by figure to 20 significant digits: every money figure, the rates and the price index.
    /// The period numbers must be equal. Two summaries of the same periods worked out in a different order add up their
    /// figures in a different order, so they can differ in the last of decimal's digits.
    /// </summary>
    public static void ShouldMatch<TResult>(this TResult actual, TResult expected, decimal? scale = null)
        where TResult : PeriodResult
    {
        actual.GetType().ShouldBe(expected.GetType());
        actual.PeriodNumber.ShouldBe(expected.PeriodNumber);
        actual.PeriodCount.ShouldBe(expected.PeriodCount);
        actual.InterestRate.ShouldBeApproximately(expected.InterestRate);
        actual.InflationRate.ShouldBeApproximately(expected.InflationRate);
        actual.RealInterestRate.ShouldBeApproximately(expected.RealInterestRate);
        actual.PriceIndex.ShouldBeApproximately(expected.PriceIndex);

        foreach (var figure in AmountFigures(actual.GetType()))
        {
            ((Amount)figure.GetValue(actual)!).ShouldBeApproximately(
                (Amount)figure.GetValue(expected)!,
                scale,
                figure.Name);
        }
    }

    /// <summary>The results of the periods <paramref name="from"/> up to and including <paramref name="to"/>, from 1.</summary>
    public static IReadOnlyList<T> Span<T>(this IReadOnlyList<T> results, int from, int to) =>
        [.. results.Skip(from - 1).Take(to - from + 1)];

    /// <summary>A figure of every result added up, nominal and real, without the summary's own arithmetic.</summary>
    public static Amount Summed<T>(this IEnumerable<T> results, Func<T, Amount> figure)
    {
        var nominal = 0m;
        var real = 0m;
        foreach (var result in results)
        {
            var amount = figure(result);
            nominal += amount.Nominal;
            real += amount.Real;
        }

        return new Amount(nominal, real);
    }

    /// <summary>
    /// How much a running total grew over the periods <paramref name="from"/> up to and including <paramref name="to"/>:
    /// its value in the last of them minus its value in the period before the first, which is 0 before period 1.
    /// </summary>
    public static Amount Growth<T>(this IReadOnlyList<T> results, int from, int to, Func<T, Amount> total)
    {
        var end = total(results[to - 1]);
        var start = from > 1 ? total(results[from - 2]) : default;
        return new Amount(end.Nominal - start.Nominal, end.Real - start.Real);
    }

    /// <summary>The rates of the periods compounded: Π(1 + rate) - 1.</summary>
    public static decimal Compounded<T>(this IEnumerable<T> results, Func<T, decimal> rate) =>
        results.Aggregate(1m, (product, result) => product * (1m + rate(result))) - 1m;

    /// <summary>
    /// The spans the generated tests summarize for <paramref name="periods"/> periods: all of them, the first alone, the
    /// second half and the middle.
    /// </summary>
    public static IEnumerable<(int From, int To)> SpansOf(int periods)
    {
        yield return (1, periods);
        yield return (1, 1);
        if (periods > 1)
        {
            yield return (periods / 2 + 1, periods);
        }

        if (periods > 2)
        {
            yield return (2, periods - 1);
        }
    }
}
