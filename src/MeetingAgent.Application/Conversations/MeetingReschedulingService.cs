using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Domain.Meetings;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Implementa a confirmação de reagendamento em horário local (RF40): valida a disponibilidade
/// (RF42/RF50), grava o novo horário no Google Calendar (RF43) e só então reagenda a reunião
/// (RF47). Sem conflito resolvido, oferece alternativa (RF44). Aplica o fallback offline (RG-REAG.4).
/// </summary>
public sealed class MeetingReschedulingService : IMeetingReschedulingService
{
    private readonly IAvailabilityService _availability;
    private readonly ICalendarProvider _calendarProvider;
    private readonly IImplanterDirectory _implanterDirectory;
    private readonly IClock _clock;
    private readonly AgentOptions _options;

    public MeetingReschedulingService(
        IAvailabilityService availability,
        ICalendarProvider calendarProvider,
        IImplanterDirectory implanterDirectory,
        IClock clock,
        IOptions<AgentOptions> options)
    {
        _availability = availability;
        _calendarProvider = calendarProvider;
        _implanterDirectory = implanterDirectory;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<RescheduleOutcome> CheckAvailabilityAsync(
        Meeting meeting,
        DateTime desiredStartLocal,
        CancellationToken cancellationToken = default)
    {
        if (await _availability.IsAvailableAsync(meeting, desiredStartLocal, cancellationToken))
            return new RescheduleOutcome(RescheduleOutcomeKind.RequestedAvailable, desiredStartLocal);

        var alternative = await _availability.FindAlternativeAsync(meeting, desiredStartLocal, cancellationToken);
        return alternative is null
            ? new RescheduleOutcome(RescheduleOutcomeKind.NoAvailability, null)
            : new RescheduleOutcome(RescheduleOutcomeKind.AlternativeAvailable, alternative);
    }

    public async Task<RescheduleOutcome> TryRescheduleAsync(
        Meeting meeting,
        DateTime desiredStartLocal,
        bool requireCalendarWrite,
        CancellationToken cancellationToken = default)
    {
        var availability = await CheckAvailabilityAsync(meeting, desiredStartLocal, cancellationToken);
        if (availability.Kind != RescheduleOutcomeKind.RequestedAvailable)
            return availability;

        return await ApplyAsync(meeting, desiredStartLocal, requireCalendarWrite, cancellationToken);
    }

    private async Task<RescheduleOutcome> ApplyAsync(
        Meeting meeting,
        DateTime newStartLocal,
        bool requireCalendarWrite,
        CancellationToken cancellationToken)
    {
        var startUtc = _clock.ToUtc(newStartLocal);

        // Sem evento vinculado: não há o que gravar no Calendar.
        if (string.IsNullOrWhiteSpace(meeting.ExternalCalendarEventId))
        {
            if (requireCalendarWrite)
                return new RescheduleOutcome(RescheduleOutcomeKind.CalendarFailed, null);

            meeting.ConfirmReschedule(startUtc); // Fluxo A offline: confirma localmente (RG-REAG.4)
            return new RescheduleOutcome(RescheduleOutcomeKind.Confirmed, newStartLocal);
        }

        var calendarId = await ResolveCalendarIdAsync(meeting, cancellationToken);
        if (calendarId is null)
            return requireCalendarWrite
                ? new RescheduleOutcome(RescheduleOutcomeKind.CalendarFailed, null)
                : LocalConfirm(meeting, startUtc, newStartLocal);

        var endUtc = startUtc.AddMinutes(ResolveDurationMinutes(meeting));
        var updated = await _calendarProvider.UpdateEventScheduleAsync(
            calendarId,
            meeting.ExternalCalendarEventId!,
            new DateTimeOffset(startUtc, TimeSpan.Zero),
            new DateTimeOffset(endUtc, TimeSpan.Zero),
            cancellationToken);

        if (updated is null)
            return new RescheduleOutcome(RescheduleOutcomeKind.CalendarFailed, null);

        meeting.ConfirmReschedule(startUtc); // RF47: só reagenda após sucesso no Calendar
        return new RescheduleOutcome(RescheduleOutcomeKind.Confirmed, newStartLocal);
    }

    private static RescheduleOutcome LocalConfirm(Meeting meeting, DateTime startUtc, DateTime newStartLocal)
    {
        meeting.ConfirmReschedule(startUtc);
        return new RescheduleOutcome(RescheduleOutcomeKind.Confirmed, newStartLocal);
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
}
