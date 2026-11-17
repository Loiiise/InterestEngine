namespace InterestEngine.Core;

/// <summary>Picks the rates that apply in every period of a calculation.</summary>
/// <remarks>
/// An engine starts one <see cref="IRatePath"/> per simulation. Whatever carries over from one period to the next,
/// such as where random rates currently are, belongs to that path, so it never leaks into another calculation.
/// </remarks>
public interface IRateSelector
{
    /// <summary>Starts picking the rates of one calculation.</summary>
    /// <param name="period">The length of one period of that calculation.</param>
    IRatePath StartPath(Period period);
}
