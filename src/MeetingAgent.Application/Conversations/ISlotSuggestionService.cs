namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Sugere os próximos horários disponíveis para reagendamento (RF07).
/// </summary>
public interface ISlotSuggestionService
{
    IReadOnlyList<DateTime> SuggestNextSlots(DateTime afterUtc, int count);
}
