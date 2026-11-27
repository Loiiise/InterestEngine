namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>
/// A deterministic <see cref="IRandomSource"/>: returns the given fractions in order, then keeps repeating the last one.
/// </summary>
/// <remarks>
/// Every split is the stub itself, so all paths share its fractions. The random runs of a scenario engine, stepped
/// together, then take turns on them, which lets a test say exactly what each run draws.
/// </remarks>
internal sealed class StubRandomSource(params decimal[] fractions) : IRandomSource
{
    private int _calls;

    public decimal NextFraction() => fractions[Math.Min(_calls++, fractions.Length - 1)];

    public IRandomSource Split() => this;
}
