using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.AI;
using MeetingAgent.Application.Common.Time;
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
    private readonly IClock _clock;
    private readonly IBusinessCalendar _businessCalendar;

    public CalendarSyncService(
        IImplanterDirectory implanterDirectory,
        ICalendarProvider calendarProvider,
        IMeetingRepository meetingRepository,
        IMeetingContextExtractor contextExtractor,
        ILogger<CalendarSyncService> logger,
        IClock clock,
        IBusinessCalendar businessCalendar)
    {
        _implanterDirectory = implanterDirectory;
        _calendarProvider = calendarProvider;
        _meetingRepository = meetingRepository;
        _contextExtractor = contextExtractor;
        _logger = logger;
        _clock = clock;
        _businessCalendar = businessCalendar;
    }

    // RF75: na sexta-feira sincroniza a segunda; nos demais dias úteis, o dia seguinte (RF72/RF74).
    public async Task<CalendarSyncResult> SyncNextBusinessDayAsync(CancellationToken cancellationToken = default)
    {
        var (fromUtc, toUtc) = GetNextBusinessDayWindowUtc();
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
        var context = CalendarContextMapper.BuildContext(extraction, calendarEvent.EndUtc);
        var meetingLink = calendarEvent.MeetingLink ?? extraction.MeetingLink;
        var clientInfo = ResolveClientInfo(calendarEvent, implanter.CalendarId!, extraction);

        if (existing is not null)
        {
            existing.UpdateFromCalendar(
                calendarEvent.Title,
                calendarEvent.StartUtc,
                meetingLink,
                extraction.Objective,
                calendarEvent.Description,
                context);

            if (clientInfo is not null)
            {
                var client = existing.Client;
                client.UpdateContactInfo(
                    clientInfo.ContactName ?? client.ContactName,
                    clientInfo.CompanyName ?? client.CompanyName,
                    clientInfo.Email ?? client.Email,
                    clientInfo.PhoneNumber ?? client.PhoneNumber);
            }

            return SyncOutcome.Updated;
        }

        if (clientInfo is null)
            return SyncOutcome.Skipped;

        var meeting = new Meeting(
            implanter.UserId,
            implanter.Name,
            new Client(clientInfo.ContactName, clientInfo.CompanyName, clientInfo.Email, clientInfo.PhoneNumber),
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

    /// <summary>
    /// Nome padrão quando o evento não tem convidado real (apenas a lista interna "ALL") e a
    /// descrição não identifica o cliente.
    /// </summary>
    private const string DefaultClientContactName = "Cliente Implantação";

    /// <summary>
    /// Parte local do e-mail da lista de distribuição interna que o Google Calendar exibe quando
    /// a reunião é criada sem convidados (aparece como "ALL" / all@dominio). Não é um contato real.
    /// </summary>
    private const string InternalDistributionListLocalPart = "all";

    private static ClientContactInfo? ResolveClientInfo(
        CalendarEvent calendarEvent,
        string implanterCalendarId,
        MeetingContextExtraction extraction)
    {
        var attendee = calendarEvent.Attendees.FirstOrDefault(candidate =>
            !string.IsNullOrWhiteSpace(candidate.Email) &&
            !candidate.Email!.Equals(implanterCalendarId, StringComparison.OrdinalIgnoreCase) &&
            !candidate.IsOrganizer &&
            !IsInternalDistributionList(candidate.Email));

        var email = attendee?.Email ?? calendarEvent.OrganizerEmail;
        if (IsInternalDistributionList(email) ||
            (email is not null && email.Equals(implanterCalendarId, StringComparison.OrdinalIgnoreCase)))
        {
            // Sem convidado real, sobra apenas quem registrou o evento (a lista interna "ALL" ou o
            // próprio implantador); nenhum deles é o e-mail do cliente.
            email = null;
        }

        var phone = PhoneNumberNormalizer.Normalize(extraction.Phone);
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone))
            return null;

        var contactName =
            attendee?.DisplayName
            ?? extraction.RepresentativeName
            ?? extraction.ClientName
            ?? extraction.CompanyName
            ?? DefaultClientContactName;

        return new ClientContactInfo(contactName, extraction.CompanyName, email, phone);
    }

    private static bool IsInternalDistributionList(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var separatorIndex = email.IndexOf('@');
        if (separatorIndex <= 0)
            return false;

        var localPart = email[..separatorIndex];
        return localPart.Equals(InternalDistributionListLocalPart, StringComparison.OrdinalIgnoreCase);
    }

    private sealed record ClientContactInfo(string? ContactName, string? CompanyName, string? Email, string? PhoneNumber);

    // Janela calculada no horário local (RNF21): sexta → segunda, demais dias úteis → dia seguinte (RF74/RG-EXP.2).
    private (DateTimeOffset FromUtc, DateTimeOffset ToUtc) GetNextBusinessDayWindowUtc()
    {
        var todayLocal = DateOnly.FromDateTime(_clock.LocalNow);
        var targetLocal = _businessCalendar.NextBusinessDay(todayLocal);
        var fromLocal = targetLocal.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var fromUtc = new DateTimeOffset(_clock.ToUtc(fromLocal), TimeSpan.Zero);
        return (fromUtc, fromUtc.AddDays(1));
    }

    private enum SyncOutcome
    {
        Created,
        Updated,
        Skipped
    }
}
