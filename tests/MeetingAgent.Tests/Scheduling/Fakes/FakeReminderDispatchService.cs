using MeetingAgent.Application.Scheduling;

namespace MeetingAgent.Tests.Scheduling.Fakes;

public sealed class FakeReminderDispatchService : IReminderDispatchService
{
    private readonly TaskCompletionSource _firstCall = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int DueRemindersCalls { get; private set; }

    /// <summary>Completa quando o primeiro ciclo do scheduler começa (esta é a primeira chamada do ciclo).</summary>
    public Task FirstCall => _firstCall.Task;

    public Task<int> DispatchDueRemindersAsync(CancellationToken cancellationToken = default)
    {
        DueRemindersCalls++;
        _firstCall.TrySetResult();
        return Task.FromResult(0);
    }

    public Task<ManualDispatchResult> DispatchReminderForMeetingAsync(int meetingId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}
