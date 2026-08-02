using MeetingAgent.Application.Notifications;
using MeetingAgent.Domain.Notifications;

namespace MeetingAgent.Tests.Common;

public sealed class FakeNotificationService : INotificationService
{
    public List<(int MeetingId, string ImplanterUserId, NotificationReason Reason, string Details)> Notifications { get; } = new();

    public Task NotifyImplanterAsync(
        int meetingId,
        string implanterUserId,
        NotificationReason reason,
        string details,
        CancellationToken cancellationToken = default)
    {
        Notifications.Add((meetingId, implanterUserId, reason, details));
        return Task.CompletedTask;
    }
}
