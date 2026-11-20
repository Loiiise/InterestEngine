namespace InterestEngine.Tax;

public sealed partial record TaxSystem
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
    /// <item><b>Jaarruimte</b>: 30 % of last year's income up to €137,800 minus €19,172, minus 6.27 times the pension
    /// accrual, and never below 0. The unused room of earlier years (reserveringsruimte) is left out.</item>
    /// </list>
    /// When new figures are published they replace these. Every amount is read in money of the first year of a
    /// calculation, so for a calculation that starts before 2029 the amounts of the box 3 bill come out a little high.
    /// </remarks>
    public static TaxSystem Netherlands => throw new NotImplementedException();
}
