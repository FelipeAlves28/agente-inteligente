namespace MeetingAgent.Application.Calendar;

public sealed record CalendarSyncResult(int Created, int Updated, int Skipped, int Failed = 0);
