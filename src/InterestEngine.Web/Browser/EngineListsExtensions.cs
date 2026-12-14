using InterestEngine.Runner;

namespace InterestEngine.Web.Browser;

/// <summary>What the site does with the engine lists of a settings file besides what the Runner offers.</summary>
public static class EngineListsExtensions
{
    /// <summary>Adds an engine at the end of the list of its kind.</summary>
    /// <exception cref="ArgumentException">These aren't the settings of an engine the site knows.</exception>
    public static void Append(this EngineLists engines, IEngineSettings engine)
    {
        ArgumentNullException.ThrowIfNull(engines);
        switch (engine)
        {
            case CompoundInterestSettings pot:
                engines.CompoundInterest.Add(pot);
                break;
            case MortgageSettings mortgage:
                engines.Mortgage.Add(mortgage);
                break;
            case PensionSettings pension:
                engines.Pension.Add(pension);
                break;
            case LoanSettings loan:
                engines.Loan.Add(loan);
                break;
            case PlanSettings plan:
                engines.Plan.Add(plan);
                break;
            default:
                throw new ArgumentException("These aren't the settings of an engine.", nameof(engine));
        }
    }

    /// <summary>Puts an engine in the place of another of its kind, found by reference; nothing when that one isn't there.</summary>
    public static void Swap<TSettings>(this EngineLists engines, TSettings old, TSettings replacement)
        where TSettings : class, IEngineSettings
    {
        ArgumentNullException.ThrowIfNull(engines);
        var list = ListOf<TSettings>(engines);
        var index = list.FindIndex(engine => ReferenceEquals(engine, old));
        if (index >= 0)
        {
            list[index] = replacement;
        }
    }

    /// <summary>The list of a kind of engine, to change in place.</summary>
    /// <exception cref="ArgumentException">These aren't the settings of an engine the site knows.</exception>
    public static List<TSettings> ListOf<TSettings>(this EngineLists engines)
        where TSettings : class, IEngineSettings
    {
        ArgumentNullException.ThrowIfNull(engines);
        object list = typeof(TSettings) switch
        {
            var type when type == typeof(CompoundInterestSettings) => engines.CompoundInterest,
            var type when type == typeof(MortgageSettings) => engines.Mortgage,
            var type when type == typeof(PensionSettings) => engines.Pension,
            var type when type == typeof(LoanSettings) => engines.Loan,
            var type when type == typeof(PlanSettings) => engines.Plan,
            _ => throw new ArgumentException("These aren't the settings of an engine.", nameof(TSettings)),
        };
        return (List<TSettings>)list;
    }
}
