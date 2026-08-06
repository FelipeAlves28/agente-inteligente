using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Sugere horários em dias úteis, sempre no início do horário comercial em horário
/// local da operação (RF07/RF40). Os horários retornados são convertidos para UTC
/// (persistência); a conversão para exibição ocorre ao gerar a mensagem.
/// </summary>
public sealed class SlotSuggestionService : ISlotSuggestionService
{
    private readonly int _businessHourStart;
    private readonly IClock _clock;

    public SlotSuggestionService(IOptions<AgentOptions> options, IClock clock)
    {
        _businessHourStart = options.Value.BusinessHourStart;
        _clock = clock;
    }

    public IReadOnlyList<DateTime> SuggestNextSlots(DateTime afterUtc, int count)
    {
        if (count <= 0)
            return Array.Empty<DateTime>();

        var slots = new List<DateTime>(count);
        var cursor = _clock.ToLocal(afterUtc).Date;

        while (slots.Count < count)
        {
            cursor = cursor.AddDays(1);

            if (cursor.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            var localSlot = new DateTime(cursor.Year, cursor.Month, cursor.Day, _businessHourStart, 0, 0, DateTimeKind.Unspecified);
            slots.Add(_clock.ToUtc(localSlot));
        }

        return slots;
    }
}
