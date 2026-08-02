using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Conversations;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Conversations;

public sealed class SlotSuggestionServiceTests
{
    private readonly SlotSuggestionService _service =
        new(Options.Create(new AgentOptions { BusinessHourStart = 9 }));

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
}
