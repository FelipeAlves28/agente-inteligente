namespace MeetingAgent.Domain.Notifications;

public enum NotificationReason
{
    EscalatedToHuman = 0,
    ClientCancelled = 1,
    ClientNoResponse = 2,

    ConfirmationFailed = 3
}
