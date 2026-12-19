using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Risk;

public sealed record NoShowRiskAssessment(
    NoShowRiskLevel Level,
    int Score,
    IReadOnlyList<string> Reasons);
