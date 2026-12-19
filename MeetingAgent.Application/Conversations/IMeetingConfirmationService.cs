using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Conversations;

public enum ConfirmationOutcomeKind
{
    Confirmed,

    CalendarFailed
}

public sealed record ConfirmationOutcome(ConfirmationOutcomeKind Kind);

public interface IMeetingConfirmationService
{
    Task<ConfirmationOutcome> TryConfirmAsync(Meeting meeting, CancellationToken cancellationToken = default);
}
