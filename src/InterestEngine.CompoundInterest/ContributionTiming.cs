namespace InterestEngine.CompoundInterest;

/// <summary>When in each period a <see cref="CompoundInterestCalculator"/> makes its contribution.</summary>
public enum ContributionTiming
{
    /// <summary>At the start of every period, before that period's interest: an annuity due.</summary>
    Start,

    /// <summary>At the end of every period, after that period's interest: an ordinary annuity.</summary>
    End,
}
