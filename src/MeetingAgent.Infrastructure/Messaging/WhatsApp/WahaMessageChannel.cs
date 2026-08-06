using System.Net.Http.Json;
using System.Text.Json;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Envia mensagens de texto pelo WAHA (WhatsApp HTTP API) (RF02). Resolve o chatId
/// pelo número (check-exists) e então chama sendText.
/// </summary>
public sealed class WahaMessageChannel : IMessageChannel
{
    private const string DirectChatSuffix = "@c.us";

    private readonly HttpClient _httpClient;
    private readonly WahaOptions _options;
    private readonly ILogger<WahaMessageChannel> _logger;

    public WahaMessageChannel(
        HttpClient httpClient,
        IOptions<WahaOptions> options,
        ILogger<WahaMessageChannel> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public MessageChannel Channel => MessageChannel.WhatsApp;

    public async Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        var phone = NormalizeDigits(message.Destination);
        if (string.IsNullOrEmpty(phone))
            return MessageDeliveryResult.Failed("Telefone do destinatário ausente.");

        try
        {
            var chatId = await ResolveChatIdAsync(phone, cancellationToken);
            if (chatId is null)
                return MessageDeliveryResult.Failed($"Número {phone} não está no WhatsApp.");

            return await SendTextAsync(chatId, message.Content, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Erro ao enviar WhatsApp (WAHA) para {Destination}.", message.Destination);
            return MessageDeliveryResult.Failed(exception.Message);
        }
    }

    private async Task<string?> ResolveChatIdAsync(string phone, CancellationToken cancellationToken)
    {
        if (!_options.ResolveChatId)
            return phone + DirectChatSuffix;

        var requestUri = $"{BaseUrl}/api/contacts/check-exists?phone={phone}&session={Uri.EscapeDataString(_options.Session)}";

        using var request = BuildRequest(HttpMethod.Get, requestUri);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Falha ao verificar número {Phone} no WAHA: {Status} {Body}",
                phone, (int)response.StatusCode, body);
            return null;
        }

        return ExtractExistingChatId(body);
    }

    private async Task<MessageDeliveryResult> SendTextAsync(string chatId, string text, CancellationToken cancellationToken)
    {
        var requestUri = $"{BaseUrl}/api/sendText";

        var payload = new
        {
            session = _options.Session,
            chatId,
            text
        };

        using var request = BuildRequest(HttpMethod.Post, requestUri);
        request.Content = JsonContent.Create(payload);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Falha ao enviar WhatsApp (WAHA) para {ChatId}: {Status} {Body}",
                chatId, (int)response.StatusCode, body);
            return MessageDeliveryResult.Failed($"WAHA respondeu {(int)response.StatusCode}.");
        }

        return MessageDeliveryResult.Delivered(ExtractMessageId(body));
    }

    private HttpRequestMessage BuildRequest(HttpMethod method, string requestUri)
    {
        var request = new HttpRequestMessage(method, requestUri);
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            request.Headers.Add("X-Api-Key", _options.ApiKey);

        return request;
    }

    private string BaseUrl => _options.BaseUrl!.TrimEnd('/');

    private static string? ExtractExistingChatId(string responseBody)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);
            var root = document.RootElement;

            if (!root.TryGetProperty("numberExists", out var exists) || !exists.GetBoolean())
                return null;

            return root.TryGetProperty("chatId", out var chatId) ? chatId.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ExtractMessageId(string responseBody)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);

            if (!document.RootElement.TryGetProperty("id", out var id))
                return null;

            // O WAHA retorna o id ora como objeto ({ "_serialized": "..." }), ora como string.
            if (id.ValueKind == JsonValueKind.Object)
                return id.TryGetProperty("_serialized", out var serialized) ? serialized.GetString() : null;

            return id.ValueKind == JsonValueKind.String ? id.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string NormalizeDigits(string? value)
        => value is null ? string.Empty : new string(value.Where(char.IsDigit).ToArray());
}
