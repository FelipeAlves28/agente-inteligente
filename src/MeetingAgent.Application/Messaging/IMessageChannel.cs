using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.Messaging;

/// <summary>
/// Canal de entrega de mensagens (WhatsApp, e-mail). Cada implementação
/// atende a um <see cref="MessageChannel"/> específico.
/// </summary>
public interface IMessageChannel
{
    MessageChannel Channel { get; }

    Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default);
}
