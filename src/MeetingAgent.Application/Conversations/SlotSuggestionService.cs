using MeetingAgent.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Sugere horários em dias úteis, sempre no início do horário comercial (RF07).
/// </summary>
public sealed class SlotSuggestionService : ISlotSuggestionService
{
    private readonly int _businessHourStart;

    public SlotSuggestionService(IOptions<AgentOptions> options)
    {
        _businessHourStart = options.Value.BusinessHourStart;
    }

    public IReadOnlyList<DateTime> SuggestNextSlots(DateTime afterUtc, int count)
    {
        if (count <= 0)
            return Array.Empty<DateTime>();

        var slots = new List<DateTime>(count);
        var cursor = afterUtc.Date;

        while (slots.Count < count)
        {
            cursor = cursor.AddDays(1);

            if (cursor.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            slots.Add(new DateTime(cursor.Year, cursor.Month, cursor.Day, _businessHourStart, 0, 0, DateTimeKind.Utc));
        }

        return slots;
    }
}
