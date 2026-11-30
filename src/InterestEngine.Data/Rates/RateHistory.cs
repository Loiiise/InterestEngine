using InterestEngine.Core;

namespace InterestEngine.Data.Rates;

/// <summary>
/// The rates of the past: for every country a series of each kind of rate it has figures for, year by year. Inflation
/// comes from Eurostat (the HICP, from 1999), the interest rates from the ECB's MFI interest rate statistics (harmonised
/// from 2003, in the country's euro years). <see cref="Country.EuropeanUnion"/> holds the euro area as a whole.
/// </summary>
/// <remarks>
/// The files are part of the assembly, so nothing is fetched. A country's file is read the first time it is asked for,
/// and every series is built once: <see cref="Series"/> returns the same instance every time.
/// </remarks>
public static class RateHistory
{
    /// <summary>The countries with a history, in the order of <see cref="Country"/>.</summary>
    public static IReadOnlyList<Country> Countries => throw new NotImplementedException();

    /// <summary>The kinds of rates a country has a series of, in the order of <see cref="RateKind"/>.</summary>
    /// <param name="country">The country.</param>
    /// <returns>The kinds; none for a country without a history.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="country"/> is not a defined value.</exception>
    public static IReadOnlyList<RateKind> Kinds(Country country) => throw new NotImplementedException();

    /// <summary>A country's series of one kind of rate.</summary>
    /// <param name="country">The country.</param>
    /// <param name="kind">The kind of rate.</param>
    /// <returns>The same instance every time.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="country"/> or <paramref name="kind"/> is not a defined value.
    /// </exception>
    /// <exception cref="ArgumentException">The country has no series of that kind.</exception>
    public static RateSeries Series(Country country, RateKind kind) => throw new NotImplementedException();

    /// <summary>
    /// How one of a country's interest rates moved with its inflation (see <see cref="MovementEstimate.Of"/>).
    /// </summary>
    /// <param name="country">The country.</param>
    /// <param name="interest">The kind of interest rate; not <see cref="RateKind.Inflation"/>.</param>
    /// <param name="fromYear">The first year to count; every year from the start when <see langword="null"/>.</param>
    /// <param name="toYear">The last year to count; every year to the end when <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="country"/> or <paramref name="interest"/> is not a defined value, <paramref name="toYear"/> comes
    /// before <paramref name="fromYear"/>, or there are fewer than three pairs of consecutive years with both rates.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="interest"/> is inflation, or the country has no series of inflation or of that kind.
    /// </exception>
    public static RateMovement Movement(Country country, RateKind interest, int? fromYear = null, int? toYear = null) =>
        throw new NotImplementedException();

    /// <summary>
    /// How interest rates moved with inflation in every country with a history together: every interest rate of every
    /// country paired with that country's inflation (see <see cref="MovementEstimate.Pooled"/>). The euro area as a whole
    /// (<see cref="Country.EuropeanUnion"/>) is left out, as its rates are averages of the countries' own.
    /// </summary>
    /// <param name="fromYear">The first year to count; every year from the start when <see langword="null"/>.</param>
    /// <param name="toYear">The last year to count; every year to the end when <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="toYear"/> comes before <paramref name="fromYear"/>, or there are fewer than three pairs of
    /// consecutive years.
    /// </exception>
    public static RateMovement Movement(int? fromYear = null, int? toYear = null) => throw new NotImplementedException();
}
