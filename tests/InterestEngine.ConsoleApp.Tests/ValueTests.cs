using System.Globalization;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Tax;

namespace InterestEngine.ConsoleApp.Tests;

// Every way of writing a value that is read, and every one refused with its hint. A refusal quotes what was typed and names
// the flag it was given with, or nothing for a value given by its position.
public class ValueTests
{
    [Theory]
    [InlineData("350000", "350000")]
    [InlineData("1234.56", "1234.56")]
    [InlineData("1234.5", "1234.5")]
    [InlineData("-200", "-200")]
    [InlineData("0", "0")]
    public void An_amount_is_read(string text, string expected) =>
        ValueReader.Amount("--contribution", text).ShouldBe(decimal.Parse(expected, CultureInfo.InvariantCulture));

    [Theory]
    [InlineData("350.000")]
    [InlineData("350,000")]
    [InlineData("1.234")]
    [InlineData("1e5")]
    [InlineData("12 000")]
    [InlineData("€100")]
    [InlineData("abc")]
    [InlineData("")]
    public void Anything_else_is_not_an_amount(string text)
    {
        var message = Should.Throw<UsageException>(() => ValueReader.Amount("--contribution", text)).Message;

        message.ShouldStartWith($"'{text}' for --contribution isn't an amount");
        message.ShouldContain("like 350000, 350_000 or 1234.56");
    }

    // An _ between two digits is dropped before a number is read, however many there are and wherever they stand between
    // digits, so a long number can be grouped the way its writer reads it.
    [Theory]
    [InlineData("1_000", "1000")]
    [InlineData("1_0_0_0", "1000")]
    [InlineData("100_0", "1000")]
    [InlineData("1_______0__00", "1000")]
    [InlineData("350_000", "350000")]
    [InlineData("1_000_000.5", "1000000.5")]
    [InlineData("1_234.56", "1234.56")]
    [InlineData("1234.5_6", "1234.56")]
    [InlineData("1_234.5_6", "1234.56")]
    [InlineData("-2_00", "-200")]
    public void An_underscore_between_digits_is_dropped_from_an_amount(string text, string expected) =>
        ValueReader.Amount("--contribution", text).ShouldBe(decimal.Parse(expected, CultureInfo.InvariantCulture));

    // An _ needs a digit on both sides: not at either end, and not next to the sign or the decimal point. A third decimal
    // stays a third decimal when an _ stands between them.
    [Theory]
    [InlineData("_1000")]
    [InlineData("1000_")]
    [InlineData("_")]
    [InlineData("1__")]
    [InlineData("-_200")]
    [InlineData("_-200")]
    [InlineData("1_.5")]
    [InlineData("1._5")]
    [InlineData("1234.5_6_7")]
    public void An_underscore_without_a_digit_on_both_sides_is_not_an_amount(string text)
    {
        var message = Should.Throw<UsageException>(() => ValueReader.Amount("--contribution", text)).Message;

        message.ShouldStartWith($"'{text}' for --contribution isn't an amount");
        message.ShouldContain("like 350000, 350_000 or 1234.56");
    }

    [Fact]
    public void An_underscore_between_digits_is_dropped_from_every_kind_of_number()
    {
        ValueReader.Rate("--return", "1_0%").ShouldBe(0.10m);
        ValueReader.Rate("--return", "0.12_5%").ShouldBe(0.00125m);
        var range = ValueReader.RateOrRange("--return", "1_0%..2_0%");
        range.Minimum.ShouldBe(0.10m);
        range.Maximum.ShouldBe(0.20m);
        ValueReader.Months("--term", "36_0m").ShouldBe(360);
        ValueReader.Months("--term", "3_0y").ShouldBe(360);
        ValueReader.Months("--term", "3_0").ShouldBe(360);
        ValueReader.Years("--term", "2_4m").ShouldBe(2);
        ValueReader.Years("--term", "3_0y").ShouldBe(30);
        ValueReader.Year("--start-year", "2_040").ShouldBe(2040);
        ValueReader.WholeNumber("--runs", "100_000").ShouldBe(100_000);
        ValueReader.WholeNumber("--seed", "-1_0").ShouldBe(-10);
        ValueReader.Number("--correlation", "0.2_5").ShouldBe(0.25m);
    }

