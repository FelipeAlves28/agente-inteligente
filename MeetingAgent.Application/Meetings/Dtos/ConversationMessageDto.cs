using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.Meetings.Dtos;

public sealed record ConversationMessageDto(
    MessageDirection Direction,
    MessageChannel Channel,
    MessageKind Kind,
    string Content,
    DateTime SentAtLocal,
    IntentType? DetectedIntent,
    double? IntentConfidence,
    string? ActionTaken);
