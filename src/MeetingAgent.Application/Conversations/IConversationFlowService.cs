using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Processa a resposta do cliente, decide a ação e responde pelo canal (RF05/RF06/RF07/RF09).
/// </summary>
public interface IConversationFlowService
{
    Task<ConversationFlowResult> ProcessClientReplyAsync(
        int meetingId,
        string clientMessage,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Processa uma resposta recebida por webhook, resolvendo a reunião pelo endereço do
    /// remetente. Retorna null quando o canal não é suportado ou nenhuma reunião ativa casa.
    /// </summary>
    Task<ConversationFlowResult?> ProcessInboundReplyAsync(
        MessageChannel channel,
        string senderAddress,
        string message,
        CancellationToken cancellationToken = default);
}
