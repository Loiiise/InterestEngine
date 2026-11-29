namespace InterestEngine.Data.Tests;

// Notes are written in English, and in Dutch where there is a Dutch text; every other language gets the English.
public class LocalizedTextTests
{
    private static readonly LocalizedText Both = new("In English", "In het Nederlands");

    [Fact]
    public void Dutch_gets_the_dutch_text() => Both.In("nl").ShouldBe("In het Nederlands");

    [Fact]
    public void The_language_code_may_be_in_any_case() => Both.In("NL").ShouldBe("In het Nederlands");

    [Fact]
    public void English_gets_the_english_text() => Both.In("en").ShouldBe("In English");

    [Fact]
    public void Another_language_gets_the_english_text() => Both.In("de").ShouldBe("In English");

    [Fact]
    public void Dutch_gets_the_english_text_when_there_is_no_dutch_one() =>
        new LocalizedText("Only English").In("nl").ShouldBe("Only English");
}
