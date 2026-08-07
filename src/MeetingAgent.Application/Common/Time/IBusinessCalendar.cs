namespace MeetingAgent.Application.Common.Time;

/// <summary>
/// Calendário de negócio: define dias úteis e horário comercial da operação (RF67/RG-EXP).
/// Ponto único para as regras de "dia útil", "dentro do expediente" e "próximo dia útil" —
/// centraliza a lógica que estava duplicada em AvailabilityService e SlotSuggestionService.
/// A extensão futura para feriados (RF74/RG-EXP.3) deve acontecer somente aqui.
/// </summary>
public interface IBusinessCalendar
{
    /// <summary>Retorna <c>true</c> para segunda a sexta; sábado e domingo são falsos (RF67).</summary>
    bool IsBusinessDay(DateOnly date);

    /// <summary>
    /// Verifica se um horário local é válido para uma reunião: dia útil, início ≥ 09:00 e
    /// fim da reunião (início + duração) ≤ 18:00 (RF67/RF70/RG-EXP.1).
    /// </summary>
    bool IsWithinBusinessHours(DateTime startLocal, int durationMinutes);

    /// <summary>
    /// Primeiro dia útil <strong>após</strong> a data de referência, saltando sábado e domingo.
    /// Sexta-feira → segunda-feira seguinte (RF72/RF73/RF74/RG-EXP.2).
    /// </summary>
    DateOnly NextBusinessDay(DateOnly reference);
}
