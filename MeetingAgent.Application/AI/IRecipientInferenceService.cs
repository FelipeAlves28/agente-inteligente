using MeetingAgent.Domain.Clients;

namespace MeetingAgent.Application.AI;

public interface IRecipientInferenceService
{
    RecipientResolution Resolve(Client client);
}
