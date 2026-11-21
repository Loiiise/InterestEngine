using System.Collections;

namespace InterestEngine.Plan;

/// <summary>The milestones a plan reached in one month, in the order of <see cref="PlanOptions.Milestones"/>.</summary>
/// <remarks>
/// Two instances are equal when they hold equal milestones in the same order, so plan results compare by value.
/// </remarks>
public sealed class ReachedMilestones : IReadOnlyList<Milestone>, IEquatable<ReachedMilestones>
{
    private readonly Milestone[] _milestones;

    /// <summary>Creates the milestones of a month.</summary>
    /// <param name="milestones">The milestones, in order; none for a month without. They are copied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="milestones"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="milestones"/> contains <see langword="null"/>.</exception>
    public ReachedMilestones(IEnumerable<Milestone> milestones)
    {
        ArgumentNullException.ThrowIfNull(milestones);

        Milestone[] copy = [.. milestones];
        if (Array.Exists(copy, milestone => milestone is null))
        {
            throw new ArgumentException("A milestone is null.", nameof(milestones));
        }

        _milestones = copy;
    }

    /// <summary>No milestones.</summary>
    public static ReachedMilestones None { get; } = new([]);

    /// <inheritdoc />
    public int Count => _milestones.Length;

    /// <inheritdoc />
    public Milestone this[int index] => _milestones[index];

    /// <inheritdoc />
    public IEnumerator<Milestone> GetEnumerator() => ((IEnumerable<Milestone>)_milestones).GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public bool Equals(ReachedMilestones? other) =>
        other is not null && (ReferenceEquals(this, other) || _milestones.SequenceEqual(other._milestones));

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is ReachedMilestones other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var milestone in _milestones)
        {
            hash.Add(milestone);
        }

        return hash.ToHashCode();
    }
}
