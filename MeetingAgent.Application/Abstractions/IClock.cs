namespace MeetingAgent.Application.Abstractions;

public interface IClock
{
    DateTime UtcNow { get; }

    TimeZoneInfo TimeZone { get; }

    DateTime LocalNow { get; }

    DateTime ToLocal(DateTime utc);

    DateTime ToUtc(DateTime local);
}
