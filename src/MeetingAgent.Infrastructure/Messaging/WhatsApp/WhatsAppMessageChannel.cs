using System.Net.Http.Json;
using System.Text.Json;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Envia mensagens de texto pela WhatsApp Cloud API da Meta (RF02).
/// </summary>
public sealed class WhatsAppMessageChannel : IMessageChannel
{
    private readonly HttpClient _httpClient;
    private readonly WhatsAppOptions _options;
    private readonly ILogger<WhatsAppMessageChannel> _logger;

    public WhatsAppMessageChannel(
        HttpClient httpClient,
        IOptions<WhatsAppOptions> options,
        ILogger<WhatsAppMessageChannel> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public MessageChannel Channel => MessageChannel.WhatsApp;

    public async Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        var requestUri = $"{_options.BaseUrl.TrimEnd('/')}/{_options.ApiVersion}/{_options.PhoneNumberId}/messages";

        var payload = new
        {
            messaging_product = "whatsapp",
            to = message.Destination,
            type = "text",
            text = new { body = message.Content }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new("Bearer", _options.AccessToken);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Falha ao enviar WhatsApp para {Destination}: {Status} {Body}",
                    message.Destination, (int)response.StatusCode, body);
                return MessageDeliveryResult.Failed($"WhatsApp respondeu {(int)response.StatusCode}.");
            }

            return MessageDeliveryResult.Delivered(ExtractMessageId(body));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Erro ao enviar WhatsApp para {Destination}.", message.Destination);
            return MessageDeliveryResult.Failed(exception.Message);
        }
    }

    private static string? ExtractMessageId(string responseBody)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);
            if (document.RootElement.TryGetProperty("messages", out var messages)
                && messages.ValueKind == JsonValueKind.Array
                && messages.GetArrayLength() > 0
                && messages[0].TryGetProperty("id", out var id))
            {
                return id.GetString();
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }
}
