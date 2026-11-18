namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>Generates theory data from every combination of the given values.</summary>
internal static class Grid
{
    public static TheoryData<T1, T2> Of<T1, T2>(IEnumerable<T1> first, IEnumerable<T2> second)
    {
        var data = new TheoryData<T1, T2>();
        foreach (var a in first)
        foreach (var b in second)
        {
            data.Add(a, b);
        }

        return data;
    }

    public static TheoryData<T1, T2, T3> Of<T1, T2, T3>(
        IEnumerable<T1> first,
        IEnumerable<T2> second,
        IEnumerable<T3> third)
    {
        var data = new TheoryData<T1, T2, T3>();
        foreach (var a in first)
        foreach (var b in second)
        foreach (var c in third)
        {
            data.Add(a, b, c);
        }

        return data;
    }

    public static TheoryData<T1, T2, T3, T4> Of<T1, T2, T3, T4>(
        IEnumerable<T1> first,
        IEnumerable<T2> second,
        IEnumerable<T3> third,
        IEnumerable<T4> fourth)
    {
        var data = new TheoryData<T1, T2, T3, T4>();
        foreach (var a in first)
        foreach (var b in second)
        foreach (var c in third)
        foreach (var d in fourth)
        {
            data.Add(a, b, c, d);
        }

        return data;
    }
}
