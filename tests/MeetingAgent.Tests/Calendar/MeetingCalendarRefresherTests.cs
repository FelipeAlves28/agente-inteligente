using MeetingAgent.Application.AI;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Calendar.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace MeetingAgent.Tests.Calendar;

public sealed class MeetingCalendarRefresherTests
{
    private static readonly ImplanterInfo Ana = new("ana-id", "Ana Implantadora", "ana@empresa.com");
    private static readonly DateTime OriginalStart = new(2026, 8, 10, 14, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime UpdatedStart = new(2026, 8, 11, 16, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task RefreshAsync_WhenEventChanged_ShouldUpdateMeetingWithLatestData()
    {
        var meeting = MeetingWithEvent("evt-1");
        var updatedEvent = new CalendarEvent(
            ExternalEventId: "evt-1",
            Title: "Implantação XPTO (atualizada)",
            Description: "Responsável: João Silva\nObjetivo: Treinamento financeiro",
            StartUtc: UpdatedStart,
            MeetingLink: "https://meet.google.com/new-link",
            Attendees: Array.Empty<CalendarAttendee>(),
            OrganizerEmail: "ana@empresa.com",
            EndUtc: UpdatedStart.AddHours(1));

        var refresher = BuildRefresher(("ana@empresa.com", updatedEvent));

        var refreshed = await refresher.RefreshAsync(meeting);

        Assert.True(refreshed);
        Assert.Equal("Implantação XPTO (atualizada)", meeting.Title);
        Assert.Equal(UpdatedStart, meeting.ScheduledAtUtc);
        Assert.Equal("https://meet.google.com/new-link", meeting.MeetingLink);
        Assert.Equal("Treinamento financeiro", meeting.MeetingType);
        Assert.Equal("João Silva", meeting.Context!.RepresentativeName);
    }

    [Fact]
    public async Task RefreshAsync_WhenMeetingHasNoExternalEvent_ShouldReturnFalse()
    {
        var meeting = new Meeting("ana-id", "Ana", Client(), "Implantação", OriginalStart);
        var refresher = BuildRefresher();

        var refreshed = await refresher.RefreshAsync(meeting);

        Assert.False(refreshed);
        Assert.Equal("Implantação", meeting.Title);
        Assert.Equal(OriginalStart, meeting.ScheduledAtUtc);
    }

    [Fact]
    public async Task RefreshAsync_WhenCalendarIsUnavailable_ShouldReturnFalseAndKeepData()
    {
        var meeting = MeetingWithEvent("evt-1");
        var provider = new FakeCalendarProvider(
            new Dictionary<string, IReadOnlyList<CalendarEvent>>(),
            failingCalendars: new HashSet<string> { "ana@empresa.com" });
        var refresher = new MeetingCalendarRefresher(
            new FakeImplanterDirectory(Ana),
            provider,
            new MeetingContextExtractor(),
            NullLogger<MeetingCalendarRefresher>.Instance);

        var refreshed = await refresher.RefreshAsync(meeting);

        Assert.False(refreshed);
        Assert.Equal("Implantação", meeting.Title);
        Assert.Equal(OriginalStart, meeting.ScheduledAtUtc);
    }

    private static Meeting MeetingWithEvent(string externalEventId)
        => new("ana-id", "Ana", Client(), "Implantação", OriginalStart, externalCalendarEventId: externalEventId);

    private static Client Client() => new("João", "XPTO", null, "+5511999990001");

    private static MeetingCalendarRefresher BuildRefresher(params (string CalendarId, CalendarEvent Event)[] events)
    {
        var byCalendar = events
            .GroupBy(entry => entry.CalendarId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<CalendarEvent>)group.Select(entry => entry.Event).ToList());

        var provider = new FakeCalendarProvider(byCalendar);

        return new MeetingCalendarRefresher(
            new FakeImplanterDirectory(Ana),
            provider,
            new MeetingContextExtractor(),
            NullLogger<MeetingCalendarRefresher>.Instance);
    }
}
