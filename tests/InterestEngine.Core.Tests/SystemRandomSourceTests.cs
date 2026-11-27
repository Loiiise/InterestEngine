namespace InterestEngine.Core.Tests;

// Seeded, so deterministic: these check the contract of the source, not any particular random value.
public class SystemRandomSourceTests
{
    [Fact]
    public void The_same_seed_gives_the_same_sequence()
    {
        var first = new SystemRandomSource(seed: 42);
        var second = new SystemRandomSource(seed: 42);

        var firstSequence = Enumerable.Range(0, 100).Select(_ => first.NextFraction()).ToArray();
        var secondSequence = Enumerable.Range(0, 100).Select(_ => second.NextFraction()).ToArray();

        firstSequence.ShouldBe(secondSequence);
    }

    [Fact]
    public void Splits_of_the_same_seed_come_in_the_same_order()
    {
        var first = new SystemRandomSource(seed: 42);
        var second = new SystemRandomSource(seed: 42);

        Draws(first.Split()).ShouldBe(Draws(second.Split()));
        Draws(first.Split()).ShouldBe(Draws(second.Split()));
    }

    [Fact]
    public void Every_split_draws_numbers_of_its_own()
    {
        var source = new SystemRandomSource(seed: 42);

        Draws(source.Split()).ShouldNotBe(Draws(source.Split()));
    }

    [Fact]
    public void Fractions_are_at_least_zero_and_less_than_one()
    {
        var source = new SystemRandomSource(seed: 7);

        for (var draw = 0; draw < 10_000; draw++)
        {
            var fraction = source.NextFraction();

            fraction.ShouldBeGreaterThanOrEqualTo(0m);
            fraction.ShouldBeLessThan(1m);
        }
    }

    private static decimal[] Draws(IRandomSource source) =>
        Enumerable.Range(0, 20).Select(_ => source.NextFraction()).ToArray();
}
