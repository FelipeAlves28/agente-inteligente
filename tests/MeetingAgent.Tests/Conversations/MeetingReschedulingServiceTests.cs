using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Calendar.Fakes;
using MeetingAgent.Tests.Common;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Conversations;

public sealed class MeetingReschedulingServiceTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    private const string CalendarId = "ana@x.com";
    private static readonly DateTime DesiredLocal = new(2026, 8, 11, 16, 0, 0); // terça 16:00 local

    [Fact]
    public async Task TryReschedule_WhenAvailableAndCalendarWrites_ShouldConfirmAndUpdateEvent()
    {
        var provider = Provider();
        var service = Build(new FakeAvailabilityService(available: true), provider);
        var meeting = MeetingWithEvent("evt-1");

        var outcome = await service.TryRescheduleAsync(meeting, DesiredLocal, requireCalendarWrite: true);

        Assert.Equal(RescheduleOutcomeKind.Confirmed, outcome.Kind);
        Assert.Equal(MeetingStatus.Rescheduled, meeting.Status);
        Assert.Equal(new DateTime(2026, 8, 11, 19, 0, 0, DateTimeKind.Utc), meeting.ScheduledAtUtc); // 16:00 SP => 19:00 UTC
        Assert.NotNull(provider.LastUpdate);
        Assert.Equal("evt-1", provider.LastUpdate!.Value.EventId);
    }

    [Fact]
    public async Task TryReschedule_WhenUnavailableWithAlternative_ShouldOfferAlternativeWithoutChangingMeeting()
    {
        var alternative = new DateTime(2026, 8, 11, 17, 0, 0);
        var service = Build(new FakeAvailabilityService(available: false, alternativeLocal: alternative), Provider());
        var meeting = MeetingWithEvent("evt-1");

        var outcome = await service.TryRescheduleAsync(meeting, DesiredLocal, requireCalendarWrite: true);

        Assert.Equal(RescheduleOutcomeKind.AlternativeAvailable, outcome.Kind);
        Assert.Equal(alternative, outcome.WhenLocal);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    [Fact]
    public async Task TryReschedule_WhenUnavailableWithoutAlternative_ShouldReturnNoAvailability()
    {
        var service = Build(new FakeAvailabilityService(available: false, alternativeLocal: null), Provider());
        var meeting = MeetingWithEvent("evt-1");

        var outcome = await service.TryRescheduleAsync(meeting, DesiredLocal, requireCalendarWrite: true);

        Assert.Equal(RescheduleOutcomeKind.NoAvailability, outcome.Kind);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    [Fact]
    public async Task TryReschedule_WhenCalendarWriteFails_ShouldNotConfirm()
    {
        var provider = Provider(updateFails: true);
        var service = Build(new FakeAvailabilityService(available: true), provider);
        var meeting = MeetingWithEvent("evt-1");

        var outcome = await service.TryRescheduleAsync(meeting, DesiredLocal, requireCalendarWrite: true);

        Assert.Equal(RescheduleOutcomeKind.CalendarFailed, outcome.Kind);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status); // RF47: não confirma sem sucesso no Calendar
    }

    [Fact]
    public async Task TryReschedule_WhenNoLinkedEventAndWriteNotRequired_ShouldConfirmLocally()
    {
        var service = Build(new FakeAvailabilityService(available: true), Provider());
        var meeting = MeetingWithoutEvent();

        var outcome = await service.TryRescheduleAsync(meeting, DesiredLocal, requireCalendarWrite: false);

        Assert.Equal(RescheduleOutcomeKind.Confirmed, outcome.Kind);
        Assert.Equal(MeetingStatus.Rescheduled, meeting.Status);
    }

    [Fact]
    public async Task TryReschedule_WhenNoLinkedEventAndWriteRequired_ShouldReturnCalendarFailed()
    {
        var service = Build(new FakeAvailabilityService(available: true), Provider());
        var meeting = MeetingWithoutEvent();

        var outcome = await service.TryRescheduleAsync(meeting, DesiredLocal, requireCalendarWrite: true);

        Assert.Equal(RescheduleOutcomeKind.CalendarFailed, outcome.Kind);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    private static MeetingReschedulingService Build(FakeAvailabilityService availability, FakeCalendarProvider provider)
    {
        var directory = new FakeImplanterDirectory(new ImplanterInfo("ana-id", "Ana", CalendarId));
        var clock = new FakeClock(new DateTime(2026, 8, 11, 12, 0, 0, DateTimeKind.Utc), SaoPaulo);
        var options = Options.Create(new AgentOptions { DefaultMeetingDurationMinutes = 60 });

        return new MeetingReschedulingService(availability, provider, directory, clock, options);
    }

    private static FakeCalendarProvider Provider(bool updateFails = false)
    {
        var byCalendar = new Dictionary<string, IReadOnlyList<CalendarEvent>>
        {
            [CalendarId] = Array.Empty<CalendarEvent>()
        };

        var updateReturnsNull = updateFails ? new HashSet<string> { CalendarId } : null;
        return new FakeCalendarProvider(byCalendar, updateReturnsNull: updateReturnsNull);
    }

    private static Meeting MeetingWithEvent(string eventId)
        => new("ana-id", "Ana", Client(), "Implantação", new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc), externalCalendarEventId: eventId);

    private static Meeting MeetingWithoutEvent()
        => new("ana-id", "Ana", Client(), "Implantação", new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc));

    private static Client Client() => new("João", "XPTO", null, "+5511999990001");
}
