using MeetingAgent.Application.Calendar;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Tests.Calendar.Fakes;

/// <summary>
/// Refresher no-op para testes que não exercitam a releitura do Calendar (RF37).
/// </summary>
public sealed class FakeMeetingCalendarRefresher : IMeetingCalendarRefresher
{
    public int CallCount { get; private set; }

    public Task<bool> RefreshAsync(Meeting meeting, CancellationToken cancellationToken = default)
    {
        CallCount++;
        return Task.FromResult(false);
    }
}
