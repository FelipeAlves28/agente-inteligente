namespace MeetingAgent.Application.Messaging;

public interface IWebhookSignatureValidator
{
    bool IsSecretConfigured { get; }

    bool IsValid(string payload, string? signature);
}
