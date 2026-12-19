using MeetingAgent.Domain.Notifications;

namespace MeetingAgent.Application.Notifications;

public interface INotificationService
{
    Task NotifyImplanterAsync(
        int meetingId,
        string implanterUserId,
        NotificationReason reason,
        string details,
        CancellationToken cancellationToken = default);
}
