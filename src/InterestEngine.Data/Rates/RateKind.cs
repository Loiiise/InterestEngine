namespace InterestEngine.Data.Rates;

/// <summary>
/// The kinds of rates the history holds: inflation, and the interest rates the engines ask for. Every interest rate is a
/// bank rate on new business for households, from the ECB's MFI interest rate statistics; inflation comes from Eurostat.
/// </summary>
public enum RateKind
{
    /// <summary>The harmonised index of consumer prices (HICP): the change in the year's average prices.</summary>
    Inflation,

    /// <summary>Savings accounts: deposits redeemable at notice of up to three months.</summary>
    Savings,

    /// <summary>New mortgages with a floating rate or a fixed-rate period of up to a year.</summary>
    MortgageVariable,

    /// <summary>New mortgages with a fixed-rate period of over 1 and up to 5 years.</summary>
    MortgageFixed1To5Years,

    /// <summary>New mortgages with a fixed-rate period of over 5 and up to 10 years.</summary>
    MortgageFixed5To10Years,

    /// <summary>New mortgages with a fixed-rate period of over 10 years.</summary>
    MortgageFixedOver10Years,

    /// <summary>New loans for consumption, every fixed-rate period together, without revolving credit and credit cards.</summary>
    ConsumerCredit,
}
