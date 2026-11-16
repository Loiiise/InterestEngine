namespace InterestEngine.Core;

/// <summary>An <see cref="IRandomSource"/> backed by <see cref="System.Random"/>. It is not thread-safe.</summary>
public sealed class SystemRandomSource : IRandomSource
{
    /// <summary>Creates the source.</summary>
    /// <param name="seed">A seed for a reproducible sequence, or <see langword="null"/> for an unpredictable one.</param>
    public SystemRandomSource(int? seed = null)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc />
    public decimal NextFraction() => throw new NotImplementedException();
}
