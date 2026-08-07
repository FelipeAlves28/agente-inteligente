using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Sugere horários em dias úteis a partir da data de referência, cobrindo os períodos da
/// manhã e da tarde de cada dia (RF07/RF40): a sequência é [D+1 manhã, D+1 tarde, D+2 manhã,
/// D+2 tarde, ...]. Tomando os três primeiros, obtém-se D+1 manhã, D+1 tarde e D+2 manhã; a
/// filtragem por disponibilidade e o avanço entre rodadas ficam a cargo do chamador. Os
/// horários são convertidos para UTC (persistência); a exibição converte para o horário local.
/// </summary>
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
