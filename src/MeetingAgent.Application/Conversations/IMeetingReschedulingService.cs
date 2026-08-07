using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Conversations;

public enum RescheduleOutcomeKind
{
    /// <summary>Horário validado, evento atualizado no Calendar e reunião reagendada (RF43/RF47).</summary>
    Confirmed,

    /// <summary>O horário solicitado está disponível; aguarda a confirmação do cliente antes de gravar (RF50).</summary>
    RequestedAvailable,

    /// <summary>Horário indisponível; há uma alternativa a oferecer (RF44).</summary>
    AlternativeAvailable,

    /// <summary>Horário indisponível e sem alternativa dentro da janela de busca.</summary>
    NoAvailability,

    /// <summary>Não foi possível gravar o reagendamento no Calendar; não confirmar ao cliente (RF47/RG-REAG.4).</summary>
    CalendarFailed
}

/// <summary>
/// Motivo pelo qual um horário solicitado está indisponível (RG-EXP.4/RF68/RF71).
/// Permite ao ConversationFlowService distinguir a resposta adequada antes de escalar.
/// </summary>
public enum UnavailableReason
{
    /// <summary>Motivo não classificado (conflito de agenda ou resposta pré-validada).</summary>
    None,

    /// <summary>Data cai em sábado ou domingo (RF68/RF69).</summary>
    Weekend,

    /// <summary>Horário ou duração ultrapassa o expediente de 09:00–18:00 (RF71/RF70).</summary>
    OutsideBusinessHours,

    /// <summary>Data e horário são válidos, mas há conflito na agenda do implantador (RF44).</summary>
    Conflict
}

public sealed record RescheduleOutcome(
    RescheduleOutcomeKind Kind,
    DateTime? WhenLocal,
    UnavailableReason Reason = UnavailableReason.None);

/// <summary>
/// Orquestra a confirmação de um horário de reagendamento: valida a disponibilidade (RF42/RF50),
/// atualiza o evento no Google Calendar (RF43) e só então reagenda a reunião (RF47). Busca
/// alternativa quando o horário está ocupado (RF44).
/// </summary>
public interface IMeetingReschedulingService
{
    /// <summary>
    /// Consulta a disponibilidade do horário solicitado (RF42/RF50) sem gravar no Calendar nem
    /// reagendar. Retorna <see cref="RescheduleOutcomeKind.RequestedAvailable"/> quando o próprio
    /// horário está livre, <see cref="RescheduleOutcomeKind.AlternativeAvailable"/> quando há uma
    /// alternativa próxima (RF44) ou <see cref="RescheduleOutcomeKind.NoAvailability"/> quando não há.
    /// O campo <see cref="RescheduleOutcome.Reason"/> classifica o motivo da indisponibilidade
    /// (<see cref="UnavailableReason.Weekend"/>, <see cref="UnavailableReason.OutsideBusinessHours"/>
    /// ou <see cref="UnavailableReason.Conflict"/>) para que o chamador escolha a resposta adequada
    /// (RG-EXP.4/RF68/RF71).
    /// </summary>
    Task<RescheduleOutcome> CheckAvailabilityAsync(
        Meeting meeting,
        DateTime desiredStartLocal,
        CancellationToken cancellationToken = default);

    /// <param name="requireCalendarWrite">
    /// Quando verdadeiro (Fluxo B), exige gravação no Calendar — sem evento vinculado ou falha de
    /// gravação resulta em <see cref="RescheduleOutcomeKind.CalendarFailed"/> (não confirma). Quando
    /// falso (Fluxo A) e não há evento vinculado, confirma localmente (RG-REAG.4).
    /// </param>
    Task<RescheduleOutcome> TryRescheduleAsync(
        Meeting meeting,
        DateTime desiredStartLocal,
        bool requireCalendarWrite,
        CancellationToken cancellationToken = default);
}
