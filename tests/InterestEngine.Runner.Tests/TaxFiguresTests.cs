namespace InterestEngine.Runner.Tests;

// The figures a tax setting can be based on: the countries' versions (made by the program, never stored) and blank rules,
// and how a tax setting picks them, follows them and goes back to them.
public class TaxFiguresTests
{
    [Fact]
    public void It_lists_every_country_newest_first_then_blank_rules()
    {
        TaxChoice[] countries =
        [
            .. from country in TaxSystemPresets.Countries
               from choice in TaxSystemPresets.Years(country).Reverse().Select(year => TaxChoice.Of(country, year))
                   .Prepend(TaxChoice.Newest(country))
               select choice,
        ];

        TaxFigures.Choices.ShouldBe([.. countries, TaxChoice.Blank()]);
        countries.Where(choice => choice.Country == Country.Netherlands).Take(3).ShouldBe([
            TaxChoice.Newest(Country.Netherlands), TaxChoice.Of(Country.Netherlands, 2026), TaxChoice.Of(Country.Netherlands, 2025),
        ]);
    }

    [Fact]
    public void The_newest_figures_are_the_newest_version() =>
        TaxFigures.RulesOf(TaxChoice.Newest(Country.Netherlands)).ToTaxSystem()
            .ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));

    [Fact]
    public void A_year_gives_the_version_in_force_then()
    {
        TaxFigures.RulesOf(TaxChoice.Of(Country.Netherlands, 2025)).ToTaxSystem()
            .ShouldHaveTheRulesOf(TaxSystemPresets.For(Country.Netherlands, 2025));
        TaxFigures.RulesOf(TaxChoice.Of(Country.Netherlands, 2030)).ToTaxSystem()
            .ShouldHaveTheRulesOf(TaxSystemPresets.For(Country.Netherlands, 2026));
    }

    [Fact]
    public void Blank_rules_have_no_rules() => TaxFigures.RulesOf(TaxChoice.Blank()).ToTaxSystem().ShouldBe(new TaxSystem());

    [Fact]
    public void Every_call_gives_rules_of_their_own()
    {
        TaxFigures.RulesOf(TaxChoice.Newest(Country.Netherlands)).IncomeTax.Clear();

        TaxFigures.RulesOf(TaxChoice.Newest(Country.Netherlands)).IncomeTax.Count.ShouldBe(1);
    }

    [Fact]
    public void A_choice_that_names_no_figures_is_rejected()
    {
        Should.Throw<ArgumentException>(() => TaxFigures.RulesOf(TaxChoice.Of(Country.Netherlands, 2000)));
        Should.Throw<ArgumentException>(() => TaxFigures.RulesOf(TaxChoice.Newest((Country)99)));
        Should.Throw<ArgumentException>(() => TaxFigures.RulesOf(new TaxChoice { Kind = (TaxChoiceKind)9 }));
        Should.Throw<ArgumentNullException>(() => TaxFigures.RulesOf(null!));
    }

    [Fact]
    public void Picking_takes_the_figures_rules_unchanged()
    {
        var setting = new TaxSetting { Changed = true };

        TaxFigures.Pick(setting, TaxChoice.Of(Country.Netherlands, 2025));

        setting.BasedOn.ShouldBe(TaxChoice.Of(Country.Netherlands, 2025));
        setting.Changed.ShouldBeFalse();
        setting.Rules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.For(Country.Netherlands, 2025));
    }

    [Fact]
    public void Picking_keeps_a_choice_of_its_own()
    {
        var choice = TaxChoice.Of(Country.Netherlands, 2025);
        var setting = new TaxSetting();

        TaxFigures.Pick(setting, choice);
        choice.Year = 2026;

        setting.BasedOn.Year.ShouldBe(2025);
    }

    [Fact]
    public void Picking_leaves_the_name_alone()
    {
        var setting = new TaxSetting { Name = "Ours" };

        TaxFigures.Pick(setting, TaxChoice.Blank());

        setting.Name.ShouldBe("Ours");
    }

    [Fact]
    public void Picking_figures_that_arent_there_changes_nothing()
    {
        var setting = new TaxSetting { Changed = true, Rules = new TaxSystemData() };

        Should.Throw<ArgumentException>(() => TaxFigures.Pick(setting, TaxChoice.Of(Country.Netherlands, 2000)));

        setting.BasedOn.ShouldBe(TaxChoice.Newest(Country.Netherlands));
        setting.Changed.ShouldBeTrue();
        setting.Rules.IncomeTax.ShouldBeEmpty();
    }

    [Fact]
    public void Refreshing_brings_rules_that_werent_changed_in_line_with_their_figures()
    {
        var setting = new TaxSetting { Rules = new TaxSystemData() };

        TaxFigures.Refresh(setting);

        setting.Rules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));
        setting.Changed.ShouldBeFalse();
    }

    [Fact]
    public void Refreshing_leaves_changed_rules_as_they_are()
    {
        var setting = new TaxSetting { Rules = new TaxSystemData(), Changed = true };

        TaxFigures.Refresh(setting);

        setting.Rules.IncomeTax.ShouldBeEmpty();
        setting.Changed.ShouldBeTrue();
    }

    [Fact]
    public void When_the_figures_are_gone_refreshing_keeps_the_rules_as_changed_ones()
    {
        var setting = new TaxSetting { BasedOn = TaxChoice.Of(Country.Netherlands, 1990), Rules = new TaxSystemData() };

        TaxFigures.Refresh(setting);

        setting.Rules.IncomeTax.ShouldBeEmpty();
        setting.Changed.ShouldBeTrue();
    }

    [Fact]
    public void Undoing_takes_the_figures_rules_again()
    {
        var setting = new TaxSetting { BasedOn = TaxChoice.Of(Country.Germany, 2025), Rules = new TaxSystemData(), Changed = true };

        TaxFigures.Revert(setting);

        setting.Rules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.For(Country.Germany, 2025));
        setting.Changed.ShouldBeFalse();
    }

    [Fact]
    public void Rules_follow_their_figures_only_when_they_are_the_same()
    {
        TaxFigures.FollowsFigures(new TaxSetting()).ShouldBeTrue();
        TaxFigures.FollowsFigures(new TaxSetting { Changed = true }).ShouldBeTrue();
        TaxFigures.FollowsFigures(new TaxSetting { Rules = new TaxSystemData() }).ShouldBeFalse();
        TaxFigures.FollowsFigures(new TaxSetting { BasedOn = TaxChoice.Blank(), Rules = new TaxSystemData() }).ShouldBeTrue();
        TaxFigures.FollowsFigures(new TaxSetting { BasedOn = TaxChoice.Of(Country.Netherlands, 1990) }).ShouldBeFalse();
    }

    [Fact]
    public void Every_change_needs_a_setting()
    {
        Should.Throw<ArgumentNullException>(() => TaxFigures.Pick(null!, TaxChoice.Blank()));
        Should.Throw<ArgumentNullException>(() => TaxFigures.Pick(new TaxSetting(), null!));
        Should.Throw<ArgumentNullException>(() => TaxFigures.Refresh(null!));
        Should.Throw<ArgumentNullException>(() => TaxFigures.Revert(null!));
        Should.Throw<ArgumentNullException>(() => TaxFigures.FollowsFigures(null!));
    }
}
