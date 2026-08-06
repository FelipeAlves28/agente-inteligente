using MeetingAgent.Application.AI;
using MeetingAgent.Infrastructure.AI;

namespace MeetingAgent.Tests.AI;

public sealed class NullSpeechToTextServiceTests
{
    [Fact]
    public async Task TranscribeAsync_WhenSttDisabled_ShouldReturnFailed()
    {
        // Sem STT configurado, o agente pede reenvio ou texto (RF60/RNF07).
        var service = new NullSpeechToTextService();

        var result = await service.TranscribeAsync(new SpeechToTextRequest(new byte[] { 1, 2 }, "audio/ogg"));

        Assert.Equal(SpeechToTextStatus.Failed, result.Status);
        Assert.Equal(string.Empty, result.Text);
    }
}
