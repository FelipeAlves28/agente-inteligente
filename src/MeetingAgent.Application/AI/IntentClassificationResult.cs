using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.AI;

public sealed record IntentClassificationResult(IntentType Intent, double Confidence);
