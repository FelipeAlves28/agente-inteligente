namespace MeetingAgent.Domain.Conversations;

public enum IntentType
{
    Confirm = 0,
    Reschedule = 1,
    Cancel = 2,
    Question = 3,
    DelayNotice = 4,
    NotUnderstood = 5,

    Greeting = 6
}