    [Fact]
    public void An_underscore_between_digits_is_dropped_from_the_numbers_inside_a_value()
    {
        var growth = ValueReader.Growth("--contribution-growth", "1_0%+5_0%inflation");
        growth.AnnualIncrease.ShouldBe(0.10m);
        growth.InflationLinkage.ShouldBe(0.50m);

        var income = ValueReader.Income("--income", "amount=65_000,from=2_030");
        income.Amount.ShouldBe(65_000m);
        income.FromYear.ShouldBe(2030);
        ValueReader.Income("--income", "65_000").Amount.ShouldBe(65_000m);

        var part = ValueReader.Part("--part", "principal=50_000,rate=3.5%,term=3_0y,fixed-period=12_0m");
        part.Principal.ShouldBe(50_000m);
        part.TermYears.ShouldBe(30);
        part.FixedRateMonths.ShouldBe(120);
    }

    [Theory]
    [InlineData("5_%")]
    [InlineData("_5%")]
    [InlineData("5%_")]
    [InlineData("-_1%")]
    [InlineData("4_.5%")]
    public void An_underscore_without_a_digit_on_both_sides_is_not_a_rate(string text) =>
        Should.Throw<UsageException>(() => ValueReader.Rate("--return", text)).Message.ShouldStartWith($"'{text}' for --return isn't a rate");

    [Theory]
    [InlineData("2%_..8%")]
    [InlineData("2%.._8%")]
    [InlineData("2_%..8%")]
    public void An_underscore_without_a_digit_on_both_sides_is_not_a_range(string text) =>
        Should.Throw<UsageException>(() => ValueReader.RateOrRange("--return", text)).Message.ShouldStartWith($"'{text}' for --return isn't a rate or range");

    [Theory]
    [InlineData("30_y")]
    [InlineData("30y_")]
    [InlineData("_30")]
    [InlineData("30_")]
    [InlineData("18_m")]
    public void An_underscore_without_a_digit_on_both_sides_is_not_a_duration(string text) =>
        Should.Throw<UsageException>(() => ValueReader.Months("--term", text)).Message.ShouldStartWith($"'{text}' for --term isn't a duration");

    [Theory]
    [InlineData("_2040")]
    [InlineData("2040_")]
    public void An_underscore_without_a_digit_on_both_sides_is_not_a_year(string text) =>
        Should.Throw<UsageException>(() => ValueReader.Year("--start-year", text)).Message.ShouldStartWith($"'{text}' for --start-year isn't a year");

    [Theory]
    [InlineData("_1000")]
    [InlineData("1000_")]
    [InlineData("-_10")]
    public void An_underscore_without_a_digit_on_both_sides_is_not_a_whole_number(string text) =>
        Should.Throw<UsageException>(() => ValueReader.WholeNumber("--runs", text)).Message.ShouldStartWith($"'{text}' for --runs isn't a whole number");

    [Theory]
    [InlineData("0_.5")]
    [InlineData("0._5")]
    [InlineData("0.5_")]
    public void An_underscore_without_a_digit_on_both_sides_is_not_a_number(string text) =>
        Should.Throw<UsageException>(() => ValueReader.Number("--correlation", text)).Message.ShouldStartWith($"'{text}' for --correlation isn't a number");

