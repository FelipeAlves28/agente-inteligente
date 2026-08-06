using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Conversations;

public enum RescheduleOutcomeKind
{
    /// <summary>Horário validado, evento atualizado no Calendar e reunião reagendada (RF43/RF47).</summary>
    Confirmed,

    /// <summary>Horário indisponível; há uma alternativa a oferecer (RF44).</summary>
    AlternativeAvailable,

    /// <summary>Horário indisponível e sem alternativa dentro da janela de busca.</summary>
    NoAvailability,

    /// <summary>Não foi possível gravar o reagendamento no Calendar; não confirmar ao cliente (RF47/RG-REAG.4).</summary>
    CalendarFailed
}

public sealed record RescheduleOutcome(RescheduleOutcomeKind Kind, DateTime? WhenLocal);

/// <summary>
/// Orquestra a confirmação de um horário de reagendamento: valida a disponibilidade (RF42/RF50),
/// atualiza o evento no Google Calendar (RF43) e só então reagenda a reunião (RF47). Busca
/// alternativa quando o horário está ocupado (RF44).
/// </summary>
public interface IMeetingReschedulingService
{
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
