namespace MeetingAgent.Domain.Meetings;

public enum MeetingStatus
{
    Scheduled = 0,
    ConfirmationSent = 1,
    Confirmed = 2,
    RescheduleRequested = 3,
    Rescheduled = 4,
    AwaitingHuman = 5,
    NoResponse = 6,
    Cancelled = 7
}