    // k and M aren't read, as m already means months in a duration and the words past a million differ by language, but
    // the refusal writes the number out.
    [Theory]
    [InlineData("350k", "350_000")]
    [InlineData("350K", "350_000")]
    [InlineData("1.5k", "1_500")]
    [InlineData("0.5k", "500")]
    [InlineData("-2k", "-2_000")]
    [InlineData("2M", "2_000_000")]
    [InlineData("2m", "2_000_000")]
    [InlineData("2.5M", "2_500_000")]
    [InlineData("1_000k", "1_000_000")]
    [InlineData("1.23456k", "1_234.56")]
    public void An_amount_with_k_or_m_is_refused_with_the_number_written_out(string text, string written)
    {
        Should.Throw<UsageException>(() => ValueReader.Amount("--contribution", text))
            .Message.ShouldBe($"'{text}' for --contribution isn't an amount: write it out, like {written}.");
        Should.Throw<UsageException>(() => ValueReader.Amount("", text))
            .Message.ShouldBe($"'{text}' isn't an amount: write it out, like {written}.");
    }

    [Theory]
    [InlineData("10k", "10_000")]
    [InlineData("10K", "10_000")]
    [InlineData("1.5k", "1_500")]
    [InlineData("1M", "1_000_000")]
    [InlineData("1m", "1_000_000")]
    public void A_whole_number_with_k_or_m_is_refused_with_the_number_written_out(string text, string written) =>
        Should.Throw<UsageException>(() => ValueReader.WholeNumber("--runs", text))
            .Message.ShouldBe($"'{text}' for --runs isn't a whole number: write it out, like {written}.");

    [Fact]
    public void A_number_with_k_or_m_that_would_still_be_refused_written_out_gets_the_usual_hint()
    {
        Should.Throw<UsageException>(() => ValueReader.Amount("--contribution", "1.234567k")).Message.ShouldContain("like 350000, 350_000 or 1234.56");
        Should.Throw<UsageException>(() => ValueReader.WholeNumber("--runs", "1.0005k")).Message.ShouldContain("like 1000 or 10_000");
    }

    [Fact]
    public void A_value_given_by_its_position_is_quoted_alone() =>
        Should.Throw<UsageException>(() => ValueReader.Amount("", "350,000")).Message.ShouldStartWith("'350,000' isn't an amount");

    [Theory]
    [InlineData("4%", "0.04")]
    [InlineData("4.25%", "0.0425")]
    [InlineData("7.9%", "0.079")]
    [InlineData("-1%", "-0.01")]
    [InlineData("0%", "0")]
    [InlineData("150%", "1.5")]
    public void A_rate_is_read_as_a_fraction(string text, string expected) =>
        ValueReader.Rate("--return", text).ShouldBe(decimal.Parse(expected, CultureInfo.InvariantCulture));

    [Fact]
    public void A_rate_without_a_percent_sign_is_refused_with_how_to_write_it()
    {
        Should.Throw<UsageException>(() => ValueReader.Rate("", "7.9")).Message.ShouldBe("'7.9' isn't a rate: write it with a %, like 7.9%.");
        Should.Throw<UsageException>(() => ValueReader.Rate("--return", "4")).Message.ShouldBe("'4' for --return isn't a rate: write it with a %, like 4%.");
        Should.Throw<UsageException>(() => ValueReader.Rate("--return", "0.04")).Message.ShouldContain("like 4%");
    }

    [Theory]
    [InlineData("4,5%")]
    [InlineData("%")]
    [InlineData("4%%")]
    [InlineData("abc%")]
    [InlineData("four")]
    [InlineData("")]
    public void Anything_else_is_not_a_rate(string text) =>
        Should.Throw<UsageException>(() => ValueReader.Rate("--return", text)).Message.ShouldStartWith($"'{text}' for --return isn't a rate");

    [Fact]
    public void A_range_is_read_lowest_first()
    {
        var range = ValueReader.RateOrRange("--return", "2%..8%");

        range.Minimum.ShouldBe(0.02m);
        range.Maximum.ShouldBe(0.08m);
        ValueReader.RateOrRange("--return", "-1%..3%").Minimum.ShouldBe(-0.01m);
    }

    [Fact]
    public void One_rate_is_a_fixed_rate()
    {
        var rate = ValueReader.RateOrRange("--return", "4%");

        rate.Minimum.ShouldBe(0.04m);
        rate.Maximum.ShouldBe(0.04m);
        rate.IsFixed.ShouldBeTrue();
    }

