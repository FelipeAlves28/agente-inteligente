using System.Text;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Infrastructure.Messaging.WhatsApp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingAgent.Web.Webhooks;

/// <summary>
/// Recebe as mensagens do cliente pelo webhook do WAHA (RF02, entrada) e encaminha
/// cada resposta ao fluxo de conversa. Valida a assinatura X-Webhook-Hmac (HMAC-SHA512) de
/// cada entrega; sem HmacKey, só o ambiente Development aceita entregas (RG-CANAL.1).
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("webhooks/whatsapp")]
public sealed class WhatsAppWebhookController : ControllerBase
{
    private const string SignatureHeader = "X-Webhook-Hmac";

    private readonly IConversationFlowService _conversationFlowService;
    private readonly IWhatsAppMediaDownloader _mediaDownloader;
    private readonly IWebhookSignatureValidator _signatureValidator;
    private readonly ILogger<WhatsAppWebhookController> _logger;

    public WhatsAppWebhookController(
        IConversationFlowService conversationFlowService,
        IWhatsAppMediaDownloader mediaDownloader,
        IWebhookSignatureValidator signatureValidator,
        ILogger<WhatsAppWebhookController> logger)
    {
        _conversationFlowService = conversationFlowService;
        _mediaDownloader = mediaDownloader;
        _signatureValidator = signatureValidator;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var payload = await reader.ReadToEndAsync(cancellationToken);

        var signature = Request.Headers.TryGetValue(SignatureHeader, out var header) ? header.ToString() : null;
        if (!_signatureValidator.IsValid(payload, signature))
        {
            _logger.LogWarning(
                "Entrega do webhook do WAHA rejeitada: assinatura inválida ou Waha:HmacKey não configurada (HmacKeyConfigured={HmacKeyConfigured}).",
                _signatureValidator.IsSecretConfigured);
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
            var result = message.IsAudio
                ? await ProcessAudioAsync(message, cancellationToken)
                : await _conversationFlowService.ProcessInboundReplyAsync(
                    MessageChannel.WhatsApp, message.From, message.Text ?? string.Empty, cancellationToken);

            if (result is null)
                _logger.LogWarning("Mensagem WhatsApp de {From} sem reunião ativa correspondente.", message.From);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Falha ao processar mensagem WhatsApp de {From}.", message.From);
        }
    }

    // RF51: baixa o áudio e delega ao fluxo. Um download vazio (null) é encaminhado como áudio
    // vazio, que o fluxo trata como falha de transcrição (RF60).
    private async Task<ConversationFlowResult?> ProcessAudioAsync(WahaInboundMessage message, CancellationToken cancellationToken)
    {
        var audio = await _mediaDownloader.DownloadAsync(message.Audio!, cancellationToken)
            ?? new InboundAudio(Array.Empty<byte>(), message.Audio!.MimeType);

        return await _conversationFlowService.ProcessInboundAudioReplyAsync(
            MessageChannel.WhatsApp, message.From, audio, cancellationToken);
    }
}
