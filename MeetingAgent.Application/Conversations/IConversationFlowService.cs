using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.Conversations;

public interface IConversationFlowService
{
    Task<ConversationFlowResult?> ProcessInboundReplyAsync(
        MessageChannel channel,
        string senderAddress,
        string message,
        CancellationToken cancellationToken = default);

    Task<ConversationFlowResult?> ProcessInboundAudioReplyAsync(
        MessageChannel channel,
        string senderAddress,
        InboundAudio audio,
        CancellationToken cancellationToken = default);
}
