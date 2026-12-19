namespace MeetingAgent.Application.Messaging;

public interface IMessageDispatcher
{
    Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default);
}