    [Fact]
    public void A_range_from_high_to_low_is_refused() =>
        Should.Throw<UsageException>(() => ValueReader.RateOrRange("--return", "8%..2%")).Message.ShouldContain("lowest first, like 2%..8%");

    [Theory]
    [InlineData("2..8%")]
    [InlineData("2%-8%")]
    [InlineData("2%..")]
    [InlineData("..8%")]
    [InlineData("2%..5%..8%")]
    [InlineData("2%...8%")]
    public void Anything_else_is_not_a_rate_or_range(string text)
    {
        var message = Should.Throw<UsageException>(() => ValueReader.RateOrRange("--return", text)).Message;

        message.ShouldStartWith($"'{text}' for --return isn't a rate or range");
        message.ShouldContain("like 2%..8%");
    }

    [Theory]
    [InlineData("30", 360)]
    [InlineData("30y", 360)]
    [InlineData("18m", 18)]
    [InlineData("1m", 1)]
    [InlineData("0", 0)]
    [InlineData("500y", 6000)]
    public void A_duration_is_read_in_months(string text, int months) => ValueReader.Months("--term", text).ShouldBe(months);

    [Theory]
    [InlineData("30", 30)]
    [InlineData("30y", 30)]
    [InlineData("24m", 2)]
    [InlineData("0", 0)]
    public void A_duration_is_read_in_whole_years_where_the_engine_counts_in_them(string text, int years) =>
        ValueReader.Years("--term", text).ShouldBe(years);

    [Theory]
    [InlineData("18m")]
    [InlineData("1.5y")]
    [InlineData("1.5")]
    public void A_duration_in_whole_years_refuses_part_of_a_year(string text) =>
        Should.Throw<UsageException>(() => ValueReader.Years("--term", text)).Message.ShouldContain("whole");

    [Fact]
    public void Part_of_a_year_is_written_in_months() =>
        Should.Throw<UsageException>(() => ValueReader.Months("--term", "1.5y")).Message.ShouldContain("like 18m");

    [Theory]
    [InlineData("30x")]
    [InlineData("y")]
    [InlineData("m")]
    [InlineData("-5")]
    [InlineData("30 y")]
    [InlineData("")]
    public void Anything_else_is_not_a_duration(string text)
    {
        var message = Should.Throw<UsageException>(() => ValueReader.Months("--term", text)).Message;

        message.ShouldStartWith($"'{text}' for --term isn't a duration");
        message.ShouldContain("like 30y or 18m");
    }

    [Fact]
    public void A_duration_whose_months_do_not_fit_a_whole_number_is_refused()
    {
        Should.Throw<UsageException>(() => ValueReader.Months("--term", "200000000y")).Message.ShouldContain("2,147,483,647");
        Should.Throw<UsageException>(() => ValueReader.Months("--term", "3000000000m")).Message.ShouldContain("2,147,483,647");
    }

    [Fact]
    public void A_year_is_read() => ValueReader.Year("--start-year", "2040").ShouldBe(2040);

    [Theory]
    [InlineData("2040.5")]
    [InlineData("abc")]
    [InlineData("20 40")]
    [InlineData("-2040")]
    [InlineData("99999999999")]
    [InlineData("")]
    public void Anything_else_is_not_a_year(string text) =>
        Should.Throw<UsageException>(() => ValueReader.Year("--start-year", text)).Message.ShouldStartWith($"'{text}' for --start-year isn't a year");

    [Theory]
    [InlineData("1000", 1000)]
    [InlineData("0", 0)]
    [InlineData("-7", -7)]
    [InlineData("2147483647", int.MaxValue)]
    public void A_whole_number_is_read(string text, int expected) => ValueReader.WholeNumber("--runs", text).ShouldBe(expected);

