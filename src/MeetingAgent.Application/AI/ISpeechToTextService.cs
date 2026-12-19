namespace MeetingAgent.Application.AI;

public interface ISpeechToTextService
{
    Task<SpeechToTextResult> TranscribeAsync(SpeechToTextRequest request, CancellationToken cancellationToken = default);
}
