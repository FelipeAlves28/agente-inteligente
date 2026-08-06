using MeetingAgent.Application.AI;

namespace MeetingAgent.Tests.Messaging.Fakes;

/// <summary>
/// STT determinístico para testes. Por padrão devolve <see cref="SpeechToTextStatus.Failed"/>
/// (equivale ao ambiente sem transcrição — RF60); os construtores nomeados simulam os demais
/// estados (RG-AUDIO.2). Registra as requisições recebidas para asserções.
/// </summary>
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
