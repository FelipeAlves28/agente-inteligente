using MeetingAgent.Application.Abstractions;

namespace MeetingAgent.Tests.Common;

/// <summary>
/// Relógio determinístico para testes. Por padrão o fuso é UTC (local == UTC);
/// informe um <see cref="TimeZoneInfo"/> para exercitar as regras de horário local (RF40).
/// </summary>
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
