using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Domain.Meetings;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Calendar;

/// <summary>
/// Implementa a validação de disponibilidade (RF42) e a busca de alternativas (RF44)
/// consultando os eventos do implantador no Google Calendar. Sem agenda vinculada ou
/// provedor indisponível, trata como indisponível para não gerar confirmação falsa (RF47).
/// </summary>
public sealed class AvailabilityService : IAvailabilityService
{
    private const int SlotStepMinutes = 30;
    private const int MaxAlternativeDays = 7;

    private readonly IImplanterDirectory _implanterDirectory;
    private readonly ICalendarProvider _calendarProvider;
    private readonly IClock _clock;
    private readonly AgentOptions _options;

    public AvailabilityService(
        IImplanterDirectory implanterDirectory,
        ICalendarProvider calendarProvider,
        IClock clock,
        IOptions<AgentOptions> options)
    {
        _implanterDirectory = implanterDirectory;
        _calendarProvider = calendarProvider;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<bool> IsAvailableAsync(Meeting meeting, DateTime startLocal, CancellationToken cancellationToken = default)
    {
        var duration = ResolveDurationMinutes(meeting);
        if (!IsWithinBusinessHours(startLocal, duration))
            return false;

        var calendarId = await ResolveCalendarIdAsync(meeting, cancellationToken);
        if (calendarId is null)
            return false;

        var busy = await GetBusyIntervalsAsync(calendarId, DateOnly.FromDateTime(startLocal), meeting.ExternalCalendarEventId, cancellationToken);
        return !HasConflict(busy, startLocal, duration);
    }

    public async Task<DateTime?> FindAlternativeAsync(Meeting meeting, DateTime desiredStartLocal, CancellationToken cancellationToken = default)
    {
        var duration = ResolveDurationMinutes(meeting);
        var calendarId = await ResolveCalendarIdAsync(meeting, cancellationToken);
        if (calendarId is null)
            return null;

        // Prioridade 1: mesmo dia, a partir do horário solicitado (RF44).
        var sameDay = await FindInDayAsync(calendarId, meeting, desiredStartLocal, duration, cancellationToken);
        if (sameDay is not null)
            return sameDay;

        // Prioridade 2: próximos dias úteis, a partir do início do horário comercial.
        var day = DateOnly.FromDateTime(desiredStartLocal).AddDays(1);
        for (var offset = 0; offset < MaxAlternativeDays; offset++, day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            var dayStart = day.ToDateTime(new TimeOnly(_options.BusinessHourStart, 0), DateTimeKind.Unspecified);
            var found = await FindInDayAsync(calendarId, meeting, dayStart, duration, cancellationToken);
            if (found is not null)
                return found;
        }

        return null;
    }

    private async Task<DateTime?> FindInDayAsync(string calendarId, Meeting meeting, DateTime fromLocal, int durationMinutes, CancellationToken cancellationToken)
    {
        if (fromLocal.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return null;

        var busy = await GetBusyIntervalsAsync(calendarId, DateOnly.FromDateTime(fromLocal), meeting.ExternalCalendarEventId, cancellationToken);

        var candidate = AlignToStep(fromLocal);
        var businessEnd = fromLocal.Date.AddHours(_options.BusinessHourEnd);

        while (candidate.AddMinutes(durationMinutes) <= businessEnd)
        {
            if (IsWithinBusinessHours(candidate, durationMinutes) && !HasConflict(busy, candidate, durationMinutes))
                return candidate;

            candidate = candidate.AddMinutes(SlotStepMinutes);
        }

        return null;
    }

    private async Task<IReadOnlyList<(DateTime StartUtc, DateTime EndUtc)>> GetBusyIntervalsAsync(
        string calendarId,
        DateOnly localDay,
        string? ignoreEventId,
        CancellationToken cancellationToken)
    {
        var dayStartLocal = localDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var fromUtc = _clock.ToUtc(dayStartLocal);
        var toUtc = _clock.ToUtc(dayStartLocal.AddDays(1));

        var events = await _calendarProvider.GetEventsAsync(
            calendarId,
            new DateTimeOffset(fromUtc, TimeSpan.Zero),
            new DateTimeOffset(toUtc, TimeSpan.Zero),
            cancellationToken);

        return events
            .Where(calendarEvent => !string.Equals(calendarEvent.ExternalEventId, ignoreEventId, StringComparison.Ordinal))
            .Select(calendarEvent => (
                calendarEvent.StartUtc,
                calendarEvent.EndUtc ?? calendarEvent.StartUtc.AddMinutes(_options.DefaultMeetingDurationMinutes)))
            .ToList();
    }

    private bool HasConflict(IReadOnlyList<(DateTime StartUtc, DateTime EndUtc)> busy, DateTime startLocal, int durationMinutes)
    {
        var startUtc = _clock.ToUtc(startLocal);
        var endUtc = startUtc.AddMinutes(durationMinutes);

        return busy.Any(interval => startUtc < interval.EndUtc && interval.StartUtc < endUtc);
    }

    private bool IsWithinBusinessHours(DateTime startLocal, int durationMinutes)
    {
        if (startLocal.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return false;

        var businessStart = startLocal.Date.AddHours(_options.BusinessHourStart);
        var businessEnd = startLocal.Date.AddHours(_options.BusinessHourEnd);
        var endLocal = startLocal.AddMinutes(durationMinutes);

        return startLocal >= businessStart && endLocal <= businessEnd;
    }

    private int ResolveDurationMinutes(Meeting meeting)
    {
        if (meeting.Context?.EndUtc is { } endUtc && endUtc > meeting.ScheduledAtUtc)
            return (int)(endUtc - meeting.ScheduledAtUtc).TotalMinutes;

        return _options.DefaultMeetingDurationMinutes;
    }

    private async Task<string?> ResolveCalendarIdAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        var implanter = await _implanterDirectory.GetImplanterAsync(meeting.ImplanterUserId, cancellationToken);
        return string.IsNullOrWhiteSpace(implanter?.CalendarId) ? null : implanter!.CalendarId;
    }

    private static DateTime AlignToStep(DateTime value)
    {
        var minutesOverStep = value.Minute % SlotStepMinutes;
        var aligned = minutesOverStep == 0
            ? value.AddSeconds(-value.Second).AddMilliseconds(-value.Millisecond)
            : value.AddMinutes(SlotStepMinutes - minutesOverStep).AddSeconds(-value.Second).AddMilliseconds(-value.Millisecond);

        return aligned;
    }
}
