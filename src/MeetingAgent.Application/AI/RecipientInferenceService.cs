using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.AI;

/// <summary>
/// Regra padrão de escolha de destinatário (RF03.1): prioriza WhatsApp quando
/// há telefone e recorre ao e-mail em seguida (RF02).
/// </summary>
public sealed class RecipientInferenceService : IRecipientInferenceService
{
    public RecipientResolution Resolve(Client client)
    {
        if (client is null)
            throw new ArgumentNullException(nameof(client));

        if (client.HasPhone)
            return new RecipientResolution(MessageChannel.WhatsApp, client.PhoneNumber, client.ContactName);

        return new RecipientResolution(MessageChannel.Email, client.Email, client.ContactName);
    }
}
