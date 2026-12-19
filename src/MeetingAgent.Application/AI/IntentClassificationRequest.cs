namespace MeetingAgent.Application.AI;

public sealed record IntentClassificationRequest(
    string ClientMessage,
    string? ConversationContext = null);
