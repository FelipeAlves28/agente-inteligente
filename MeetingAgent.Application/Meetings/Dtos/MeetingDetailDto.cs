using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Meetings.Dtos;

public sealed record MeetingDetailDto(
    int Id,
    string Title,
    string? MeetingType,
    string ClientDisplayName,
    string? ClientContactName,
    string? ClientCompanyName,
    string? ClientEmail,
    string? ClientPhone,
    string ImplanterName,
    DateTime ScheduledAtLocal,
    string? MeetingLink,
    MeetingStatus Status,
    int ConsecutiveRescheduleCount,
    NoShowRiskLevel RiskLevel,
    int RiskScore,
    IReadOnlyList<string> RiskReasons,
    IReadOnlyList<ConversationMessageDto> Messages,
    bool ConfirmationSent,
    bool ReminderSent);
