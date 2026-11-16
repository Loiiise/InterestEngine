namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>
/// A deterministic <see cref="IRandomSource"/>: returns the given fractions in order, then keeps repeating the last one.
/// </summary>
internal sealed class StubRandomSource(params decimal[] fractions) : IRandomSource
{
    private int _calls;

    public decimal NextFraction() => fractions[Math.Min(_calls++, fractions.Length - 1)];
}
