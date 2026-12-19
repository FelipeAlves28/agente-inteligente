namespace MeetingAgent.Application.Conversations;

public interface ISlotSuggestionService
{
    IReadOnlyList<DateTime> SuggestNextSlots(DateTime afterUtc, int count);
}
