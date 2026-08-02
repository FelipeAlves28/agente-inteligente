using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Resultado do processamento de uma resposta do cliente pelo agente.
/// </summary>
public sealed record ConversationFlowResult(
    IntentType Intent,
    MeetingStatus Status,
    string Reply);
