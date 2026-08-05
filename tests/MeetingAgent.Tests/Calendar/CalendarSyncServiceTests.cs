using MeetingAgent.Application.AI;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Calendar.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace MeetingAgent.Tests.Calendar;

public sealed class CalendarSyncServiceTests
{
    private static readonly ImplanterInfo Ana = new("ana-id", "Ana Implantadora", "ana@empresa.com");
    private static readonly ImplanterInfo Bruno = new("bruno-id", "Bruno Implantador", "bruno@empresa.local");
    private static readonly DateTime EventStart = new(2026, 8, 1, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SyncTomorrowAsync_WhenEventIsNew_ShouldCreateMeeting()
    {
        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-1",
            Title: "Implantação - Cliente XPTO",
            Description: null,
            StartUtc: EventStart,
            MeetingLink: "https://meet.google.com/abc-defg-hij",
            Attendees: new[] { new CalendarAttendee("cliente@xpto.com", "Cliente XPTO", IsOrganizer: false) },
            OrganizerEmail: "ana@empresa.com");

        var repository = new FakeMeetingRepository();
        var service = BuildService(repository, calendarEvent);

        var result = await service.SyncTomorrowAsync();

        Assert.Equal(1, result.Created);
        Assert.Equal(0, result.Updated);
        Assert.Equal(0, result.Skipped);

        var meeting = Assert.Single(repository.Meetings);
        Assert.Equal("evt-1", meeting.ExternalCalendarEventId);
        Assert.Equal("Implantação - Cliente XPTO", meeting.Title);
        Assert.Equal(Ana.UserId, meeting.ImplanterUserId);
        Assert.Equal("cliente@xpto.com", meeting.Client.Email);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task SyncTomorrowAsync_WhenEventAlreadyExists_ShouldUpdateMeeting()
    {
        var existing = new Meeting(
            Ana.UserId,
            Ana.Name,
            new Client("Cliente XPTO", null, "cliente@xpto.com", null),
            "Título antigo",
            EventStart,
            externalCalendarEventId: "evt-1");

        var newStart = EventStart.AddHours(2);
        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-1",
            Title: "Título atualizado",
            Description: null,
            StartUtc: newStart,
            MeetingLink: "https://meet.google.com/new-link",
            Attendees: new[] { new CalendarAttendee("cliente@xpto.com", "Cliente XPTO", IsOrganizer: false) },
            OrganizerEmail: "ana@empresa.com");

        var repository = new FakeMeetingRepository(existing);
        var service = BuildService(repository, calendarEvent);

        var result = await service.SyncTomorrowAsync();

        Assert.Equal(0, result.Created);
        Assert.Equal(1, result.Updated);
        Assert.Equal(0, result.Skipped);

        var meeting = Assert.Single(repository.Meetings);
        Assert.Equal("Título atualizado", meeting.Title);
        Assert.Equal(newStart, meeting.ScheduledAtUtc);
        Assert.Equal("https://meet.google.com/new-link", meeting.MeetingLink);
    }

    [Fact]
    public async Task SyncTomorrowAsync_WhenEventHasStructuredDescription_ShouldExtractContext()
    {
        var description = string.Join(
            '\n',
            "Cliente: Empresa XPTO",
            "Responsável: João Silva",
            "Implantador: Carlos Souza",
            "Objetivo: Treinamento do módulo financeiro",
            "Link: https://meet.google.com/abc-defg",
            "Observação: Cliente solicitou participação do time financeiro.");

        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-3",
            Title: "Implantação XPTO",
            Description: description,
            StartUtc: EventStart,
            MeetingLink: null,
            Attendees: new[] { new CalendarAttendee("cliente@xpto.com", "Cliente XPTO", IsOrganizer: false) },
            OrganizerEmail: "ana@empresa.com",
            EndUtc: EventStart.AddHours(1));

        var repository = new FakeMeetingRepository();
        var service = BuildService(repository, calendarEvent);

        await service.SyncTomorrowAsync();

        var meeting = Assert.Single(repository.Meetings);
        Assert.Equal(description, meeting.Description);
        Assert.Equal("Treinamento do módulo financeiro", meeting.MeetingType);
        Assert.Equal("https://meet.google.com/abc-defg", meeting.MeetingLink);
        Assert.NotNull(meeting.Context);
        Assert.Equal("João Silva", meeting.Context!.RepresentativeName);
        Assert.Equal("Cliente solicitou participação do time financeiro.", meeting.Context.Observations);
        Assert.Equal(EventStart.AddHours(1), meeting.Context.EndUtc);
    }

    [Fact]
    public async Task SyncTomorrowAsync_WhenEventHasNoContact_ShouldSkip()
    {
        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-2",
            Title: "Implantação sem contato",
            Description: null,
            StartUtc: EventStart,
            MeetingLink: null,
            Attendees: Array.Empty<CalendarAttendee>(),
            OrganizerEmail: null);

        var repository = new FakeMeetingRepository();
        var service = BuildService(repository, calendarEvent);

        var result = await service.SyncTomorrowAsync();

        Assert.Equal(0, result.Created);
        Assert.Equal(1, result.Skipped);
        Assert.Empty(repository.Meetings);
    }

    [Fact]
    public async Task SyncTomorrowAsync_WhenOneCalendarFails_ShouldSkipItAndSyncOthers()
    {
        var anaEvent = new CalendarEvent(
            ExternalEventId: "evt-ana",
            Title: "Implantação - Cliente XPTO",
            Description: null,
            StartUtc: EventStart,
            MeetingLink: null,
            Attendees: new[] { new CalendarAttendee("cliente@xpto.com", "Cliente XPTO", IsOrganizer: false) },
            OrganizerEmail: "ana@empresa.com");

        var repository = new FakeMeetingRepository();
        var provider = new FakeCalendarProvider(
            new Dictionary<string, IReadOnlyList<CalendarEvent>>
            {
                [Ana.CalendarId!] = new[] { anaEvent }
            },
            failingCalendars: new HashSet<string> { Bruno.CalendarId! });

        var directory = new FakeImplanterDirectory(Bruno, Ana);
        var service = new CalendarSyncService(
            directory,
            provider,
            repository,
            new MeetingContextExtractor(),
            NullLogger<CalendarSyncService>.Instance);

        var result = await service.SyncTomorrowAsync();

        Assert.Equal(1, result.Created);
        Assert.Equal(1, result.Failed);
        Assert.Equal(0, result.Updated);

        var meeting = Assert.Single(repository.Meetings);
        Assert.Equal("evt-ana", meeting.ExternalCalendarEventId);
        Assert.Equal(Ana.UserId, meeting.ImplanterUserId);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    private static CalendarSyncService BuildService(FakeMeetingRepository repository, params CalendarEvent[] events)
    {
        var provider = new FakeCalendarProvider(new Dictionary<string, IReadOnlyList<CalendarEvent>>
        {
            [Ana.CalendarId!] = events
        });

        var directory = new FakeImplanterDirectory(Ana);
        return new CalendarSyncService(
            directory,
            provider,
            repository,
            new MeetingContextExtractor(),
            NullLogger<CalendarSyncService>.Instance);
    }
}
