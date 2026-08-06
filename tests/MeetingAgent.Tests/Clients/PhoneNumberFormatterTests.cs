using MeetingAgent.Domain.Clients;

namespace MeetingAgent.Tests.Clients;

public sealed class PhoneNumberFormatterTests
{
    [Fact]
    public void FormatBrazilian_WhenMobileWithCountryCode_ShouldFormatFull()
    {
        var result = PhoneNumberFormatter.FormatBrazilian("5541991937037");

        Assert.Equal("+55 (41) 99193-7037", result);
    }

    [Fact]
    public void FormatBrazilian_WhenLandlineWithCountryCode_ShouldFormatFull()
    {
        var result = PhoneNumberFormatter.FormatBrazilian("554133334444");

        Assert.Equal("+55 (41) 3333-4444", result);
    }

    [Fact]
    public void FormatBrazilian_WhenNumberHasNoCountryCode_ShouldAssumeBrazil()
    {
        var result = PhoneNumberFormatter.FormatBrazilian("41991937037");

        Assert.Equal("+55 (41) 99193-7037", result);
    }

    [Fact]
    public void FormatBrazilian_WhenNumberHasSeparators_ShouldFormatFromDigits()
    {
        var result = PhoneNumberFormatter.FormatBrazilian("+55 (41) 99193-7037");

        Assert.Equal("+55 (41) 99193-7037", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void FormatBrazilian_WhenEmpty_ShouldReturnNull(string? value)
    {
        var result = PhoneNumberFormatter.FormatBrazilian(value);

        Assert.Null(result);
    }

    [Fact]
    public void FormatBrazilian_WhenNotABrazilianPattern_ShouldReturnOriginalValue()
    {
        var result = PhoneNumberFormatter.FormatBrazilian("12345");

        Assert.Equal("12345", result);
    }
}
