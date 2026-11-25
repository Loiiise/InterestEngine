namespace InterestEngine.Runner;

/// <summary>The engines a page can calculate.</summary>
public enum EngineKind
{
    /// <summary>A pot of savings or investments (<c>InterestEngine.CompoundInterest</c>).</summary>
    CompoundInterest,

    /// <summary>A Dutch mortgage (<c>InterestEngine.Mortgage</c>).</summary>
    Mortgage,

    /// <summary>A private pension next to investing the same money (<c>InterestEngine.Pension</c>).</summary>
    Pension,

    /// <summary>A loan (<c>InterestEngine.Loan</c>).</summary>
    Loan,

    /// <summary>A household plan that runs the engines together (<c>InterestEngine.Plan</c>).</summary>
    Plan,
}
