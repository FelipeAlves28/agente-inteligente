using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Infrastructure.Time;

/// <summary>
/// Relógio do sistema (RNF14). O UTC vem de <c>DateTime.UtcNow</c>; o horário local
/// da operação é derivado do fuso configurado (RF40/RG-TZ). Fuso inválido recai em
/// UTC com log de aviso, sem interromper o fluxo (RNF07).
/// </summary>
public sealed class SystemClock : IClock
{
    private readonly TimeZoneInfo _timeZone;

    public SystemClock(IOptions<AgentOptions> options, ILogger<SystemClock> logger)
    {
        _timeZone = ResolveTimeZone(options.Value.TimeZoneId, logger);
    }

    public DateTime UtcNow => DateTime.UtcNow;

    public TimeZoneInfo TimeZone => _timeZone;

    public DateTime LocalNow => ToLocal(UtcNow);

    public DateTime ToLocal(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _timeZone);

    public DateTime ToUtc(DateTime local)
        => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), _timeZone);

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return TimeZoneInfo.Utc;

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            logger.LogWarning(exception, "Fuso horário '{TimeZoneId}' inválido; usando UTC como referência (RNF07).", timeZoneId);
            return TimeZoneInfo.Utc;
        }
    }
}
