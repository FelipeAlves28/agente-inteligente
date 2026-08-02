namespace MeetingAgent.Application.AI;

/// <summary>
/// Entrada para a classificação de intenção da resposta do cliente (RF05).
/// </summary>
public sealed record IntentClassificationRequest(
    string ClientMessage,
    string? ConversationContext = null);
