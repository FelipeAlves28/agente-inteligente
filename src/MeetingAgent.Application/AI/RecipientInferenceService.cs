using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.AI;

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
