namespace InterestEngine.Core;

/// <summary>An <see cref="IRandomSource"/> backed by <see cref="System.Random"/>. It is not thread-safe.</summary>
public sealed class SystemRandomSource : IRandomSource
{
    // Whole numbers below this, divided by it, give 18 decimal places and never reach 1. Converting a double
    // instead can round up to exactly 1.
    private const long Resolution = 1_000_000_000_000_000_000;

    private readonly Random _random;

    /// <summary>Creates the source.</summary>
    /// <param name="seed">A seed for a reproducible sequence, or <see langword="null"/> for an unpredictable one.</param>
    public SystemRandomSource(int? seed = null)
    {
        _random = seed is { } value ? new Random(value) : new Random();
    }

    /// <inheritdoc />
    public decimal NextFraction() => (decimal)_random.NextInt64(Resolution) / Resolution;

    /// <inheritdoc />
    /// <remarks>The new source is a <see cref="SystemRandomSource"/> seeded with this source's next number.</remarks>
    public IRandomSource Split() => new SystemRandomSource(_random.Next());
}
