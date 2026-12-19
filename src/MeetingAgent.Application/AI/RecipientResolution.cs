using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.AI;

public sealed record RecipientResolution(
    MessageChannel Channel,
    string? Destination,
    string? ContactName);
