using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Tests.Common;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Conversations;

public sealed class SlotSuggestionServiceTests
{
    private static readonly IOptions<AgentOptions> DefaultOptions =
        Options.Create(new AgentOptions { MorningSlotHour = 10, AfternoonSlotHour = 15 });

    private readonly SlotSuggestionService _service =
        new(DefaultOptions, new FakeClock(DateTime.UtcNow), new BusinessCalendar(DefaultOptions));

    [Fact]
    public void SuggestNextSlots_ShouldReturnRequestedCount()
    {
        var after = new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc);

        var slots = _service.SuggestNextSlots(after, 3);

        Assert.Equal(3, slots.Count);
    }

    [Fact]
    public void SuggestNextSlots_ShouldReturnFutureSlots()
    {
        var after = new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc);

        var slots = _service.SuggestNextSlots(after, 3);

        Assert.All(slots, slot => Assert.True(slot > after));
    }

    [Fact]
    public void SuggestNextSlots_ShouldReturnMorningAndAfternoonPerDay_RF07()
    {
        var after = new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc);

        var slots = _service.SuggestNextSlots(after, 3);

        Assert.Equal(new DateTime(2026, 8, 4, 10, 0, 0, DateTimeKind.Utc), slots[0]);
        Assert.Equal(new DateTime(2026, 8, 4, 15, 0, 0, DateTimeKind.Utc), slots[1]);
        Assert.Equal(new DateTime(2026, 8, 5, 10, 0, 0, DateTimeKind.Utc), slots[2]);
    }

    [Fact]
    public void SuggestNextSlots_ShouldSkipWeekends()
    {
        var friday = new DateTime(2026, 8, 7, 14, 0, 0, DateTimeKind.Utc);

        var slots = _service.SuggestNextSlots(friday, 2);

        Assert.All(slots, slot => Assert.NotEqual(DayOfWeek.Saturday, slot.DayOfWeek));
        Assert.All(slots, slot => Assert.NotEqual(DayOfWeek.Sunday, slot.DayOfWeek));
        Assert.Equal(DayOfWeek.Monday, slots[0].DayOfWeek);
    }

    [Fact]
    public void SuggestNextSlots_WhenCountIsZero_ShouldReturnEmpty()
    {
        var slots = _service.SuggestNextSlots(DateTime.UtcNow, 0);

        Assert.Empty(slots);
    }

    [Fact]
    public void SuggestNextSlots_ShouldUseLocalHour_RF40()
    {
        var saoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var opts = Options.Create(new AgentOptions { MorningSlotHour = 10, AfternoonSlotHour = 15 });
        var service = new SlotSuggestionService(
            opts,
            new FakeClock(new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc), saoPaulo),
            new BusinessCalendar(opts));

        var slots = service.SuggestNextSlots(new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc), 1);

        Assert.Equal(13, slots[0].Hour);
        Assert.Equal(DateTimeKind.Utc, slots[0].Kind);
    }
}
