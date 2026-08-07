using MeetingAgent.Application.AI;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Calendar.Fakes;
using MeetingAgent.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Calendar;

public sealed class CalendarSyncServiceTests
{
    private static readonly ImplanterInfo Ana = new("ana-id", "Ana Implantadora", "ana@empresa.com");
    private static readonly ImplanterInfo Bruno = new("bruno-id", "Bruno Implantador", "bruno@empresa.local");
    // EventStart = quinta 06/08; FakeClock agora é quarta 05/08, logo próximo dia útil = quinta (RF72).
    private static readonly DateTime EventStart = new(2026, 8, 6, 14, 0, 0, DateTimeKind.Utc);
    // Quarta 05/08: next business day = quinta 06/08
    private static readonly DateTime NowUtc = new(2026, 8, 5, 9, 0, 0, DateTimeKind.Utc);
    private static readonly IOptions<AgentOptions> DefaultOptions = Options.Create(new AgentOptions());

    [Fact]
    public async Task SyncNextBusinessDayAsync_WhenEventIsNew_ShouldCreateMeeting()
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

        var result = await service.SyncNextBusinessDayAsync();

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
    public async Task SyncNextBusinessDayAsync_WhenEventAlreadyExists_ShouldUpdateMeeting()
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

        var result = await service.SyncNextBusinessDayAsync();

        Assert.Equal(0, result.Created);
        Assert.Equal(1, result.Updated);
        Assert.Equal(0, result.Skipped);

