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
    private readonly MortgagePartPeriodResult[] _parts;

    /// <summary>Creates the results of a month from the result of every part.</summary>
    /// <param name="parts">The result of every part, the main part first. They are copied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parts"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="parts"/> is empty or contains <see langword="null"/>.
    /// </exception>
    public MortgagePartResults(IEnumerable<MortgagePartPeriodResult> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        MortgagePartPeriodResult[] copy = [.. parts];
        if (copy.Length == 0)
        {
            throw new ArgumentException("At least one part is required.", nameof(parts));
        }

        if (Array.Exists(copy, part => part is null))
        {
            throw new ArgumentException("A part is null.", nameof(parts));
        }

        _parts = copy;
    }

    /// <inheritdoc />
    public int Count => _parts.Length;

    /// <inheritdoc />
    public MortgagePartPeriodResult this[int index] => _parts[index];

    /// <inheritdoc />
    public IEnumerator<MortgagePartPeriodResult> GetEnumerator() =>
        ((IEnumerable<MortgagePartPeriodResult>)_parts).GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public bool Equals(MortgagePartResults? other) =>
        other is not null && (ReferenceEquals(this, other) || _parts.SequenceEqual(other._parts));

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is MortgagePartResults other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var part in _parts)
        {
            hash.Add(part);
        }

        return hash.ToHashCode();
    }
}
