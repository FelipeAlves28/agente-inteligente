using MeetingAgent.Application.AI;

namespace MeetingAgent.Tests.AI;

public sealed class TemplateMessageGeneratorTests
{
    private static readonly DateTime Scheduled = new(2026, 8, 2, 14, 0, 0, DateTimeKind.Utc);
    private readonly TemplateMessageGenerator _generator = new();

    [Fact]
    public async Task GenerateConfirmationAsync_WhenContactNameProvided_ShouldGreetByName()
    {
        var context = new MessageGenerationContext("João", "XPTO", "Ana", Scheduled);

        var message = await _generator.GenerateConfirmationAsync(context);

        Assert.Contains("João", message);
        Assert.Contains("02/08", message);
        Assert.Contains("14:00", message);
    }

    [Fact]
    public async Task GenerateConfirmationAsync_WhenContactNameMissing_ShouldStillProduceMessage()
    {
        var context = new MessageGenerationContext(null, "ACME", "Ana", Scheduled);

        var message = await _generator.GenerateConfirmationAsync(context);

        Assert.False(string.IsNullOrWhiteSpace(message));
    }
}
