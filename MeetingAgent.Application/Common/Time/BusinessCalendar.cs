using MeetingAgent.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Common.Time;

public sealed class BusinessCalendar : IBusinessCalendar
{
    private readonly int _start;
    private readonly int _end;

    public BusinessCalendar(IOptions<AgentOptions> options)
    {
        _start = options.Value.BusinessHourStart;
        _end = options.Value.BusinessHourEnd;
    }

    public bool IsBusinessDay(DateOnly date)
        => date.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday;

    public bool IsWithinBusinessHours(DateTime startLocal, int durationMinutes)
    {
        if (!IsBusinessDay(DateOnly.FromDateTime(startLocal)))
            return false;

        var businessStart = startLocal.Date.AddHours(_start);
        var businessEnd = startLocal.Date.AddHours(_end);
        var endLocal = startLocal.AddMinutes(durationMinutes);

        return startLocal >= businessStart && endLocal <= businessEnd;
    }

    public DateOnly NextBusinessDay(DateOnly reference)
    {
        var day = reference.AddDays(1);
        while (!IsBusinessDay(day))
            day = day.AddDays(1);
        return day;
    }
}
