using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.Messaging;

public interface IMessageChannel
{
    MessageChannel Channel { get; }

    Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default);
}
