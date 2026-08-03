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
/// Recebe as mensagens do cliente pela WhatsApp Cloud API (RF02, entrada). Faz o
/// handshake de verificação exigido pela Meta e encaminha cada resposta ao fluxo de conversa.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("webhooks/whatsapp")]
public sealed class WhatsAppWebhookController : ControllerBase
{
    private readonly IConversationFlowService _conversationFlowService;
    private readonly WhatsAppOptions _options;
    private readonly ILogger<WhatsAppWebhookController> _logger;

    public WhatsAppWebhookController(
        IConversationFlowService conversationFlowService,
        IOptions<WhatsAppOptions> options,
        ILogger<WhatsAppWebhookController> logger)
    {
        _conversationFlowService = conversationFlowService;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Handshake de verificação do webhook: a Meta chama com hub.mode/hub.verify_token
    /// e espera hub.challenge de volta em texto puro quando o token confere.
    /// </summary>
    [HttpGet]
    public IActionResult Verify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        if (mode == "subscribe"
            && !string.IsNullOrWhiteSpace(_options.VerifyToken)
            && verifyToken == _options.VerifyToken)
        {
            return Content(challenge ?? string.Empty, "text/plain");
        }

        _logger.LogWarning("Verificação do webhook do WhatsApp rejeitada (mode={Mode}).", mode);
        return StatusCode(StatusCodes.Status403Forbidden);
    }

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var payload = await reader.ReadToEndAsync(cancellationToken);

        if (!IsSignatureValid(payload))
        {
            _logger.LogWarning("Assinatura do webhook do WhatsApp inválida; entrega descartada.");
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        foreach (var message in WhatsAppInboundParser.Parse(payload))
            await ProcessSafelyAsync(message, cancellationToken);

        // A Meta reenvia entregas que não respondem 2xx; respondemos 200 mesmo sem
        // reunião correspondente para evitar processamento duplicado.
        return Ok();
    }

    private async Task ProcessSafelyAsync(WhatsAppInboundMessage message, CancellationToken cancellationToken)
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
        if (string.IsNullOrWhiteSpace(_options.AppSecret))
            return true;

        if (!Request.Headers.TryGetValue("X-Hub-Signature-256", out var header))
            return false;

        var expected = "sha256=" + ComputeSignature(payload, _options.AppSecret);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(header.ToString()),
            Encoding.UTF8.GetBytes(expected));
    }

    private static string ComputeSignature(string payload, string appSecret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(appSecret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
