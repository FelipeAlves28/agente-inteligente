using MeetingAgent.Application.AI;

namespace MeetingAgent.Infrastructure.AI;

public sealed class NullSpeechToTextService : ISpeechToTextService
{
    public Task<SpeechToTextResult> TranscribeAsync(
        SpeechToTextRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult(SpeechToTextResult.Failed());
}
