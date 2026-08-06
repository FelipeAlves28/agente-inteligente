using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Tests.Common;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Conversations;

public sealed class SlotSuggestionServiceTests
{
    private readonly SlotSuggestionService _service =
        new(Options.Create(new AgentOptions { BusinessHourStart = 9 }), new FakeClock(DateTime.UtcNow));

    [Fact]
    public void SuggestNextSlots_ShouldReturnRequestedCount()
    {
        var after = new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc); // segunda

        var slots = _service.SuggestNextSlots(after, 3);

        Assert.Equal(3, slots.Count);
    }

    [Fact]
    public void SuggestNextSlots_ShouldReturnFutureSlotsAtBusinessHour()
    {
        var after = new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc);

        var slots = _service.SuggestNextSlots(after, 3);

        Assert.All(slots, slot => Assert.True(slot > after));
        Assert.All(slots, slot => Assert.Equal(9, slot.Hour));
    }

    [Fact]
    public void SuggestNextSlots_ShouldSkipWeekends()
    {
        var friday = new DateTime(2026, 8, 7, 14, 0, 0, DateTimeKind.Utc); // sexta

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
    public void SuggestNextSlots_ShouldUseLocalBusinessHour_RF40()
    {
        // America/Sao_Paulo é UTC-3 (sem horário de verão desde 2019): 09:00 local == 12:00 UTC.
        var saoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var service = new SlotSuggestionService(
            Options.Create(new AgentOptions { BusinessHourStart = 9 }),
            new FakeClock(new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc), saoPaulo));

        var slots = service.SuggestNextSlots(new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc), 1);

        Assert.Equal(12, slots[0].Hour); // 09:00 local => 12:00 UTC
        Assert.Equal(DateTimeKind.Utc, slots[0].Kind);
    }
}
