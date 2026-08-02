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
}
