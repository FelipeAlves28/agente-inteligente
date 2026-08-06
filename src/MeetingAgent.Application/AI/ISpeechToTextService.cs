namespace MeetingAgent.Application.AI;

/// <summary>
/// Converte um áudio recebido do cliente em texto (RF51/RF52). A implementação real
/// usa um serviço de STT adequado ao Português do Brasil; sem STT configurado ou em
/// caso de falha, o resultado é <see cref="SpeechToTextStatus.Failed"/> (RF60/RNF07).
/// </summary>
public interface ISpeechToTextService
{
    Task<SpeechToTextResult> TranscribeAsync(SpeechToTextRequest request, CancellationToken cancellationToken = default);
}
