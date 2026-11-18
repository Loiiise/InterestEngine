using System.Collections;

namespace InterestEngine.Mortgage;

/// <summary>
/// The results of every loan part of a mortgage in one month: the main part first, then the additional parts in their
/// order.
/// </summary>
/// <remarks>
/// Two instances are equal when they hold equal results in the same order, so mortgage results compare by value.
/// </remarks>
public sealed class MortgagePartResults : IReadOnlyList<MortgagePartPeriodResult>, IEquatable<MortgagePartResults>
{
    /// <summary>Creates the results of a month from the result of every part.</summary>
    /// <param name="parts">The result of every part, the main part first. They are copied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parts"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="parts"/> is empty or contains <see langword="null"/>.
    /// </exception>
    public MortgagePartResults(IEnumerable<MortgagePartPeriodResult> parts) => throw new NotImplementedException();

    /// <inheritdoc />
    public int Count => throw new NotImplementedException();

    /// <inheritdoc />
    public MortgagePartPeriodResult this[int index] => throw new NotImplementedException();

    /// <inheritdoc />
    public IEnumerator<MortgagePartPeriodResult> GetEnumerator() => throw new NotImplementedException();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public bool Equals(MortgagePartResults? other) => throw new NotImplementedException();

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is MortgagePartResults other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => throw new NotImplementedException();
}
