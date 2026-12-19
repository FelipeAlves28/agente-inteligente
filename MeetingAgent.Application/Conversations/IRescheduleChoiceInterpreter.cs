namespace MeetingAgent.Application.Conversations;

public interface IRescheduleChoiceInterpreter
{
    DateTime? Interpret(string clientMessage, IReadOnlyList<DateTime> proposedSlots);
}
