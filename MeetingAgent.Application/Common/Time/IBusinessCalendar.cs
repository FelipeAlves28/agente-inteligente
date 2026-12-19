namespace MeetingAgent.Application.Common.Time;

public interface IBusinessCalendar
{
    bool IsBusinessDay(DateOnly date);

    bool IsWithinBusinessHours(DateTime startLocal, int durationMinutes);

    DateOnly NextBusinessDay(DateOnly reference);
}
