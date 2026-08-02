using MeetingAgent.Application.AI;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Tests.AI;

public sealed class RecipientInferenceServiceTests
{
    private readonly RecipientInferenceService _service = new();

    [Fact]
    public void Resolve_WhenClientHasPhone_ShouldPreferWhatsApp()
    {
        var client = new Client("João", "XPTO", "joao@xpto.com", "+5511999990001");

        var resolution = _service.Resolve(client);

        Assert.Equal(MessageChannel.WhatsApp, resolution.Channel);
        Assert.Equal("+5511999990001", resolution.Destination);
        Assert.Equal("João", resolution.ContactName);
    }

    [Fact]
    public void Resolve_WhenClientHasNoPhone_ShouldFallBackToEmail()
    {
        var client = new Client("Maria", "ACME", "maria@acme.com", null);

        var resolution = _service.Resolve(client);

        Assert.Equal(MessageChannel.Email, resolution.Channel);
        Assert.Equal("maria@acme.com", resolution.Destination);
    }
}
