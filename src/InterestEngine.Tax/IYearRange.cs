namespace InterestEngine.Tax;

/// <summary>
/// Something that applies in a range of calendar years, such as a tax rule or an income. A calculation names its years
/// with <see cref="Taxation.StartYear"/>.
/// </summary>
public interface IYearRange
{
    /// <summary>The first calendar year it applies in; <see langword="null"/> for no first year.</summary>
    int? FromYear { get; }

    /// <summary>The last calendar year it applies in; <see langword="null"/> for no last year.</summary>
    int? UntilYear { get; }
}
