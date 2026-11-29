namespace InterestEngine.Data;

/// <summary>
/// The countries whose tax systems the presets hold: the members of the European Union that use the euro, and the
/// Union's own institutions. The members with a currency of their own come with other currencies.
/// </summary>
public enum Country
{
    /// <summary>Austria.</summary>
    Austria,

    /// <summary>Belgium.</summary>
    Belgium,

    /// <summary>Bulgaria, which uses the euro since 1 January 2026.</summary>
    Bulgaria,

    /// <summary>Croatia.</summary>
    Croatia,

    /// <summary>Cyprus.</summary>
    Cyprus,

    /// <summary>Estonia.</summary>
    Estonia,

    /// <summary>Finland.</summary>
    Finland,

    /// <summary>France.</summary>
    France,

    /// <summary>Germany.</summary>
    Germany,

    /// <summary>Greece.</summary>
    Greece,

    /// <summary>Ireland.</summary>
    Ireland,

    /// <summary>Italy.</summary>
    Italy,

    /// <summary>Latvia.</summary>
    Latvia,

    /// <summary>Lithuania.</summary>
    Lithuania,

    /// <summary>Luxembourg.</summary>
    Luxembourg,

    /// <summary>Malta.</summary>
    Malta,

    /// <summary>The Netherlands.</summary>
    Netherlands,

    /// <summary>Portugal.</summary>
    Portugal,

    /// <summary>Slovakia.</summary>
    Slovakia,

    /// <summary>Slovenia.</summary>
    Slovenia,

    /// <summary>Spain.</summary>
    Spain,

    /// <summary>
    /// The institutions of the European Union, whose staff pay the Union's own tax on their salaries instead of a national
    /// income tax.
    /// </summary>
    EuropeanUnion,
}
