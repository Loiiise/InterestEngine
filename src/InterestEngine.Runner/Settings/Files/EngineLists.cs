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
    public IReadOnlyList<IEngineSettings> All =>
        [.. CompoundInterest, .. Mortgage, .. Pension, .. Loan, .. Plan];

    /// <summary>The engines of one kind, in the order of their list.</summary>
    /// <param name="kind">The kind.</param>
    /// <exception cref="ArgumentOutOfRangeException">The kind isn't a defined value.</exception>
    public IReadOnlyList<IEngineSettings> Of(EngineKind kind) => [.. ListOf(kind).Cast<IEngineSettings>()];

    /// <summary>The engine with a name, of any kind (<see cref="SettingsNames.Same"/>); <see langword="null"/> when there's none.</summary>
    /// <param name="name">The name.</param>
    public IEngineSettings? Find(string? name) => All.FirstOrDefault(engine => SettingsNames.Same(engine.Name, name));

    /// <summary>Adds an engine at the end of the list of its kind.</summary>
    internal void Add(IEngineSettings engine) => ListOf(engine.Engine).Add(engine);

    /// <summary>The place of an engine in the list of its kind, by reference; -1 when it isn't there.</summary>
    internal int IndexOf(IEngineSettings engine)
    {
        var list = ListOf(engine.Engine);
        for (var index = 0; index < list.Count; index++)
        {
            if (ReferenceEquals(list[index], engine))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Puts an engine in place of the one at a place in the list of its kind.</summary>
    internal void Replace(int index, IEngineSettings engine) => ListOf(engine.Engine)[index] = engine;

    /// <summary>Takes an engine out of the list of its kind.</summary>
    internal void Remove(IEngineSettings engine) => ListOf(engine.Engine).RemoveAt(IndexOf(engine));

    /// <summary>The list of a kind, to change whatever its type.</summary>
    private System.Collections.IList ListOf(EngineKind kind) => kind switch
    {
        EngineKind.CompoundInterest => CompoundInterest,
        EngineKind.Mortgage => Mortgage,
        EngineKind.Pension => Pension,
        EngineKind.Loan => Loan,
        EngineKind.Plan => Plan,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind of engine is not a defined value."),
    };
}
