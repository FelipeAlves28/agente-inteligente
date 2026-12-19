using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Conversations;

public sealed record ConversationFlowResult(
    IntentType Intent,
    MeetingStatus Status,
    string Reply);