    [Theory]
    [InlineData("1.5")]
    [InlineData("1,000")]
    [InlineData("1e3")]
    [InlineData("abc")]
    public void Anything_else_is_not_a_whole_number(string text)
    {
        var message = Should.Throw<UsageException>(() => ValueReader.WholeNumber("--runs", text)).Message;

        message.ShouldStartWith($"'{text}' for --runs isn't a whole number");
        message.ShouldContain("like 1000 or 10_000");
    }

    [Fact]
    public void A_whole_number_too_large_for_the_engines_is_refused() =>
        Should.Throw<UsageException>(() => ValueReader.WholeNumber("--runs", "2147483648")).Message.ShouldContain("2,147,483,647");

    [Theory]
    [InlineData("0.2", "0.2")]
    [InlineData("-1", "-1")]
    [InlineData("1", "1")]
    public void A_number_is_read(string text, string expected) =>
        ValueReader.Number("--correlation", text).ShouldBe(decimal.Parse(expected, CultureInfo.InvariantCulture));

    [Theory]
    [InlineData("20%")]
    [InlineData("0,2")]
    [InlineData("abc")]
    public void Anything_else_is_not_a_number(string text) =>
        Should.Throw<UsageException>(() => ValueReader.Number("--correlation", text)).Message.ShouldStartWith($"'{text}' for --correlation isn't a number");

    [Fact]
    public void A_growth_is_none_inflation_or_a_rate_with_a_share_of_inflation()
    {
        ValueReader.Growth("--contribution-growth", "none").Kind.ShouldBe(GrowthKind.Stays);
        ValueReader.Growth("--contribution-growth", "inflation").Kind.ShouldBe(GrowthKind.FollowsInflation);
    }

