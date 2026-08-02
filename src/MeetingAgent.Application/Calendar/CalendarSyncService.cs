using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Repositories;

namespace MeetingAgent.Application.Calendar;

/// <summary>
/// Sincroniza as reuniões do dia seguinte a partir da agenda de cada implantador (RF01).
/// </summary>
public sealed class CalendarSyncService : ICalendarSyncService
{
    private readonly IImplanterDirectory _implanterDirectory;
    private readonly ICalendarProvider _calendarProvider;
    private readonly IMeetingRepository _meetingRepository;

    public CalendarSyncService(
        IImplanterDirectory implanterDirectory,
        ICalendarProvider calendarProvider,
        IMeetingRepository meetingRepository)
    {
        _implanterDirectory = implanterDirectory;
        _calendarProvider = calendarProvider;
        _meetingRepository = meetingRepository;
    }

    public async Task<CalendarSyncResult> SyncTomorrowAsync(CancellationToken cancellationToken = default)
    {
        var (fromUtc, toUtc) = GetTomorrowWindowUtc();
        var implanters = await _implanterDirectory.GetImplantersAsync(cancellationToken);

        var created = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var implanter in implanters)
        {
            if (string.IsNullOrWhiteSpace(implanter.CalendarId))
                continue;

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

        await _meetingRepository.SaveChangesAsync(cancellationToken);
        return new CalendarSyncResult(created, updated, skipped);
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

        if (existing is not null)
        {
            existing.UpdateFromCalendar(calendarEvent.Title, calendarEvent.StartUtc, calendarEvent.MeetingLink);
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
            meetingLink: calendarEvent.MeetingLink,
            externalCalendarEventId: calendarEvent.ExternalEventId);

        await _meetingRepository.AddAsync(meeting, cancellationToken);
        return SyncOutcome.Created;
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
