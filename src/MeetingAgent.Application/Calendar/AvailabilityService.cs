using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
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
    private const int MaxAlternativeDays = 7;

    private readonly IImplanterDirectory _implanterDirectory;
    private readonly ICalendarProvider _calendarProvider;
    private readonly IClock _clock;
    private readonly AgentOptions _options;
    private readonly IBusinessCalendar _businessCalendar;

    public AvailabilityService(
        IImplanterDirectory implanterDirectory,
        ICalendarProvider calendarProvider,
        IClock clock,
        IOptions<AgentOptions> options,
        IBusinessCalendar businessCalendar)
    {
        _implanterDirectory = implanterDirectory;
        _calendarProvider = calendarProvider;
        _clock = clock;
        _options = options.Value;
        _businessCalendar = businessCalendar;
    }

    public async Task<bool> IsAvailableAsync(Meeting meeting, DateTime startLocal, CancellationToken cancellationToken = default)
    {
        var duration = ResolveDurationMinutes(meeting);
        if (!_businessCalendar.IsWithinBusinessHours(startLocal, duration))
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

        // Prioridade 2: próximos dias úteis (RG-REAG.2/RG-EXP.2), a partir do início do horário comercial.
        var day = DateOnly.FromDateTime(desiredStartLocal).AddDays(1);
        for (var offset = 0; offset < MaxAlternativeDays; offset++, day = day.AddDays(1))
        {
            if (!_businessCalendar.IsBusinessDay(day))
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
        if (!_businessCalendar.IsBusinessDay(DateOnly.FromDateTime(fromLocal)))
            return null;

        var busy = await GetBusyIntervalsAsync(calendarId, DateOnly.FromDateTime(fromLocal), meeting.ExternalCalendarEventId, cancellationToken);

        var candidate = AlignToStep(fromLocal);
        var businessEnd = fromLocal.Date.AddHours(_options.BusinessHourEnd);

        while (candidate.AddMinutes(durationMinutes) <= businessEnd)
        {
            if (_businessCalendar.IsWithinBusinessHours(candidate, durationMinutes) && !HasConflict(busy, candidate, durationMinutes))
                return candidate;

            candidate = candidate.AddMinutes(_options.AlternativeSearchStepMinutes);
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

    private DateTime AlignToStep(DateTime value)
    {
        var minutesOverStep = value.Minute % _options.AlternativeSearchStepMinutes;
        var aligned = minutesOverStep == 0
            ? value.AddSeconds(-value.Second).AddMilliseconds(-value.Millisecond)
            : value.AddMinutes(_options.AlternativeSearchStepMinutes - minutesOverStep).AddSeconds(-value.Second).AddMilliseconds(-value.Millisecond);

        return aligned;
    }
}
