using MeetingAgent.Application.AI;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Calendar;

/// <summary>
/// Converte a extração da descrição (RF27/RF38) no contexto de domínio da reunião,
/// compartilhado entre a sincronização (RF01) e a atualização pontual (RF37).
/// </summary>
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
