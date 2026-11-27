namespace InterestEngine.Web.Components.Results;

/// <summary>What a page draws its results from: the report, and whether amounts show in today's money.</summary>
/// <param name="Report">The report: the finished one, or the provisional one while calculating.</param>
/// <param name="Real">Whether amounts show in money of the first year ("In today's money").</param>
public sealed record ResultsView<TReport>(TReport Report, bool Real);
