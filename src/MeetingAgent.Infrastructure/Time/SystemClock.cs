using MeetingAgent.Application.Abstractions;

namespace MeetingAgent.Infrastructure.Time;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
