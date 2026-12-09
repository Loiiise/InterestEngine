namespace InterestEngine.ConsoleApp.Tests;

// The names of a run: the 64 characters a name may use and everything around them, a letter or digit first, the device
// names Windows keeps, at most 199 characters; and the stamp every file name starts with.
public class NameTests
{
    /// <summary>The characters a name may use: the letters A to Z and a to z, the digits, the dash and the underscore.</summary>
    public const string Characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

    public static TheoryData<string> EachCharacter => [.. Characters.Select(character => character.ToString())];

    public static TheoryData<string> EachFirstCharacter => [.. Characters[..^2].Select(character => character.ToString())];

    public static TheoryData<string> DeviceNames =>
    [
        "CON", "PRN", "AUX", "NUL",
        .. Enumerable.Range(0, 10).Select(digit => $"COM{digit}"),
        .. Enumerable.Range(0, 10).Select(digit => $"LPT{digit}"),
        "con", "Nul", "aux", "com1", "Lpt9", "pRn",
    ];

    [Fact]
    public void The_set_has_64_characters() => Characters.Distinct().Count().ShouldBe(64);

    [Theory]
    [MemberData(nameof(EachCharacter))]
    public void Each_of_the_64_characters_can_be_in_a_name(string character) => RunNames.Problem("a" + character).ShouldBeNull();

    [Theory]
    [MemberData(nameof(EachFirstCharacter))]
    public void Each_letter_and_digit_can_start_a_name(string character) => RunNames.Problem(character + "x").ShouldBeNull();

    [Theory]
    [InlineData("house")]
    [InlineData("plan-a")]
    [InlineData("Plan_2")]
    [InlineData("2026")]
    [InlineData("a")]
    [InlineData("con1")]
    [InlineData("console")]
    [InlineData("com10")]
    [InlineData("lpt")]
    [InlineData("my-car_v2")]
    public void Names_like_these_can_be_used(string name) => RunNames.Problem(name).ShouldBeNull();

    [Theory]
    [InlineData("my car", "' '")]
    [InlineData("plan.v2", "'.'")]
    [InlineData("café", "'é'")]
    [InlineData("Ünal", "'Ü'")]
    [InlineData("a b", "U+00A0")]
    [InlineData("a\tb", "U+0009")]
    [InlineData("a​b", "U+200B")]
    [InlineData("a:b", "':'")]
    [InlineData("a*b", "'*'")]
    [InlineData("a?b", "'?'")]
    [InlineData("a\"b", "'\"'")]
    [InlineData("a<b", "'<'")]
    [InlineData("a>b", "'>'")]
    [InlineData("a|b", "'|'")]
    [InlineData("a+b", "'+'")]
    [InlineData("a~b", "'~'")]
    [InlineData("a[b", "'['")]
    [InlineData("a^b", "'^'")]
    [InlineData("a`b", "'`'")]
    [InlineData("a@b", "'@'")]
    public void Any_other_character_is_named_with_the_set_written_out(string name, string named)
    {
        var problem = RunNames.Problem(name).ShouldNotBeNull();

        problem.ShouldStartWith($"--name '{name}' can't be used: {named} can't be in a name.");
        problem.ShouldContain(Text.NameCharacters);
    }

    [Fact]
    public void Each_character_is_named_once_in_the_order_it_comes()
    {
        RunNames.Problem("my car.v2 and more").ShouldNotBeNull().ShouldContain("' ' and '.' can't be in a name.");
        RunNames.Problem("a b.c+d e").ShouldNotBeNull().ShouldContain("' ', '.' and '+' can't be in a name.");
    }

    [Theory]
    [InlineData("-house", "'-'")]
    [InlineData("_house", "'_'")]
    public void A_name_starts_with_a_letter_or_digit(string name, string first)
    {
        var problem = RunNames.Problem(name).ShouldNotBeNull();

        problem.ShouldStartWith($"--name '{name}' can't be used: it starts with {first}.");
        problem.ShouldContain(Text.NameCharacters);
    }

    [Theory]
    [InlineData("car.csv", "car")]
    [InlineData("house.json", "house")]
    [InlineData("house.txt", "house")]
    [InlineData("house.CSV", "house")]
    public void A_name_with_an_extension_gets_its_own_hint(string name, string without) =>
        RunNames.Problem(name).ShouldBe($"--name takes a name without extension, like --name {without}: the program adds .csv, .json and .txt itself.");

    [Fact]
    public void A_name_with_an_extension_and_other_characters_is_told_about_the_characters() =>
        RunNames.Problem("my car.csv").ShouldNotBeNull().ShouldContain("' ' and '.' can't be in a name.");

    [Theory]
    [InlineData("results/house")]
    [InlineData("results\\house")]
    public void A_name_with_a_folder_is_told_the_folder_goes_in_o(string name)
    {
        var problem = RunNames.Problem(name).ShouldNotBeNull();

        problem.ShouldContain("folder");
        problem.ShouldContain("-o");
    }

    [Theory]
    [MemberData(nameof(DeviceNames))]
    public void The_names_Windows_keeps_for_devices_are_refused_in_capitals_or_not(string name)
    {
        var problem = RunNames.Problem(name).ShouldNotBeNull();

        problem.ShouldStartWith($"--name '{name}' can't be used");
        problem.ShouldContain("Windows");
    }

    [Fact]
    public void A_name_has_at_most_199_characters()
    {
        RunNames.LongestName.ShouldBe(199);
        RunNames.Problem(new string('a', 199)).ShouldBeNull();
        RunNames.Problem(new string('a', 200)).ShouldNotBeNull().ShouldContain("199");
    }

    [Fact]
    public void An_empty_name_is_refused() => RunNames.Problem("").ShouldNotBeNull();

    [Fact]
    public void The_stamp_is_the_local_time_to_the_minute_without_a_colon()
    {
        RunNames.Stamp(new DateTime(2026, 12, 7, 14, 32, 7)).ShouldBe("2026-12-07-1432");
        RunNames.Stamp(new DateTime(2027, 1, 2, 3, 4, 59)).ShouldBe("2027-01-02-0304");
    }
}
