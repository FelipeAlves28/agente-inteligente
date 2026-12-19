namespace MeetingAgent.Application.Messaging;

public sealed record MessageDeliveryResult(
    bool IsDelivered,
    string? ProviderMessageId = null,
    string? Error = null)
{
    public static MessageDeliveryResult Delivered(string? providerMessageId = null)
        => new(true, providerMessageId);

    public static MessageDeliveryResult Failed(string error)
        => new(false, Error: error);
}
