namespace MeetingAgent.Application.AI;

/// <summary>
/// Classifica a resposta do cliente em uma intenção de negócio (RF05).
/// A implementação real usa IA; havendo indisponibilidade, aplica-se o
/// fallback por palavras-chave (RNF07).
/// </summary>
public interface IIntentClassifier
{
    Task<IntentClassificationResult> ClassifyAsync(IntentClassificationRequest request, CancellationToken cancellationToken = default);
}
