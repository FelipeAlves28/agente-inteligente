using MeetingAgent.Application.AI;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Calendar;

internal static class CalendarContextMapper
{
    public static MeetingContext? BuildContext(MeetingContextExtraction extraction, DateTime? endUtc)
    {
        var context = new MeetingContext(
            extraction.RepresentativeName,
            extraction.Observations,
            extraction.AdditionalNotes,
            endUtc);

        return context.IsEmpty ? null : context;
    }
}
