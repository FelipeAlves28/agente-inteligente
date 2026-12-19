namespace MeetingAgent.Domain.Auditing;

public static class AuditActions
{
    public const string LoginSucceeded = "login.succeeded";
    public const string LoginFailed = "login.failed";
    public const string Logout = "logout";
    public const string AccessDenied = "access.denied";
    public const string CalendarSync = "calendar.sync";
    public const string SchedulerRun = "scheduler.run";
    public const string ConfirmationSentManually = "confirmation.sent.manual";
    public const string ReminderSentManually = "reminder.sent.manual";
    public const string ConversationConfirmed = "conversation.confirmed";
    public const string ConversationConfirmationFailed = "conversation.confirmation.failed";
    public const string ConversationRescheduleRequested = "conversation.reschedule.requested";
    public const string ConversationRescheduled = "conversation.rescheduled";
    public const string ConversationCancelled = "conversation.cancelled";
    public const string ConversationEscalated = "conversation.escalated";
    public const string ConversationReplied = "conversation.replied";
    public const string UserCreated = "user.created";
    public const string UserUpdated = "user.updated";
    public const string UserActivated = "user.activated";
    public const string UserDeactivated = "user.deactivated";
    public const string UserDeleted = "user.deleted";
}
