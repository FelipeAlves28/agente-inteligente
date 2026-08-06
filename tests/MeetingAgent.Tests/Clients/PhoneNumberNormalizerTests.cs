using MeetingAgent.Domain.Clients;

namespace MeetingAgent.Tests.Clients;

public sealed class PhoneNumberNormalizerTests
{
    [Theory]
    [InlineData("(11) 98888-7777", "5511988887777")]
    [InlineData("11988887777", "5511988887777")]
    [InlineData("11 3333-4444", "551133334444")]
    public void Normalize_WhenNumberHasNoCountryCode_ShouldPrependBrazilCode(string input, string expected)
    {
        var result = PhoneNumberNormalizer.Normalize(input);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("+55 11 98888-7777", "5511988887777")]
    [InlineData("5511988887777", "5511988887777")]
    [InlineData("551133334444", "551133334444")]
    public void Normalize_WhenNumberAlreadyHasCountryCode_ShouldKeepIt(string input, string expected)
    {
        var result = PhoneNumberNormalizer.Normalize(input);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    public void Normalize_WhenThereAreNoDigits_ShouldReturnNull(string? input)
    {
        var result = PhoneNumberNormalizer.Normalize(input);

        Assert.Null(result);
    }

    [Fact]
    public void Normalize_WhenLengthIsUnexpected_ShouldKeepDigitsWithoutInventingCode()
    {
        var result = PhoneNumberNormalizer.Normalize("12345");

        Assert.Equal("12345", result);
    }
}
