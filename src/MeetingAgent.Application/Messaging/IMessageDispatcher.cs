namespace MeetingAgent.Application.Messaging;

/// <summary>
/// Roteia a mensagem para o canal responsável pelo seu <c>Channel</c> (RF02).
/// </summary>
public interface IMessageDispatcher
{
    Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default);
}
