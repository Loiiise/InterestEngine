namespace InterestEngine.Core;

/// <summary>
/// A rate per <see cref="Period"/> (or per year, for an <see cref="AnnualRateSelector"/>), expressed as a fraction
/// (<c>0.05m</c> is 5 %). It is either a fixed value or a range; a fixed rate is a range whose <see cref="Minimum"/>
/// equals its <see cref="Maximum"/>.
/// </summary>
/// <remarks>
/// Every rate must be greater than -100 % (<c>-1</c>). <c>default(Rate)</c> is a fixed rate of 0 %.
/// </remarks>
public readonly record struct Rate
{
    private Rate(decimal minimum, decimal maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }

    /// <summary>The lowest value of the range; equal to <see cref="Maximum"/> for a fixed rate.</summary>
    public decimal Minimum { get; }

    /// <summary>The highest value of the range; equal to <see cref="Minimum"/> for a fixed rate.</summary>
    public decimal Maximum { get; }

    /// <summary>Whether <see cref="Minimum"/> and <see cref="Maximum"/> differ.</summary>
    public bool IsRange => Minimum != Maximum;

    /// <summary>Creates a fixed rate.</summary>
    /// <param name="rate">The rate as a fraction, e.g. <c>0.05m</c> for 5 %.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rate"/> is -100 % or lower.</exception>
    public static Rate Fixed(decimal rate)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(rate, -1m);
        return new Rate(rate, rate);
    }

    /// <summary>Creates a range of rates.</summary>
    /// <param name="minimum">The lowest rate as a fraction.</param>
    /// <param name="maximum">The highest rate as a fraction.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="minimum"/> is -100 % or lower.</exception>
    /// <exception cref="ArgumentException"><paramref name="maximum"/> is lower than <paramref name="minimum"/>.</exception>
    public static Rate Range(decimal minimum, decimal maximum)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(minimum, -1m);
        if (maximum < minimum)
        {
            throw new ArgumentException("The maximum is lower than the minimum.", nameof(maximum));
        }

        return new Rate(minimum, maximum);
    }
}
