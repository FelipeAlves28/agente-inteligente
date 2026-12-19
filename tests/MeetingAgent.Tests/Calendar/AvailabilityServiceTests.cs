using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Calendar.Fakes;
using MeetingAgent.Tests.Common;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Calendar;

public sealed class AvailabilityServiceTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    private const string CalendarId = "ana@x.com";

    // 2026-08-11 é terça-feira; SP é UTC-3 (16:00 local == 19:00 UTC).
    private static readonly DateTime TuesdayLocal16h = new(2026, 8, 11, 16, 0, 0);

    [Fact]
    public async Task IsAvailableAsync_WhenSlotFreeInBusinessHours_ShouldReturnTrue()
    {
        var service = Build();

        Assert.True(await service.IsAvailableAsync(Meeting(), TuesdayLocal16h));
    }

    [Fact]
    public async Task IsAvailableAsync_WhenConflict_ShouldReturnFalse()
    {
        var service = Build(Busy("19:00", "20:00")); // 16:00-17:00 local

        Assert.False(await service.IsAvailableAsync(Meeting(), TuesdayLocal16h));
    }

    [Fact]
    public async Task IsAvailableAsync_WhenOutsideBusinessHours_ShouldReturnFalse()
    {
        var service = Build();

        Assert.False(await service.IsAvailableAsync(Meeting(), new DateTime(2026, 8, 11, 8, 0, 0)));
    }

    [Fact]
    public async Task IsAvailableAsync_WhenWeekend_ShouldReturnFalse()
    {
        var service = Build();

        Assert.False(await service.IsAvailableAsync(Meeting(), new DateTime(2026, 8, 15, 10, 0, 0))); // sábado
    }

    [Fact]
    public async Task IsAvailableAsync_WhenImplanterHasNoCalendar_ShouldReturnFalse()
    {
        var service = Build(implanterCalendarId: null);

        Assert.False(await service.IsAvailableAsync(Meeting(), TuesdayLocal16h));
    }

    [Fact]
    public async Task FindAlternativeAsync_WhenRequestedBusy_ShouldReturnSameDayLaterSlot()
    {
        var service = Build(Busy("19:00", "20:00")); // bloqueia 16:00-17:00 local

        var alternative = await service.FindAlternativeAsync(Meeting(), TuesdayLocal16h);

        Assert.Equal(new DateTime(2026, 8, 11, 17, 0, 0), alternative);
    }

    [Fact]
    public async Task FindAlternativeAsync_WhenDayFull_ShouldReturnNextBusinessDay()
    {
        var service = Build(Busy("12:00", "21:00")); // 09:00-18:00 local ocupado

        var alternative = await service.FindAlternativeAsync(Meeting(), new DateTime(2026, 8, 11, 9, 0, 0));

        Assert.Equal(new DateTime(2026, 8, 12, 9, 0, 0), alternative); // quarta 09:00
    }

    [Fact]
    public async Task FindAlternativeAsync_WhenUsingDefaultStep_ShouldSuggestNextHalfHour()
    {
        var service = Build(Busy("19:00", "19:10")); // bloqueia 16:00-16:10 local

        var alternative = await service.FindAlternativeAsync(Meeting(), TuesdayLocal16h);

        Assert.Equal(new DateTime(2026, 8, 11, 16, 30, 0), alternative);
    }

    [Fact]
    public async Task FindAlternativeAsync_WhenStepIs15Minutes_ShouldSuggestNextQuarterHour()
    {
        var service = Build(stepMinutes: 15, Busy("19:00", "19:10"));

        var alternative = await service.FindAlternativeAsync(Meeting(), TuesdayLocal16h);

        Assert.Equal(new DateTime(2026, 8, 11, 16, 15, 0), alternative);
    }

    [Fact]
    public async Task FindAlternativeAsync_WhenStepIs60Minutes_ShouldSuggestNextFullHour()
    {
        var service = Build(stepMinutes: 60, Busy("19:00", "19:10"));

        var alternative = await service.FindAlternativeAsync(Meeting(), TuesdayLocal16h);

        Assert.Equal(new DateTime(2026, 8, 11, 17, 0, 0), alternative);
    }

    private static AvailabilityService Build(params CalendarEvent[] events)
        => Build(CalendarId, 30, events);

    private static AvailabilityService Build(int stepMinutes, params CalendarEvent[] events)
        => Build(CalendarId, stepMinutes, events);

    private static AvailabilityService Build(string? implanterCalendarId, params CalendarEvent[] events)
        => Build(implanterCalendarId, 30, events);

    private static AvailabilityService Build(string? implanterCalendarId, int stepMinutes, params CalendarEvent[] events)
    {
        var byCalendar = new Dictionary<string, IReadOnlyList<CalendarEvent>>
        {
            [CalendarId] = events
        };

        var provider = new FakeCalendarProvider(byCalendar);
        var directory = new FakeImplanterDirectory(new ImplanterInfo("ana-id", "Ana", implanterCalendarId));
        var clock = new FakeClock(new DateTime(2026, 8, 11, 12, 0, 0, DateTimeKind.Utc), SaoPaulo);
        var options = Options.Create(new AgentOptions
        {
            BusinessHourStart = 9,
            BusinessHourEnd = 18,
            DefaultMeetingDurationMinutes = 60,
            AlternativeSearchStepMinutes = stepMinutes
        });

        return new AvailabilityService(directory, provider, clock, options, new BusinessCalendar(options));
    }

    private static Meeting Meeting()
        => new("ana-id", "Ana", new Client("João", "XPTO", null, "+5511999990001"), "Implantação",
            new DateTime(2026, 8, 11, 19, 0, 0, DateTimeKind.Utc), externalCalendarEventId: "self");

    private static CalendarEvent Busy(string startLocalTime, string endLocalTime)
    {
        var start = new DateTimeOffset(DateTime.Parse($"2026-08-11T{startLocalTime}:00Z")).UtcDateTime;
        var end = new DateTimeOffset(DateTime.Parse($"2026-08-11T{endLocalTime}:00Z")).UtcDateTime;
        return new CalendarEvent("busy", "Ocupado", null, start, null, Array.Empty<CalendarAttendee>(), null, end);
    }
}
