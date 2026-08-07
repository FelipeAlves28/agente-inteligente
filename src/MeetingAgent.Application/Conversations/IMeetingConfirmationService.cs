using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Conversations;

public enum ConfirmationOutcomeKind
{
    /// <summary>Confirmação registrada com sucesso (RF64).</summary>
    Confirmed,

    /// <summary>Falha ao registrar a confirmação no Calendar; não confirmar ao cliente (RF65).</summary>
    CalendarFailed
}

public sealed record ConfirmationOutcome(ConfirmationOutcomeKind Kind);

/// <summary>
/// Orquestra a confirmação da reunião: executa o RSVP (accepted) no Google Calendar (RF64)
/// e só então confirma a reunião. Sem Calendar configurado, confirma localmente (RG-STATUS.2/RNF07).
/// </summary>
public interface IMeetingConfirmationService
{
    Task<ConfirmationOutcome> TryConfirmAsync(Meeting meeting, CancellationToken cancellationToken = default);
}
