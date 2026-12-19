using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Conversations;

public enum RescheduleOutcomeKind
{
    Confirmed,

    RequestedAvailable,

    AlternativeAvailable,

    NoAvailability,

    CalendarFailed
}

public enum UnavailableReason
{
    None,

    Weekend,

    OutsideBusinessHours,

    Conflict
}

public sealed record RescheduleOutcome(
    RescheduleOutcomeKind Kind,
    DateTime? WhenLocal,
    UnavailableReason Reason = UnavailableReason.None);

public interface IMeetingReschedulingService
{
    Task<RescheduleOutcome> CheckAvailabilityAsync(
        Meeting meeting,
        DateTime desiredStartLocal,
        CancellationToken cancellationToken = default);

    Task<RescheduleOutcome> TryRescheduleAsync(
        Meeting meeting,
        DateTime desiredStartLocal,
        bool requireCalendarWrite,
        CancellationToken cancellationToken = default);
}
