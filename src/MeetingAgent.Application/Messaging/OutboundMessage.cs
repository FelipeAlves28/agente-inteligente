using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.Messaging;

/// <summary>
/// Mensagem a ser entregue ao cliente por um canal (RF02).
/// </summary>
public sealed record OutboundMessage(
    MessageChannel Channel,
    string Destination,
    string Content,
    string? Subject = null);
