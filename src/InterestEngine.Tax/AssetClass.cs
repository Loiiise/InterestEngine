namespace InterestEngine.Tax;

/// <summary>What a pot holds, which decides the capital taxes of a <see cref="TaxSystem"/> that apply to it.</summary>
public enum AssetClass
{
    /// <summary>Savings in a bank account: <see cref="TaxSystem.Savings"/>.</summary>
    Savings,

    /// <summary>Investments such as shares and bonds: <see cref="TaxSystem.Investments"/>.</summary>
    Investments,

    /// <summary>Real estate other than the own home: <see cref="TaxSystem.RealEstate"/>.</summary>
    RealEstate,
}
