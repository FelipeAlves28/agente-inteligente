using MeetingAgent.Application.AI;

namespace MeetingAgent.Tests.AI;

public sealed class MessageSanitizerTests
{
    [Fact]
    public void RemovePlaceholders_WhenSignatureHasPlaceholders_ShouldDropThemAndDanglingSignOff()
    {
        const string content = "Agradecemos o contato. Atenciosamente, [Seu Nome] [Nome da Empresa]";

        var result = MessageSanitizer.RemovePlaceholders(content);

        Assert.Equal("Agradecemos o contato. Atenciosamente", result);
    }

    [Fact]
    public void RemovePlaceholders_WhenPlaceholderIsInline_ShouldNotLeaveSpaceBeforePunctuation()
    {
        const string content = "Prezado [Nome], confirmamos sua reunião.";

        var result = MessageSanitizer.RemovePlaceholders(content);

        Assert.Equal("Prezado, confirmamos sua reunião.", result);
    }

    [Fact]
    public void RemovePlaceholders_WhenPlaceholdersOnOwnLines_ShouldRemoveEmptyLines()
    {
        var content = string.Join('\n', "Nos vemos em breve.", "Atenciosamente,", "[Seu Nome]", "[Nome da Empresa]");

        var result = MessageSanitizer.RemovePlaceholders(content);

        Assert.Equal("Nos vemos em breve.\nAtenciosamente", result);
    }

    [Fact]
    public void RemovePlaceholders_WhenThereAreNoPlaceholders_ShouldKeepTextUnchanged()
    {
        const string content = "Olá, João! Podemos confirmar a reunião?";

        var result = MessageSanitizer.RemovePlaceholders(content);

        Assert.Equal(content, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RemovePlaceholders_WhenContentIsEmpty_ShouldReturnEmpty(string? content)
    {
        var result = MessageSanitizer.RemovePlaceholders(content);

        Assert.Equal(string.Empty, result);
    }
}
