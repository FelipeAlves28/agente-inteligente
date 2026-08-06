using System.Security.Cryptography;
using System.Text;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Infrastructure.Messaging.WhatsApp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Web.Webhooks;

/// <summary>
/// Recebe as mensagens do cliente pelo webhook do WAHA (RF02, entrada) e encaminha
/// cada resposta ao fluxo de conversa. Quando a HmacKey está configurada, valida a
/// assinatura X-Webhook-Hmac (HMAC-SHA512) de cada entrega.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("webhooks/whatsapp")]
public sealed class WhatsAppWebhookController : ControllerBase
{
    private const string SignatureHeader = "X-Webhook-Hmac";

    private readonly IConversationFlowService _conversationFlowService;
    private readonly WahaOptions _options;
    private readonly ILogger<WhatsAppWebhookController> _logger;

    public WhatsAppWebhookController(
        IConversationFlowService conversationFlowService,
        IOptions<WahaOptions> options,
        ILogger<WhatsAppWebhookController> logger)
    {
        _conversationFlowService = conversationFlowService;
        _options = options.Value;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var payload = await reader.ReadToEndAsync(cancellationToken);

        if (!IsSignatureValid(payload))
        {
            _logger.LogWarning("Assinatura do webhook do WAHA inválida; entrega descartada.");
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        foreach (var message in WahaInboundParser.Parse(payload))
            await ProcessSafelyAsync(message, cancellationToken);

        // O WAHA reentrega em não-2xx; respondemos 200 mesmo sem reunião correspondente
        // para evitar reprocessamento.
        return Ok();
    }

    private async Task ProcessSafelyAsync(WahaInboundMessage message, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _conversationFlowService.ProcessInboundReplyAsync(
                MessageChannel.WhatsApp, message.From, message.Text, cancellationToken);

            if (result is null)
                _logger.LogWarning("Mensagem WhatsApp de {From} sem reunião ativa correspondente.", message.From);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Falha ao processar mensagem WhatsApp de {From}.", message.From);
        }
    }

    private bool IsSignatureValid(string payload)
    {
        // Sem segredo configurado, não há como validar; mantém o modo demo funcionando.
        if (string.IsNullOrWhiteSpace(_options.HmacKey))
            return true;

        if (!Request.Headers.TryGetValue(SignatureHeader, out var header))
            return false;

        var expected = ComputeSignature(payload, _options.HmacKey);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(header.ToString()),
            Encoding.UTF8.GetBytes(expected));
    }

    private static string ComputeSignature(string payload, string hmacKey)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(hmacKey));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
