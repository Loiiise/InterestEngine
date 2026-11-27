using InterestEngine.Tax;

namespace InterestEngine.Data.TaxSystems;

// The Dutch rules of 2026, moved here as they were from InterestEngine.Tax, until Countries/Netherlands.json replaces them.
public static partial class TaxSystemPresets
{
    /// <summary>
    /// The Dutch taxes as known on 20 November 2026: the 2026 figures, with the changes already decided for later years.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><b>Box 1</b>: 35.75 % up to €38,883, 37.56 % up to €78,426 and 49.50 % above, with the algemene
    /// heffingskorting and the arbeidskorting; from the state pension age 17.85 % in the first bracket, with the
    /// algemene heffingskorting and the ouderenkorting for that age, and no arbeidskorting.</item>
    /// <item><b>Own home</b>: an eigenwoningforfait of 0.35 % of the home value, 2.35 % above €1,350,000 (the lower
    /// rates for homes under €75,000 are left out); a deduction that saves at most 37.56 %; and the Wet Hillen deduction
    /// of 71.867 % in 2026, 4.8 percentage points less every year, and none from 2041.</item>
    /// <item><b>Box 3</b> until 2028 (overbruggingswet): a deemed return of 1.28 % on savings and 6.00 % on investments
    /// and real estate, above €59,357, at 36 %, with counter-evidence. From 2029 the Wet werkelijk rendement box 3 as the
    /// Tweede Kamer passed it (the Eerste Kamer still has to): the actual return on savings and investments, and the
    /// realized gain on real estate, above €1,800, at 35.5 % up to €60,000 and 38.5 % above, carrying forward the part
    /// of a loss above €500.</item>
    /// <item><b>Debts in box 3</b> until 2028: the debts above €3,800 (schuldendrempel) count against the capital, with a
    /// deemed return of 2.70 %; with counter-evidence the interest on all debts lowers the actual return. From 2029 the
    /// interest on all debts lowers the actual return, without a threshold.</item>
    /// <item><b>Jaarruimte</b>: 30 % of last year's income up to €137,800 minus €19,172, minus 6.27 times the pension
    /// accrual, and never below 0. The unused room of earlier years (reserveringsruimte) is left out.</item>
    /// </list>
    /// <para>
    /// When new figures are published they replace these. Every amount is read in money of the first year of a
    /// calculation, so for a calculation that starts before 2029 the amounts of the box 3 bill come out a little high.
    /// </para>
    /// <para>Also left out or simplified:</para>
    /// <list type="bullet">
    /// <item><b>Box 3</b>: the deemed returns of 1.28 % on savings and 2.70 % on debts are provisional figures, as the
    /// final ones are set after the year. Under the bill the interest on debts lowers the actual return of savings and
    /// investments only, not the realized gain on real estate, which keeps an allowance of its own.</item>
    /// <item><b>Real estate under the bill</b>: the bill taxes rent and other direct returns every year, and the rise in
    /// value when the property is sold. The engines don't split the return of a pot, so here real estate is taxed on its
    /// realized gain alone. Its cost basis also carries on into 2029, without a step-up of the purchase price of property
    /// owned before then to its value at the start. The bill and its novelle may still change.</item>
    /// <item><b>Credits</b>: the arbeidskorting counts every own income as income from work, also a pension from an
    /// employer, and from the state pension age there is none, also for someone who still works.</item>
    /// <item><b>Pensions</b>: the yearly cap of €2,269 on the contributions that come back tax-free under the
    /// saldomethode.</item>
    /// <item><b>Box 2</b> isn't part of the system, as no engine calculates a company. Build it as a capital tax on the
    /// realized gain: 24.5 % up to €68,843 and 31 % above in 2026.</item>
    /// </list>
    /// </remarks>
    private static TaxSystem Netherlands2026 { get; } = CreateNetherlands2026();

