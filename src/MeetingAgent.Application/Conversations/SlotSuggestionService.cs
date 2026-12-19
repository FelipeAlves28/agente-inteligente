using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Conversations;

public sealed class SlotSuggestionService : ISlotSuggestionService
{
    private readonly int _morningHour;
    private readonly int _afternoonHour;
    private readonly IClock _clock;
    private readonly IBusinessCalendar _businessCalendar;

    public SlotSuggestionService(IOptions<AgentOptions> options, IClock clock, IBusinessCalendar businessCalendar)
    {
        _morningHour = options.Value.MorningSlotHour;
        _afternoonHour = options.Value.AfternoonSlotHour;
        _clock = clock;
        _businessCalendar = businessCalendar;
    }

    public IReadOnlyList<DateTime> SuggestNextSlots(DateTime afterUtc, int count)
    {
        if (count <= 0)
            return Array.Empty<DateTime>();

        var slots = new List<DateTime>(count);
        var cursor = _clock.ToLocal(afterUtc).Date;
        var periodHours = new[] { _morningHour, _afternoonHour };

        while (slots.Count < count)
        {
            cursor = cursor.AddDays(1);

            if (!_businessCalendar.IsBusinessDay(DateOnly.FromDateTime(cursor)))
                continue;

            foreach (var hour in periodHours)
            {
                if (slots.Count >= count)
                    break;

                var localSlot = new DateTime(cursor.Year, cursor.Month, cursor.Day, hour, 0, 0, DateTimeKind.Unspecified);
                slots.Add(_clock.ToUtc(localSlot));
            }
        }

        return slots;
    }
}
