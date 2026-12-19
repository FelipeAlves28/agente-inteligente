using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Calendar;

public interface IAvailabilityService
{
    Task<bool> IsAvailableAsync(Meeting meeting, DateTime startLocal, CancellationToken cancellationToken = default);

    Task<DateTime?> FindAlternativeAsync(Meeting meeting, DateTime desiredStartLocal, CancellationToken cancellationToken = default);
}
