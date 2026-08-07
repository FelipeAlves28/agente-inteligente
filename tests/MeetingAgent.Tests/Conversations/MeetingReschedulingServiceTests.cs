using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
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
    public async Task TryReschedule_WhenConfirmed_ShouldPersistEndTimeInContext()
    {
        // Após reagendamento o Context.EndUtc deve refletir o novo horário de término
        // para que ResolveDurationMinutes calcule corretamente em reagendamentos futuros.
        var provider = Provider();
        var service = Build(new FakeAvailabilityService(available: true), provider);
        var context = new MeetingContext(null, null, null, new DateTime(2026, 8, 10, 18, 0, 0, DateTimeKind.Utc)); // término original
        var meeting = MeetingWithEventAndContext("evt-1", context);

        await service.TryRescheduleAsync(meeting, DesiredLocal, requireCalendarWrite: true);

        // 16:00 SP → 19:00 UTC start; +60 min → 20:00 UTC end
        var expectedEndUtc = new DateTime(2026, 8, 11, 20, 0, 0, DateTimeKind.Utc);
        Assert.Equal(expectedEndUtc, meeting.Context!.EndUtc);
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
    public async Task TryReschedule_WhenUnavailableWithoutAlternative_ShouldReturnNoAvailabilityConflict()
    {
        var service = Build(new FakeAvailabilityService(available: false, alternativeLocal: null), Provider());
        var meeting = MeetingWithEvent("evt-1");

        var outcome = await service.TryRescheduleAsync(meeting, DesiredLocal, requireCalendarWrite: true);

        Assert.Equal(RescheduleOutcomeKind.NoAvailability, outcome.Kind);
        Assert.Equal(UnavailableReason.Conflict, outcome.Reason);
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

    // ---- RF68/RF70/RF71 — motivo da indisponibilidade ----

    [Fact]
    public async Task CheckAvailability_WhenDesiredIsSaturday_ShouldReturnWeekendReason_RF68()
    {
        var service = Build(new FakeAvailabilityService(available: true), Provider());
        var meeting = MeetingWithEvent("evt-1");
        var saturday = new DateTime(2026, 8, 8, 14, 0, 0); // sábado

        var outcome = await service.CheckAvailabilityAsync(meeting, saturday);

        Assert.Equal(RescheduleOutcomeKind.NoAvailability, outcome.Kind);
        Assert.Equal(UnavailableReason.Weekend, outcome.Reason);
    }

    [Fact]
    public async Task CheckAvailability_WhenDesiredIsSunday_ShouldReturnWeekendReason_RF68()
    {
        var service = Build(new FakeAvailabilityService(available: true), Provider());
        var meeting = MeetingWithEvent("evt-1");
        var sunday = new DateTime(2026, 8, 9, 14, 0, 0); // domingo

        var outcome = await service.CheckAvailabilityAsync(meeting, sunday);

        Assert.Equal(RescheduleOutcomeKind.NoAvailability, outcome.Kind);
        Assert.Equal(UnavailableReason.Weekend, outcome.Reason);
    }

    [Fact]
    public async Task CheckAvailability_WhenDesiredIsAfter18h_ShouldReturnOutsideHoursReason_RF71()
    {
        var service = Build(new FakeAvailabilityService(available: true), Provider());
        var meeting = MeetingWithEvent("evt-1");
        var lateNight = new DateTime(2026, 8, 11, 19, 0, 0); // terça 19h

        var outcome = await service.CheckAvailabilityAsync(meeting, lateNight);

        Assert.Equal(RescheduleOutcomeKind.NoAvailability, outcome.Kind);
        Assert.Equal(UnavailableReason.OutsideBusinessHours, outcome.Reason);
    }

    [Fact]
    public async Task CheckAvailability_WhenDurationExceedsEnd_ShouldReturnOutsideHoursReason_RF70()
    {
        // RF70: 17:30 + 60min = 18:30 > 18:00
        var service = Build(new FakeAvailabilityService(available: true), Provider());
        var meeting = MeetingWithEvent("evt-1");
        var late1730 = new DateTime(2026, 8, 11, 17, 30, 0); // terça 17:30

        var outcome = await service.CheckAvailabilityAsync(meeting, late1730);

        Assert.Equal(RescheduleOutcomeKind.NoAvailability, outcome.Kind);
        Assert.Equal(UnavailableReason.OutsideBusinessHours, outcome.Reason);
    }

    private static MeetingReschedulingService Build(FakeAvailabilityService availability, FakeCalendarProvider provider)
    {
        var directory = new FakeImplanterDirectory(new ImplanterInfo("ana-id", "Ana", CalendarId));
        var clock = new FakeClock(new DateTime(2026, 8, 11, 12, 0, 0, DateTimeKind.Utc), SaoPaulo);
        var options = Options.Create(new AgentOptions
        {
            BusinessHourStart = 9,
            BusinessHourEnd = 18,
            DefaultMeetingDurationMinutes = 60
        });

        return new MeetingReschedulingService(availability, provider, directory, clock, options, new BusinessCalendar(options));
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

    private static Meeting MeetingWithEventAndContext(string eventId, MeetingContext context)
        => new("ana-id", "Ana", Client(), "Implantação", new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc), externalCalendarEventId: eventId, context: context);

    private static Meeting MeetingWithoutEvent()
        => new("ana-id", "Ana", Client(), "Implantação", new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc));

    private static Client Client() => new("João", "XPTO", null, "+5511999990001");
}
