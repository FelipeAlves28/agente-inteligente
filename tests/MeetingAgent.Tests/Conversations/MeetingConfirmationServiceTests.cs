using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Calendar.Fakes;

namespace MeetingAgent.Tests.Conversations;

public sealed class MeetingConfirmationServiceTests
{
    private const string CalendarId = "ana@x.com";

    [Fact]
    public async Task TryConfirm_WhenCalendarAccepts_ShouldConfirmMeeting()
    {
        var provider = Provider();
        var service = Build(provider);
        var meeting = MeetingWithEvent("evt-1");

        var outcome = await service.TryConfirmAsync(meeting);

        Assert.Equal(ConfirmationOutcomeKind.Confirmed, outcome.Kind);
        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
        Assert.NotNull(provider.LastAccept);
        Assert.Equal("evt-1", provider.LastAccept!.Value.EventId);
        Assert.Equal(CalendarId, provider.LastAccept!.Value.AttendeeEmail);
    }

    [Fact]
    public async Task TryConfirm_WhenCalendarFails_ShouldNotConfirmMeeting()
    {
        // RF65: falha no Calendar mantém o status atual (não confirma).
        var provider = Provider(acceptFails: true);
        var service = Build(provider);
        var meeting = MeetingWithEvent("evt-1");

        var outcome = await service.TryConfirmAsync(meeting);

        Assert.Equal(ConfirmationOutcomeKind.CalendarFailed, outcome.Kind);
        Assert.NotEqual(MeetingStatus.Confirmed, meeting.Status);
    }

    [Fact]
    public async Task TryConfirm_WhenNoLinkedEvent_ShouldConfirmLocallyWithoutCalendar()
    {
        // RG-STATUS.2: sem evento vinculado, confirma localmente (offline).
        var provider = Provider();
        var service = Build(provider);
        var meeting = MeetingWithoutEvent();

        var outcome = await service.TryConfirmAsync(meeting);

        Assert.Equal(ConfirmationOutcomeKind.Confirmed, outcome.Kind);
        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
        Assert.Null(provider.LastAccept);
    }

    [Fact]
    public async Task TryConfirm_WhenNoCalendarConfigured_ShouldConfirmLocally()
    {
        // RG-STATUS.2/RNF07: sem Calendar configurado (calendarId nulo), sucesso determinístico.
        var provider = Provider();
        var service = Build(provider, calendarId: null);
        var meeting = MeetingWithEvent("evt-1");

        var outcome = await service.TryConfirmAsync(meeting);

        Assert.Equal(ConfirmationOutcomeKind.Confirmed, outcome.Kind);
        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
        Assert.Null(provider.LastAccept);
    }

    [Fact]
    public async Task TryConfirm_WhenCalendarSucceeds_ShouldCallAcceptWithCorrectAttendeeEmail()
    {
        // RF64: o RSVP é executado com o calendarId do implantador como email do participante.
        var provider = Provider();
        var service = Build(provider, calendarId: "implantador@empresa.com");
        var meeting = new Meeting(
            "ana-id", "Ana",
            new Client("João", null, null, "+5511999990001"),
            "Implantação",
            new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc),
            externalCalendarEventId: "evt-2");

        await service.TryConfirmAsync(meeting);

        Assert.Equal("implantador@empresa.com", provider.LastAccept!.Value.CalendarId);
        Assert.Equal("implantador@empresa.com", provider.LastAccept!.Value.AttendeeEmail);
    }

    private static MeetingConfirmationService Build(FakeCalendarProvider provider, string? calendarId = CalendarId)
    {
        var directory = new FakeImplanterDirectory(new ImplanterInfo("ana-id", "Ana", calendarId));
        return new MeetingConfirmationService(provider, directory);
    }

    private static FakeCalendarProvider Provider(bool acceptFails = false)
    {
        var byCalendar = new Dictionary<string, IReadOnlyList<CalendarEvent>>
        {
            [CalendarId] = Array.Empty<CalendarEvent>()
        };
        var acceptReturnsFalse = acceptFails ? new HashSet<string> { CalendarId } : null;
        return new FakeCalendarProvider(byCalendar, acceptReturnsFalse: acceptReturnsFalse);
    }

    private static Meeting MeetingWithEvent(string eventId)
        => new("ana-id", "Ana", Client(), "Implantação",
               new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc),
               externalCalendarEventId: eventId);

    private static Meeting MeetingWithoutEvent()
        => new("ana-id", "Ana", Client(), "Implantação",
               new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc));

    private static Client Client() => new("João", "XPTO", null, "+5511999990001");
}
