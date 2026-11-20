namespace InterestEngine.Tax;

/// <summary>One bracket of <see cref="Brackets"/>: a rate that applies from an amount up to the next bracket.</summary>
/// <param name="From">
/// The amount the bracket starts at, in money of the first year of a calculation; it follows the indexation of the
/// tax amounts after that.
/// </param>
/// <param name="Rate">
/// The rate on the part of an amount from <paramref name="From"/> up to the next bracket, as a fraction:
/// <c>0.3575m</c> is 35.75 %. A tax credit can build up with a positive rate and phase out with a negative one.
/// </param>
public readonly record struct Bracket(decimal From, decimal Rate);
