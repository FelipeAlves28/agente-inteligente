using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Meetings.Dtos;

public sealed record MeetingListItemDto(
    int Id,
    string Title,
    string ClientDisplayName,
    string ImplanterName,
    DateTime ScheduledAtLocal,
    MeetingStatus Status,
    NoShowRiskLevel RiskLevel);
