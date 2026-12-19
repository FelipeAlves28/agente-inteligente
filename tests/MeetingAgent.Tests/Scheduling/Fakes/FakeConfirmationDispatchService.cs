using MeetingAgent.Application.Scheduling;

namespace MeetingAgent.Tests.Scheduling.Fakes;

public sealed class FakeConfirmationDispatchService : IConfirmationDispatchService
{
    public int NextBusinessDayCalls { get; private set; }

    public Task<int> DispatchForNextBusinessDayAsync(CancellationToken cancellationToken = default)
    {
        NextBusinessDayCalls++;
        return Task.FromResult(0);
    }

    public Task<ManualDispatchResult> DispatchForMeetingAsync(int meetingId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}
