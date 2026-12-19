using MeetingAgent.Application.AI;

namespace MeetingAgent.Tests.Messaging.Fakes;

public sealed class FakeSpeechToTextService : ISpeechToTextService
{
    private readonly SpeechToTextResult _result;

    private FakeSpeechToTextService(SpeechToTextResult result) => _result = result;

    public List<SpeechToTextRequest> Requests { get; } = new();

    public static FakeSpeechToTextService Transcribing(string text)
        => new(SpeechToTextResult.Transcribed(text));

    public static FakeSpeechToTextService LowConfidence(string partialText = "")
        => new(SpeechToTextResult.LowConfidence(partialText));

    public static FakeSpeechToTextService Failing()
        => new(SpeechToTextResult.Failed());

    public Task<SpeechToTextResult> TranscribeAsync(SpeechToTextRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Task.FromResult(_result);
    }
}
