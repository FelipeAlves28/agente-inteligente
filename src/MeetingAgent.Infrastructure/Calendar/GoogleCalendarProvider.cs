using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;
using MeetingAgent.Application.Calendar;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Infrastructure.Calendar;

/// <summary>
/// Leitura real de eventos do Google Calendar via service account (RF01, RNF08).
/// </summary>
public sealed class GoogleCalendarProvider : ICalendarProvider
{
    private readonly GoogleCalendarOptions _options;
    private readonly ILogger<GoogleCalendarProvider> _logger;
    private readonly GoogleCredential _credential;

    public GoogleCalendarProvider(IOptions<GoogleCalendarOptions> options, ILogger<GoogleCalendarProvider> logger)
    {
        _options = options.Value;
        _logger = logger;

        // Escopo de leitura e escrita: leitura para RF01/RF37/RF42; escrita para reagendar o evento (RF43).
        _credential = GoogleCredential
            .FromFile(_options.ServiceAccountJsonPath)
            .CreateScoped(CalendarService.Scope.Calendar);
    }

    public async Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(
        string calendarId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        using var service = CreateService(calendarId);

        var request = service.Events.List(calendarId);
        request.TimeMinDateTimeOffset = fromUtc;
        request.TimeMaxDateTimeOffset = toUtc;
        request.SingleEvents = true;
        request.ShowDeleted = false;
        request.OrderBy = EventsResource.ListRequest.OrderByEnum.StartTime;

        var response = await request.ExecuteAsync(cancellationToken);

        if (response.Items is null)
            return Array.Empty<CalendarEvent>();

        var events = new List<CalendarEvent>();
        foreach (var item in response.Items)
        {
            var mapped = Map(item);
            if (mapped is not null)
                events.Add(mapped);
        }

        _logger.LogInformation("{Count} eventos lidos da agenda {CalendarId}.", events.Count, calendarId);
        return events;
    }

    public async Task<CalendarEvent?> GetEventAsync(
        string calendarId,
        string externalEventId,
        CancellationToken cancellationToken = default)
    {
        using var service = CreateService(calendarId);

        try
        {
            var item = await service.Events.Get(calendarId, externalEventId).ExecuteAsync(cancellationToken);
            return item is null || item.Status == "cancelled" ? null : Map(item);
        }
        catch (Google.GoogleApiException exception) when (exception.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Evento {EventId} não encontrado na agenda {CalendarId}.", externalEventId, calendarId);
            return null;
        }
    }

    public async Task<CalendarEvent?> UpdateEventScheduleAsync(
        string calendarId,
        string externalEventId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken cancellationToken = default)
    {
        using var service = CreateService(calendarId);

        try
        {
            // Patch preserva os demais campos do evento; alteramos apenas início e fim (RF43).
            var patch = new Event
            {
                Start = new EventDateTime { DateTimeDateTimeOffset = startUtc },
                End = new EventDateTime { DateTimeDateTimeOffset = endUtc }
            };

            var updated = await service.Events.Patch(patch, calendarId, externalEventId).ExecuteAsync(cancellationToken);
            _logger.LogInformation("Evento {EventId} reagendado na agenda {CalendarId}.", externalEventId, calendarId);
            return Map(updated);
        }
        catch (Google.GoogleApiException exception)
        {
            _logger.LogWarning(exception, "Falha ao reagendar o evento {EventId} na agenda {CalendarId}.", externalEventId, calendarId);
            return null;
        }
    }

    public async Task<bool> AcceptEventAsync(
        string calendarId,
        string externalEventId,
        string attendeeEmail,
        CancellationToken cancellationToken = default)
    {
        using var service = CreateService(calendarId);

        try
        {
            // Patch preserva os demais campos; altera apenas o responseStatus do participante (RF64).
            var patch = new Event
            {
                Attendees = new List<EventAttendee>
                {
                    new() { Email = attendeeEmail, ResponseStatus = "accepted" }
                }
            };

            await service.Events.Patch(patch, calendarId, externalEventId).ExecuteAsync(cancellationToken);
            _logger.LogInformation("Confirmação (RSVP accepted) registrada no evento {EventId} para {AttendeeEmail}.", externalEventId, attendeeEmail);
            return true;
        }
        catch (Google.GoogleApiException exception)
        {
            _logger.LogWarning(exception, "Falha ao registrar confirmação no evento {EventId} na agenda {CalendarId}.", externalEventId, calendarId);
            return false;
        }
    }

    private CalendarService CreateService(string calendarId)
    {
        var credential = _options.ImpersonateUsers
            ? _credential.CreateWithUser(calendarId)
            : _credential;

        return new CalendarService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = _options.ApplicationName
        });
    }

    private static CalendarEvent? Map(Event item)
    {
        var startUtc = item.Start?.DateTimeDateTimeOffset?.UtcDateTime;
        if (startUtc is null)
            return null;

        var endUtc = item.End?.DateTimeDateTimeOffset?.UtcDateTime;

        var attendees = (item.Attendees ?? new List<EventAttendee>())
            .Where(attendee => attendee.Resource != true)
            .Select(attendee => new CalendarAttendee(attendee.Email, attendee.DisplayName, attendee.Organizer == true))
            .ToList();

        return new CalendarEvent(
            item.Id,
            string.IsNullOrWhiteSpace(item.Summary) ? "(sem título)" : item.Summary,
            item.Description,
            startUtc.Value,
            ResolveMeetingLink(item),
            attendees,
            item.Organizer?.Email,
            endUtc);
    }

    private static string? ResolveMeetingLink(Event item)
    {
        if (!string.IsNullOrWhiteSpace(item.HangoutLink))
            return item.HangoutLink;

        var videoEntry = item.ConferenceData?.EntryPoints?
            .FirstOrDefault(entry => entry.EntryPointType == "video");

        return videoEntry?.Uri;
    }
}
