using MeetingAgent.Application.AI;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Application.Calendar;

/// <summary>
/// Sincroniza as reuniões do dia seguinte a partir da agenda de cada implantador (RF01)
/// e extrai o contexto estruturado da descrição de cada evento (RF27/RF38).
/// </summary>
public sealed class CalendarSyncService : ICalendarSyncService
{
    private readonly IImplanterDirectory _implanterDirectory;
    private readonly ICalendarProvider _calendarProvider;
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingContextExtractor _contextExtractor;
    private readonly ILogger<CalendarSyncService> _logger;

    public CalendarSyncService(
        IImplanterDirectory implanterDirectory,
        ICalendarProvider calendarProvider,
        IMeetingRepository meetingRepository,
        IMeetingContextExtractor contextExtractor,
        ILogger<CalendarSyncService> logger)
    {
        _implanterDirectory = implanterDirectory;
        _calendarProvider = calendarProvider;
        _meetingRepository = meetingRepository;
        _contextExtractor = contextExtractor;
        _logger = logger;
    }

    public async Task<CalendarSyncResult> SyncTomorrowAsync(CancellationToken cancellationToken = default)
    {
        var (fromUtc, toUtc) = GetTomorrowWindowUtc();
        var implanters = await _implanterDirectory.GetImplantersAsync(cancellationToken);

        var created = 0;
        var updated = 0;
        var skipped = 0;
        var failed = 0;

        foreach (var implanter in implanters)
        {
            if (string.IsNullOrWhiteSpace(implanter.CalendarId))
                continue;

            try
            {
                var events = await _calendarProvider.GetEventsAsync(implanter.CalendarId, fromUtc, toUtc, cancellationToken);

                foreach (var calendarEvent in events)
                {
                    var outcome = await SyncEventAsync(implanter, calendarEvent, cancellationToken);
                    switch (outcome)
                    {
                        case SyncOutcome.Created:
                            created++;
                            break;
                        case SyncOutcome.Updated:
                            updated++;
                            break;
                        default:
                            skipped++;
                            break;
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // RNF07: a agenda inacessível de um implantador não interrompe o sync dos demais.
                failed++;
                _logger.LogWarning(
                    ex,
                    "Falha ao sincronizar a agenda {CalendarId} do implantador {Implanter}; os demais continuam.",
                    implanter.CalendarId,
                    implanter.Name);
            }
        }

        await _meetingRepository.SaveChangesAsync(cancellationToken);
        return new CalendarSyncResult(created, updated, skipped, failed);
    }

    private async Task<SyncOutcome> SyncEventAsync(
        ImplanterInfo implanter,
        CalendarEvent calendarEvent,
        CancellationToken cancellationToken)
    {
        var existing = await _meetingRepository.GetByExternalEventIdAsync(
            calendarEvent.ExternalEventId,
            implanter.UserId,
            cancellationToken);

        var extraction = await _contextExtractor.ExtractAsync(calendarEvent.Description, cancellationToken);
        var context = BuildContext(extraction, calendarEvent.EndUtc);
        var meetingLink = calendarEvent.MeetingLink ?? extraction.MeetingLink;

        if (existing is not null)
        {
            existing.UpdateFromCalendar(
                calendarEvent.Title,
                calendarEvent.StartUtc,
                meetingLink,
                extraction.Objective,
                calendarEvent.Description,
                context);
            return SyncOutcome.Updated;
        }

        var client = BuildClient(calendarEvent, implanter.CalendarId!);
        if (client is null)
            return SyncOutcome.Skipped;

        var meeting = new Meeting(
            implanter.UserId,
            implanter.Name,
            client,
            calendarEvent.Title,
            calendarEvent.StartUtc,
            meetingType: extraction.Objective,
            meetingLink: meetingLink,
            externalCalendarEventId: calendarEvent.ExternalEventId,
            description: calendarEvent.Description,
            context: context);

        await _meetingRepository.AddAsync(meeting, cancellationToken);
        return SyncOutcome.Created;
    }

    private static MeetingContext? BuildContext(MeetingContextExtraction extraction, DateTime? endUtc)
    {
        var context = new MeetingContext(
            extraction.RepresentativeName,
            extraction.Observations,
            extraction.AdditionalNotes,
            endUtc);

        return context.IsEmpty ? null : context;
    }

    private static Client? BuildClient(CalendarEvent calendarEvent, string implanterCalendarId)
    {
        var attendee = calendarEvent.Attendees.FirstOrDefault(candidate =>
            !string.IsNullOrWhiteSpace(candidate.Email) &&
            !candidate.Email!.Equals(implanterCalendarId, StringComparison.OrdinalIgnoreCase) &&
            !candidate.IsOrganizer);

        var email = attendee?.Email ?? calendarEvent.OrganizerEmail;
        if (string.IsNullOrWhiteSpace(email))
            return null;

        return new Client(attendee?.DisplayName, companyName: null, email: email, phoneNumber: null);
    }

    private static (DateTimeOffset FromUtc, DateTimeOffset ToUtc) GetTomorrowWindowUtc()
    {
        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        var fromUtc = new DateTimeOffset(tomorrow, TimeSpan.Zero);
        var toUtc = fromUtc.AddDays(1);
        return (fromUtc, toUtc);
    }

    private enum SyncOutcome
    {
        Created,
        Updated,
        Skipped
    }
}
