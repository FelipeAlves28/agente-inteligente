namespace MeetingAgent.Application.Conversations;

public interface IRescheduleRequestParser
{
    RescheduleRequest Parse(string message, DateTime nowLocal);
}