        var meeting = Assert.Single(repository.Meetings);
        Assert.Equal("Título atualizado", meeting.Title);
        Assert.Equal(newStart, meeting.ScheduledAtUtc);
        Assert.Equal("https://meet.google.com/new-link", meeting.MeetingLink);
    }

    [Fact]
    public async Task SyncNextBusinessDayAsync_WhenEventHasStructuredDescription_ShouldExtractContext()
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

        await service.SyncNextBusinessDayAsync();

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
    public async Task SyncNextBusinessDayAsync_WhenDescriptionHasCompanyAndPhone_ShouldFillClientPanel()
    {
        var description = string.Join(
            '\n',
            "Cliente: Empresa XPTO",
            "Responsável: João Silva",
            "Telefone: (11) 98888-7777");

        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-fill",
            Title: "Implantação XPTO",
            Description: description,
            StartUtc: EventStart,
            MeetingLink: null,
            Attendees: new[] { new CalendarAttendee("cliente@xpto.com", "Cliente XPTO", IsOrganizer: false) },
            OrganizerEmail: "ana@empresa.com");

        var repository = new FakeMeetingRepository();
        var service = BuildService(repository, calendarEvent);

        await service.SyncNextBusinessDayAsync();

        var client = Assert.Single(repository.Meetings).Client;
        Assert.Equal("Cliente XPTO", client.ContactName);
        Assert.Equal("Empresa XPTO", client.CompanyName);
        Assert.Equal("cliente@xpto.com", client.Email);
        Assert.Equal("5511988887777", client.PhoneNumber);
    }

    [Fact]
    public async Task SyncNextBusinessDayAsync_WhenOnlyPhoneIsAvailable_ShouldCreateMeeting()
    {
        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-phone-only",
            Title: "Implantação sem e-mail",
            Description: "Telefone: (11) 98888-7777",
            StartUtc: EventStart,
            MeetingLink: null,
            Attendees: Array.Empty<CalendarAttendee>(),
            OrganizerEmail: null);

        var repository = new FakeMeetingRepository();
        var service = BuildService(repository, calendarEvent);

        var result = await service.SyncNextBusinessDayAsync();

        Assert.Equal(1, result.Created);
        var client = Assert.Single(repository.Meetings).Client;
        Assert.Null(client.Email);
        Assert.Equal("5511988887777", client.PhoneNumber);
    }

    [Fact]
    public async Task SyncNextBusinessDayAsync_WhenEventAlreadyExists_ShouldUpdateClientContactInfo()
    {
        var existing = new Meeting(
            Ana.UserId,
            Ana.Name,
            new Client("Cliente XPTO", null, "cliente@xpto.com", null),
            "Título antigo",
            EventStart,
            externalCalendarEventId: "evt-1");

        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-1",
            Title: "Título atualizado",
            Description: string.Join('\n', "Cliente: Empresa XPTO", "Telefone: (11) 98888-7777"),
            StartUtc: EventStart,
            MeetingLink: null,
            Attendees: new[] { new CalendarAttendee("cliente@xpto.com", "Cliente XPTO", IsOrganizer: false) },
            OrganizerEmail: "ana@empresa.com");

        var repository = new FakeMeetingRepository(existing);
        var service = BuildService(repository, calendarEvent);

        await service.SyncNextBusinessDayAsync();

        var client = Assert.Single(repository.Meetings).Client;
        Assert.Equal("Empresa XPTO", client.CompanyName);
        Assert.Equal("5511988887777", client.PhoneNumber);
    }

    [Fact]
    public async Task SyncNextBusinessDayAsync_WhenEventHasNoContact_ShouldSkip()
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

        var result = await service.SyncNextBusinessDayAsync();

        Assert.Equal(0, result.Created);
        Assert.Equal(1, result.Skipped);
        Assert.Empty(repository.Meetings);
    }

    [Fact]
    public async Task SyncNextBusinessDayAsync_WhenGuestIsInternalDistributionList_ShouldUseDescriptionNameWithoutEmail()
    {
        var description = string.Join(
            '\n',
            "Responsável: João Silva",
            "Telefone: (11) 98888-7777");

        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-all",
            Title: "Implantação sem convidado",
            Description: description,
            StartUtc: EventStart,
            MeetingLink: null,
            Attendees: new[] { new CalendarAttendee("all@01tec.com.br", "ALL", IsOrganizer: false) },
            OrganizerEmail: "ana@empresa.com");

        var repository = new FakeMeetingRepository();
        var service = BuildService(repository, calendarEvent);

        var result = await service.SyncNextBusinessDayAsync();

        Assert.Equal(1, result.Created);
        var client = Assert.Single(repository.Meetings).Client;
        Assert.Equal("João Silva", client.ContactName);
        Assert.Null(client.Email);
        Assert.Equal("5511988887777", client.PhoneNumber);
    }

    [Fact]
    public async Task SyncNextBusinessDayAsync_WhenGuestIsInternalDistributionListAndNoName_ShouldUseDefaultContactName()
    {
        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-all-noname",
            Title: "Implantação sem convidado",
            Description: "Telefone: (11) 98888-7777",
            StartUtc: EventStart,
            MeetingLink: null,
            Attendees: new[] { new CalendarAttendee("all@01tec.com.br", "ALL", IsOrganizer: false) },
            OrganizerEmail: "ana@empresa.com");

        var repository = new FakeMeetingRepository();
        var service = BuildService(repository, calendarEvent);

        var result = await service.SyncNextBusinessDayAsync();

        Assert.Equal(1, result.Created);
        var client = Assert.Single(repository.Meetings).Client;
        Assert.Equal("Cliente Implantação", client.ContactName);
        Assert.Null(client.Email);
        Assert.Equal("5511988887777", client.PhoneNumber);
    }

    [Fact]
    public async Task SyncNextBusinessDayAsync_WhenGuestIsInternalDistributionListAndNoOtherContact_ShouldSkip()
    {
        var calendarEvent = new CalendarEvent(
            ExternalEventId: "evt-all-only",
            Title: "Implantação sem convidado",
            Description: null,
            StartUtc: EventStart,
            MeetingLink: null,
            Attendees: new[] { new CalendarAttendee("all@01tec.com.br", "ALL", IsOrganizer: false) },
            OrganizerEmail: "all@01tec.com.br");

        var repository = new FakeMeetingRepository();
        var service = BuildService(repository, calendarEvent);

        var result = await service.SyncNextBusinessDayAsync();

        Assert.Equal(0, result.Created);
        Assert.Equal(1, result.Skipped);
        Assert.Empty(repository.Meetings);
    }

    [Fact]
    public async Task SyncNextBusinessDayAsync_WhenOneCalendarFails_ShouldSkipItAndSyncOthers()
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
            NullLogger<CalendarSyncService>.Instance,
            new FakeClock(NowUtc),
            new BusinessCalendar(DefaultOptions));

        var result = await service.SyncNextBusinessDayAsync();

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
            NullLogger<CalendarSyncService>.Instance,
            new FakeClock(NowUtc),
            new BusinessCalendar(DefaultOptions));
    }
}
