using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.Messaging;

public sealed record OutboundMessage(
    MessageChannel Channel,
    string Destination,
    string Content,
    string? Subject = null);
