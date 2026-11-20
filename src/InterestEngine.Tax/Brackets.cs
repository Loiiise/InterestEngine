using System.Collections;
using System.Runtime.CompilerServices;

namespace InterestEngine.Tax;

/// <summary>
/// Rates that apply to the parts of an amount (schijven): each <see cref="Bracket"/> taxes the part from where it starts
/// up to where the next one starts, and the last one everything above it.
/// </summary>
/// <remarks>
/// <para>
/// Every percentage of an amount uses it: the brackets of an income tax, the tariff of a capital tax, a deemed return
/// that differs by wealth, an imputed rent on a home value, and the build-up and phase-out of a tax credit.
/// </para>
/// <para>
/// The first bracket starts at 0 and every next one starts higher. No brackets at all apply nothing. A collection
/// expression creates them: <c>[new(0m, 0.3575m), new(38_883m, 0.3756m), new(78_426m, 0.4950m)]</c>. Two instances
/// are equal when they hold equal brackets in the same order.
/// </para>
/// </remarks>
[CollectionBuilder(typeof(Brackets), nameof(Create))]
public sealed class Brackets : IReadOnlyList<Bracket>, IEquatable<Brackets>
{
    private readonly Bracket[] _brackets;

    /// <summary>Creates brackets.</summary>
    /// <param name="brackets">The brackets, from the lowest. They are copied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="brackets"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The first bracket doesn't start at 0, or a bracket doesn't start higher than the one before it.
    /// </exception>
    public Brackets(IEnumerable<Bracket> brackets)
    {
        _brackets = [.. brackets];
    }

    /// <summary>No brackets: they apply nothing to any amount.</summary>
    public static Brackets Empty { get; } = new([]);

    /// <inheritdoc />
    public int Count => _brackets.Length;

    /// <inheritdoc />
    public Bracket this[int index] => _brackets[index];

    /// <summary>Creates brackets from a collection expression.</summary>
    /// <param name="brackets">The brackets, from the lowest.</param>
    /// <exception cref="ArgumentException">
    /// The first bracket doesn't start at 0, or a bracket doesn't start higher than the one before it.
    /// </exception>
    public static Brackets Create(ReadOnlySpan<Bracket> brackets) => new(brackets.ToArray());

    /// <summary>One rate on the whole amount.</summary>
    /// <param name="rate">The rate, as a fraction.</param>
    public static Brackets Flat(decimal rate) => new([new Bracket(0m, rate)]);

    /// <summary>
    /// Applies the brackets to an amount: the sum over the brackets of their rate times the part of the amount that
    /// falls in them. An amount of 0 or less gives 0.
    /// </summary>
    /// <param name="amount">The amount, in money of the moment.</param>
    /// <param name="index">
    /// How much the tax amounts have grown since the first year of the calculation: every bracket starts at its
    /// <see cref="Bracket.From"/> times this. 1 in the first year.
    /// </param>
    public decimal Apply(decimal amount, decimal index = 1m) => throw new NotImplementedException();

    /// <inheritdoc />
    public IEnumerator<Bracket> GetEnumerator() => ((IEnumerable<Bracket>)_brackets).GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public bool Equals(Brackets? other) =>
        other is not null && (ReferenceEquals(this, other) || _brackets.AsSpan().SequenceEqual(other._brackets));

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Brackets other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var bracket in _brackets)
        {
            hash.Add(bracket);
        }

        return hash.ToHashCode();
    }
}