    /// <summary>Builds <see cref="Netherlands2026"/>.</summary>
    private static TaxSystem CreateNetherlands2026()
    {
        // Box 3 under the overbruggingswet until 2028, and under the Wet werkelijk rendement box 3 from 2029.
        var deemedReturn = new CapitalTax
        {
            UntilYear = 2028,
            Base = CapitalTaxBase.DeemedReturn,
            Allowance = 59_357m,
            DeemedReturn = Brackets.Flat(0.0128m),
            CounterEvidence = true,
            Brackets = Brackets.Flat(0.36m),
        };
        var otherAssetsDeemedReturn = deemedReturn with { DeemedReturn = Brackets.Flat(0.06m) };
        var actualReturn = new CapitalTax
        {
            FromYear = 2029,
            Base = CapitalTaxBase.ActualReturn,
            Allowance = 1_800m,
            Brackets = [new(0m, 0.355m), new(60_000m, 0.385m)],
            CarryForwardLosses = true,
            LossThreshold = 500m,
        };

        return new TaxSystem
        {
            IncomeTax =
            [
                new IncomeTax
                {
                    Brackets = [new(0m, 0.3575m), new(38_883m, 0.3756m), new(78_426m, 0.4950m)],
                    Credits =
                    [
                        // The algemene heffingskorting and the arbeidskorting.
                        new TaxCredit { Amount = 3_115m, Brackets = [new(0m, 0m), new(29_736m, -0.06398m)] },
                        new TaxCredit
                        {
                            Basis = TaxCreditBasis.OwnIncome,
                            Brackets =
                            [
                                new(0m, 0.08324m),
                                new(11_965m, 0.31009m),
                                new(25_845m, 0.0195m),
                                new(45_592m, -0.0651m),
                            ],
                        },
                    ],
                },
            ],
            IncomeTaxFromStatePensionAge =
            [
                new IncomeTax
                {
                    Brackets = [new(0m, 0.1785m), new(38_883m, 0.3756m), new(78_426m, 0.4950m)],
                    Credits =
                    [
                        // The algemene heffingskorting from the state pension age, and the ouderenkorting.
                        new TaxCredit { Amount = 1_556m, Brackets = [new(0m, 0m), new(29_736m, -0.03195m)] },
                        new TaxCredit { Amount = 2_067m, Brackets = [new(0m, 0m), new(46_002m, -0.15m)] },
                    ],
                },
            ],
            OwnHome = OwnHomeRules(),
            Savings = [deemedReturn, actualReturn],
            Investments = [otherAssetsDeemedReturn, actualReturn],
            RealEstate = [otherAssetsDeemedReturn, actualReturn with { Base = CapitalTaxBase.RealizedGain }],

            // Debts above the schuldendrempel count until 2028; from 2029 only their interest, which needs no threshold.
            Debts =
            [
                new DebtDeduction { UntilYear = 2028, Threshold = 3_800m, DeemedReturn = 0.027m },
                new DebtDeduction { FromYear = 2029 },
            ],
            PensionDeductionLimit = Jaarruimte,
        };
    }

    /// <summary>
    /// The own home, one rule a year while the Wet Hillen deduction phases out: 71.867 % in 2026, 4.8 percentage
    /// points less every year, and none from 2041.
    /// </summary>
    private static OwnHomeTax[] OwnHomeRules()
    {
        Brackets imputedRent = [new(0m, 0.0035m), new(1_350_000m, 0.0235m)];
        var withoutHillen = new OwnHomeTax { FromYear = 2041, ImputedRent = imputedRent, MaximumDeductionRate = 0.3756m };

        return
        [
            .. Enumerable.Range(2026, 15).Select(year => withoutHillen with
            {
                FromYear = year == 2026 ? null : year,
                UntilYear = year,
                ExcessImputedRentDeduction = 0.71867m - 0.048m * (year - 2026),
            }),
            withoutHillen,
        ];
    }

    /// <summary>
    /// The jaarruimte: 30 % of last year's income up to €137,800 minus the AOW-franchise of €19,172, minus 6.27 times
    /// the pension accrual (factor A), and never below 0.
    /// </summary>
    private static decimal Jaarruimte(DeductionLimitContext context)
    {
        var premiumBase = Math.Max(0m, Math.Min(context.PreviousYearIncome, 137_800m) - 19_172m);
        return Math.Max(0m, 0.30m * premiumBase - 6.27m * context.PensionAccrual);
    }
}
