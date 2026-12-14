namespace InterestEngine.Runner;

/// <summary>
/// The engines of a settings file (<see cref="SettingsFile.Engines"/>): a list per kind, in the order of
/// <see cref="EngineKind"/>. Names are unique across every kind.
/// </summary>
public sealed class EngineLists
{
    /// <summary>The compound interest pots.</summary>
    public List<CompoundInterestSettings> CompoundInterest { get; set; } = [];

    /// <summary>The mortgages.</summary>
    public List<MortgageSettings> Mortgage { get; set; } = [];

    /// <summary>The pensions.</summary>
    public List<PensionSettings> Pension { get; set; } = [];

    /// <summary>The loans.</summary>
    public List<LoanSettings> Loan { get; set; } = [];

    /// <summary>The plans.</summary>
    public List<PlanSettings> Plan { get; set; } = [];

    /// <summary>Every engine, kind by kind in the order of <see cref="EngineKind"/>, each kind in the order of its list.</summary>
    public IReadOnlyList<IEngineSettings> All => throw new NotImplementedException();

    /// <summary>The engines of one kind, in the order of their list.</summary>
    /// <param name="kind">The kind.</param>
    public IReadOnlyList<IEngineSettings> Of(EngineKind kind) => throw new NotImplementedException();

    /// <summary>The engine with a name, of any kind (<see cref="SettingsNames.Same"/>); <see langword="null"/> when there's none.</summary>
    /// <param name="name">The name.</param>
    public IEngineSettings? Find(string? name) => throw new NotImplementedException();
}
