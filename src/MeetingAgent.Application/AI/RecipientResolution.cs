using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.AI;

/// <summary>
/// Destinatário e canal escolhidos para o contato com o cliente (RF03.1/RF02).
/// </summary>
public sealed record RecipientResolution(
    MessageChannel Channel,
    string? Destination,
    string? ContactName);