    [Theory]
    [InlineData("2%", "0.02", "0")]
    [InlineData("-1%", "-0.01", "0")]
    [InlineData("1%+inflation", "0.01", "1")]
    [InlineData("1%+50%inflation", "0.01", "0.5")]
    [InlineData("50%inflation", "0", "0.5")]
    public void A_custom_growth_is_read(string text, string increase, string linkage)
    {
        var growth = ValueReader.Growth("--contribution-growth", text);

        growth.Kind.ShouldBe(GrowthKind.Custom);
        growth.AnnualIncrease.ShouldBe(decimal.Parse(increase, CultureInfo.InvariantCulture));
        growth.InflationLinkage.ShouldBe(decimal.Parse(linkage, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("2")]
    [InlineData("fast")]
    [InlineData("1%+inflation+2%")]
    [InlineData("")]
    public void Anything_else_is_not_a_growth(string text)
    {
        var message = Should.Throw<UsageException>(() => ValueReader.Growth("--contribution-growth", text)).Message;

        message.ShouldStartWith($"'{text}' for --contribution-growth isn't a growth");
        message.ShouldContain("1%+inflation");
    }

    [Fact]
    public void A_choice_is_written_in_kebab_case()
    {
        ValueReader.Choice<LoanRepaymentType>("--repayment", "annuity").ShouldBe(LoanRepaymentType.Annuity);
        ValueReader.Choice<LoanRepaymentType>("--repayment", "interest-only").ShouldBe(LoanRepaymentType.InterestOnly);
        ValueReader.Choice<LoanRepaymentType>("--repayment", "fixed-payment").ShouldBe(LoanRepaymentType.FixedPayment);
        ValueReader.Choice<AssetClass>("--asset-class", "real-estate").ShouldBe(AssetClass.RealEstate);
        ValueReader.Choice<Period>("--period", "year").ShouldBe(Period.Year);
        ValueReader.Choice<MortgageRepaymentType>("--repayment", "linear").ShouldBe(MortgageRepaymentType.Linear);
    }

    [Theory]
    [InlineData("interest_only")]
    [InlineData("interestonly")]
    [InlineData("interest only")]
    [InlineData("balloon")]
    public void Anything_else_is_refused_with_the_choices(string text)
    {
        var message = Should.Throw<UsageException>(() => ValueReader.Choice<LoanRepaymentType>("--repayment", text)).Message;

        message.ShouldStartWith($"'{text}' for --repayment isn't one of the choices");
        message.ShouldContain("annuity, linear, interest-only or fixed-payment");
    }

    [Fact]
    public void A_choice_can_be_limited_to_some_of_its_values() =>
        Should.Throw<UsageException>(() => ValueReader.Choice("--movement", "custom", [MovementKind.Default, MovementKind.Independent]))
            .Message.ShouldContain("default or independent");

    [Fact]
    public void An_income_is_an_amount()
    {
        var income = ValueReader.Income("--income", "65000");

        income.Amount.ShouldBe(65_000m);
        income.Growth.Kind.ShouldBe(GrowthKind.FollowsInflation);
        income.FromYear.ShouldBeNull();
        income.UntilYear.ShouldBeNull();
    }

    [Fact]
    public void An_income_can_say_how_it_grows_and_when_it_is_earned()
    {
        var income = ValueReader.Income("--income", "amount=65000,growth=2%,from=2030,until=2055");

        income.Amount.ShouldBe(65_000m);
        income.Growth.Kind.ShouldBe(GrowthKind.Custom);
        income.Growth.AnnualIncrease.ShouldBe(0.02m);
        income.FromYear.ShouldBe(2030);
        income.UntilYear.ShouldBe(2055);
        ValueReader.Income("--income", "amount=65000,growth=none").Growth.Kind.ShouldBe(GrowthKind.Stays);
    }

    [Theory]
    [InlineData("growth=2%", "amount=")]
    [InlineData("amount=65000,colour=red", "amount, growth, from and until")]
    [InlineData("amount=65000,amount=1", "twice")]
    [InlineData("amount=", "amount")]
    [InlineData("65000,from=2030", "amount=")]
    [InlineData("amount=65000,from=2030.5", "'2030.5'")]
    public void An_income_that_cannot_be_read_is_refused(string text, string hint) =>
        Should.Throw<UsageException>(() => ValueReader.Income("--income", text)).Message.ShouldContain(hint);

    [Fact]
    public void A_loan_part_has_a_principal_rate_repayment_and_term()
    {
        var part = ValueReader.Part("--part", "principal=50000,rate=3.5%,repayment=interest-only,term=25y");

        part.Principal.ShouldBe(50_000m);
        part.InterestRate.ShouldBe(0.035m);
        part.RepaymentType.ShouldBe(MortgageRepaymentType.InterestOnly);
        part.TermYears.ShouldBe(25);
        part.FixedRateMonths.ShouldBeNull();
        part.InterestDeductionMonths.ShouldBeNull();
    }

    [Fact]
    public void A_loan_part_is_an_annuity_over_30_years_unless_it_says_otherwise()
    {
        var part = ValueReader.Part("--part", "principal=50000,rate=3.5%");

        part.RepaymentType.ShouldBe(MortgageRepaymentType.Annuity);
        part.TermYears.ShouldBe(30);
    }

    [Fact]
    public void A_loan_part_can_have_a_fixed_period_and_a_deduction_period()
    {
        var part = ValueReader.Part("--part", "principal=50000,rate=3.5%,fixed-period=10y,deduction-period=20y");

        part.FixedRateMonths.ShouldBe(120);
        part.InterestDeductionMonths.ShouldBe(240);
    }

    [Theory]
    [InlineData("rate=3.5%", "principal=")]
    [InlineData("principal=50000", "rate=")]
    [InlineData("principal=50000,rate=3.5%,term=18m", "whole")]
    [InlineData("principal=50000,rate=3.5%,colour=red", "principal, rate, repayment, term, fixed-period and deduction-period")]
    [InlineData("principal=50000,rate=3.5%,repayment=fixed-payment", "annuity, linear or interest-only")]
    [InlineData("principal=50000,rate=3.5", "'3.5'")]
    public void A_loan_part_that_cannot_be_read_is_refused(string text, string hint) =>
        Should.Throw<UsageException>(() => ValueReader.Part("--part", text)).Message.ShouldContain(hint);
}
