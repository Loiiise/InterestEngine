using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// The figures a tax setting can be based on: every country's versions, which come from InterestEngine.Data and are never
/// stored, and blank rules. It picks them for a tax setting, brings unchanged rules in line with them, and undoes changes.
/// </summary>
/// <remarks>
/// The countries' figures always come from the program itself, so a correction or a newer year reaches every visitor; a tax
/// setting keeps its rules as values too, so a settings file runs the rules it was written with.
/// </remarks>
public static class TaxFigures
{
    /// <summary>
    /// Every choice of figures, in the order a page lists them: each country with figures, its newest first and then each
    /// year from the newest back; then blank rules.
    /// </summary>
    public static IReadOnlyList<TaxChoice> Choices
    {
        get
        {
            var choices = new List<TaxChoice>();
            foreach (var country in TaxSystemPresets.Countries)
            {
                choices.Add(TaxChoice.Newest(country));
                choices.AddRange(TaxSystemPresets.Years(country).Reverse().Select(year => TaxChoice.Of(country, year)));
            }

            choices.Add(TaxChoice.Blank());
            return choices;
        }
    }

    /// <summary>The rules of a choice of figures, as values of their own.</summary>
    /// <param name="choice">The figures.</param>
    /// <returns>A copy for every call, so editing it changes nothing else.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="choice"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The choice names no figures: a country without them, a year before its first figures, or a kind that isn't defined.
    /// </exception>
    public static TaxSystemData RulesOf(TaxChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        switch (choice.Kind)
        {
            case TaxChoiceKind.Country:
                var years = Enum.IsDefined(choice.Country) ? TaxSystemPresets.Years(choice.Country) : [];
                if (years.Count == 0)
                {
                    throw new ArgumentException($"There are no figures for {choice.Country}.", nameof(choice));
                }

                var year = choice.Year ?? years[^1];
                if (year < years[0])
                {
                    throw new ArgumentException($"There are no figures for {choice.Country} from before {years[0]}.", nameof(choice));
                }

                return TaxSystemPresets.Version(choice.Country, year).Rules;

            case TaxChoiceKind.Blank:
                return new TaxSystemData();

            default:
                throw new ArgumentException("The kind of figures is not a defined value.", nameof(choice));
        }
    }

    /// <summary>Picks figures for a tax setting: their rules replace its rules, which are then unchanged again.</summary>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no figures.</exception>
    public static void Pick(TaxSetting setting, TaxChoice choice)
    {
        ArgumentNullException.ThrowIfNull(setting);
        setting.Rules = RulesOf(choice);
        setting.BasedOn = choice with { };
        setting.Changed = false;
    }

    /// <summary>
    /// Brings rules that weren't changed in line with their figures, as when the program gets newer figures or a correction.
    /// Changed rules stay as they are. When the figures are gone, the rules stay too, and count as changed.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="setting"/> is <see langword="null"/>.</exception>
    public static void Refresh(TaxSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        if (setting.Changed)
        {
            return;
        }

        if (Figures(setting.BasedOn) is { } rules)
        {
            setting.Rules = rules;
        }
        else
        {
            setting.Changed = true;
        }
    }

    /// <summary>Undoes the changes: the rules of the figures replace those of the setting.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="setting"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no figures.</exception>
    public static void Revert(TaxSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        setting.Rules = RulesOf(setting.BasedOn);
        setting.Changed = false;
    }

    /// <summary>
    /// Whether the rules of a tax setting are those its figures give now: <see langword="false"/> when they differ or the
    /// figures are gone.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="setting"/> is <see langword="null"/>.</exception>
    public static bool FollowsFigures(TaxSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        return setting.Rules is not null && Figures(setting.BasedOn) is { } rules && RunnerJson.Same(rules, setting.Rules);
    }

    /// <summary>The rules of a choice; <see langword="null"/> when it names no figures.</summary>
    private static TaxSystemData? Figures(TaxChoice? choice)
    {
        if (choice is null)
        {
            return null;
        }

        try
        {
            return RulesOf(choice);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
