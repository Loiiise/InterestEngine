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
}
