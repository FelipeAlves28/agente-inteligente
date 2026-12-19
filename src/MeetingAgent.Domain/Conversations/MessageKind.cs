namespace MeetingAgent.Domain.Conversations;

public enum MessageKind
{
    ClientReply = 0,

    AgentReply = 1,

    AutomaticConfirmation = 2,

    ManualConfirmation = 3,

    Reminder = 4,

    Reschedule = 5,

    ClientAudio = 6
}
