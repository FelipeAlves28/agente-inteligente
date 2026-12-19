using MeetingAgent.Application.Abstractions;

namespace MeetingAgent.Tests.Common;

public sealed class FakeClock : IClock
{
    public FakeClock(DateTime utcNow, TimeZoneInfo? timeZone = null)
    {
        UtcNow = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
        TimeZone = timeZone ?? TimeZoneInfo.Utc;
    }

    public DateTime UtcNow { get; }

    public TimeZoneInfo TimeZone { get; }

    public DateTime LocalNow => ToLocal(UtcNow);

    public DateTime ToLocal(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZone);

    public DateTime ToUtc(DateTime local)
        => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeZone);
}
