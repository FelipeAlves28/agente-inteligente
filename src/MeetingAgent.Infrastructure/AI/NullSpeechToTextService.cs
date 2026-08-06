using MeetingAgent.Application.AI;

namespace MeetingAgent.Infrastructure.AI;

/// <summary>
/// STT desabilitado (sem OpenAI configurado). Sempre retorna <see cref="SpeechToTextStatus.Failed"/>,
/// levando o agente a pedir que o cliente reenvie ou escreva a mensagem (RF60/RNF07).
/// </summary>
public sealed class NullSpeechToTextService : ISpeechToTextService
{
    public Task<SpeechToTextResult> TranscribeAsync(
        SpeechToTextRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult(SpeechToTextResult.Failed());
}
