using System.Collections;

namespace InterestEngine.Plan;

/// <summary>
/// The results of every account of a plan in one month, in the order of <see cref="PlanOptions.Accounts"/>.
/// </summary>
/// <remarks>
/// Two instances are equal when they hold equal results in the same order, so plan results compare by value.
/// </remarks>
public sealed class PlanAccountResults : IReadOnlyList<PlanAccountResult>, IEquatable<PlanAccountResults>
{
    private readonly PlanAccountResult[] _accounts;

    /// <summary>Creates the results of a month from the result of every account.</summary>
    /// <param name="accounts">
    /// The result of every account, in order; none for a plan without accounts. They are copied.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="accounts"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="accounts"/> contains <see langword="null"/>, or two results of the same account.
    /// </exception>
    public PlanAccountResults(IEnumerable<PlanAccountResult> accounts)
    {
        ArgumentNullException.ThrowIfNull(accounts);

        PlanAccountResult[] copy = [.. accounts];
        var seen = new HashSet<PlanAccount>();
        foreach (var account in copy)
        {
            if (account is null)
            {
                throw new ArgumentException("A result is null.", nameof(accounts));
            }

            if (!seen.Add(account.Account))
            {
                throw new ArgumentException(
                    $"The account \"{account.Account?.Name}\" has two results.",
                    nameof(accounts));
            }
        }

        _accounts = copy;
    }

    /// <inheritdoc />
    public int Count => _accounts.Length;

    /// <inheritdoc />
    public PlanAccountResult this[int index] => _accounts[index];

    /// <summary>Gets the result of an account.</summary>
    /// <param name="account">The account.</param>
    /// <exception cref="ArgumentNullException"><paramref name="account"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException">There is no result of <paramref name="account"/>.</exception>
    public PlanAccountResult this[PlanAccount account]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(account);

            // Accounts are records, so an equal copy of an account finds its result too.
            foreach (var result in _accounts)
            {
                if (result.Account == account)
                {
                    return result;
                }
            }

            throw new KeyNotFoundException($"There is no result of the account \"{account.Name}\".");
        }
    }

    /// <inheritdoc />
    public IEnumerator<PlanAccountResult> GetEnumerator() =>
        ((IEnumerable<PlanAccountResult>)_accounts).GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public bool Equals(PlanAccountResults? other) =>
        other is not null && (ReferenceEquals(this, other) || _accounts.SequenceEqual(other._accounts));

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is PlanAccountResults other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var account in _accounts)
        {
            hash.Add(account);
        }

        return hash.ToHashCode();
    }
}
