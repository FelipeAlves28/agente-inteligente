using MeetingAgent.Domain.Clients;

namespace MeetingAgent.Application.AI;

/// <summary>
/// Infere o destinatário e o canal preferencial para falar com o cliente (RF03.1),
/// priorizando WhatsApp quando há telefone e recorrendo a e-mail caso contrário (RF02).
/// </summary>
public interface IRecipientInferenceService
{
    RecipientResolution Resolve(Client client);
}
