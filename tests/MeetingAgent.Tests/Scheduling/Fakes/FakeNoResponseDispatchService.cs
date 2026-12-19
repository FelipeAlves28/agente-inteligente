using MeetingAgent.Application.Scheduling;

namespace MeetingAgent.Tests.Scheduling.Fakes;

public sealed class FakeNoResponseDispatchService : INoResponseDispatchService
{
    public int Calls { get; private set; }

    public Task<int> DispatchNoResponsesAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(0);
    }
}
