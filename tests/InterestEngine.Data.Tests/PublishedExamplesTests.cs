namespace InterestEngine.Data.Tests;

// The countries OECD Taxing Wages doesn't cover are compared with worked examples others published for them: within half a
// percent of the gross wage, unless the table of known gaps names why not. Every country with figures is compared with
// one or the other.
public class PublishedExamplesTests
{
    private const decimal Tolerance = 0.005m;

    public static TheoryData<int> Examples => [.. Enumerable.Range(0, PublishedExamples.All.Count)];

    public static TheoryData<Country> CountriesWithFigures => [.. TaxSystemPresets.Countries];

    [Theory]
    [MemberData(nameof(Examples))]
    public void A_version_comes_close_to_a_published_example(int index)
    {
        var example = PublishedExamples.All[index];

        var difference = PublishedExamples.Calculate(example) - example.ExpectedTotal;

        Math.Abs(difference).ShouldBeLessThanOrEqualTo(
            (KnownGaps.ShareOf(example.Country, example.Year, example.WageLevel) ?? Tolerance) * example.GrossWage,
            $"{example.Country} {example.Year} at {example.GrossWage:#,##0}: {difference:+#,##0;-#,##0} against {example.ExpectedTotal:#,##0} ({example.Source})");
    }

    [Fact]
    public void Every_example_names_its_source() =>
        PublishedExamples.All.ShouldAllBe(example => example.Source.StartsWith("https://", StringComparison.Ordinal));

    [Theory]
    [MemberData(nameof(CountriesWithFigures))]
    public void Every_country_with_figures_is_compared_with_OECD_or_published_examples(Country country) =>
        (TaxingWages.All.Any(row => row.Country == country) || PublishedExamples.All.Any(example => example.Country == country))
            .ShouldBeTrue();
}
