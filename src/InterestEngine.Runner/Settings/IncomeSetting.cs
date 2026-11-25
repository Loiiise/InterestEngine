using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Runner;

/// <summary>An income for the taxes: an amount per year, how it grows, and the calendar years it is earned in.</summary>
public sealed class IncomeSetting
{
    /// <summary>The gross amount per year, in money of the first year; never negative.</summary>
    public decimal Amount { get; set; }

    /// <summary>How the amount grows from year to year; it rises with prices unless set.</summary>
    public GrowthSetting Growth { get; set; } = new();

    /// <summary>The first calendar year it is earned in; <see langword="null"/> for from the start.</summary>
    public int? FromYear { get; set; }

    /// <summary>The last calendar year it is earned in; <see langword="null"/> for no end.</summary>
    public int? UntilYear { get; set; }

    /// <summary>The tax project's <see cref="Income"/>, in the given currency.</summary>
    /// <param name="currency">The currency of the calculation.</param>
    public Income ToIncome(Currency currency) => throw new NotImplementedException();

    /// <summary>
    /// Checks the income: the amount is never negative, the years are at least 1 and the first year isn't after the
    /// last; and its growth.
    /// </summary>
    /// <param name="field">The path of the income in its settings, such as <c>OtherIncomes[0]</c>.</param>
    public IReadOnlyList<SettingsIssue> Check(string field) => throw new NotImplementedException();
}
