namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// Where a version may be further from OECD Taxing Wages, or from the published examples of a country OECD doesn't cover,
/// than the usual half percent of the gross wage, and why: what the source counts that the law or the format doesn't, as
/// the version's notes say too.
/// </summary>
internal static class KnownGaps
{
    private static readonly List<KnownGap> Gaps =
    [
        new(Country.France, 2001, 2001, null, 0.0065m,
            "OECD leaves out the 5 % cut of the 2001 income tax, voted afterwards in the amending budget law of August 2002."),
        new(Country.Italy, 2003, 2004, 167, 0.0065m,
            "OECD counts a further employee credit of about €235 at the highest wage, which no source confirmed."),
        new(Country.Italy, 2024, 2024, 100, 0.025m,
            "The contribution cut of 2024 ends abruptly above €35,000; a contribution can't exceed 100 %, so the format spreads the cliff over about €2,100, and OECD's average wage of €35,360 falls inside it."),
        new(Country.Luxembourg, 2011, 2011, null, 0.005m,
            "OECD charges the crisis contribution of 0.8 % on the whole wage, where the law exempts the minimum wage."),
        new(Country.Luxembourg, 2023, 2023, null, 0.0085m,
            "OECD counts one month of the crédit d'impôt conjoncture, which the law of 5 July 2023 grants for every month."),
        new(Country.Malta, 2024, 2025, 67, 0.012m,
            "Eurostat's net earnings at 67 % of the average wage are about 1 % below the file's tax in 2024 and 2025, unexplained; Eurostat marks both years as a break in series."),
        new(Country.Netherlands, 2001, 2005, 67, 0.0325m,
            "OECD counts the ziekenfonds premium of employees below its wage limit; a contribution can't stop above an income, so the versions leave health premiums out, as they do from 2006."),
        new(Country.Netherlands, 2004, 2004, null, 0.0075m,
            "OECD charges the national insurance premiums of 2004 up to €30,357, the ceiling of 2005; the law's ceiling was €29,543."),
    ];

    /// <summary>The largest difference allowed in euros for a country, year and wage level, or <see langword="null"/> for the usual one.</summary>
    public static decimal? Of(Country country, int year, int wageLevel) =>
        ShareOf(country, year, wageLevel) * TaxingWages.Row(country, year, wageLevel).GrossWage;

    /// <summary>
    /// The largest difference allowed as a share of the gross wage, or <see langword="null"/> for the usual one; a gap of
    /// one wage level applies only to examples at that level.
    /// </summary>
    public static decimal? ShareOf(Country country, int year, int? wageLevel) =>
        Gaps.FirstOrDefault(gap => gap.Country == country && year >= gap.FromYear && year <= gap.UntilYear
            && (gap.WageLevel is null || gap.WageLevel == wageLevel))?.Share;
}

/// <summary>A known gap between the versions of some years and OECD, or the published examples.</summary>
/// <param name="Country">The country.</param>
/// <param name="FromYear">The first year it applies to.</param>
/// <param name="UntilYear">The last year it applies to.</param>
/// <param name="WageLevel">The wage level it applies to, or <see langword="null"/> for all three.</param>
/// <param name="Share">The largest difference allowed, as a share of the gross wage.</param>
/// <param name="Reason">What the source counts that the law or the format doesn't.</param>
internal sealed record KnownGap(Country Country, int FromYear, int UntilYear, int? WageLevel, decimal Share, string Reason);
