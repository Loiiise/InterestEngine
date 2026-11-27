namespace InterestEngine.Web.Formatting;

/// <summary>What a field holds, so a message can write its limit the way the field does.</summary>
public enum FieldUnit
{
    /// <summary>A plain number, such as the number of futures.</summary>
    Number,

    /// <summary>An amount of money.</summary>
    Money,

    /// <summary>A rate or a share, kept as a fraction and shown as a percentage.</summary>
    Percent,

    /// <summary>A calendar year, written without a thousands separator.</summary>
    Year,

    /// <summary>A number of years.</summary>
    Years,

    /// <summary>A number of months.</summary>
    Months,
}
