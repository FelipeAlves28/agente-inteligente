using MeetingAgent.Domain.Notifications;

namespace MeetingAgent.Application.Notifications;

public sealed record NotificationListItemDto(
    int Id,
    int MeetingId,
    NotificationReason Reason,
    string Message,
    DateTime CreatedAtLocal,
    bool IsRead);
