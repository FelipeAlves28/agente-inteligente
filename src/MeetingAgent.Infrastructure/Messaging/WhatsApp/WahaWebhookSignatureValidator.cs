using System.Security.Cryptography;
using System.Text;
using MeetingAgent.Application.Messaging;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Valida o header X-Webhook-Hmac do WAHA (HMAC-SHA512 em hexadecimal minúsculo). Sem
/// <see cref="WahaOptions.HmacKey"/> não há como autenticar o WAHA: só aceita a entrega
/// quando <c>allowUnsignedDeliveries</c> está ligado (ambiente Development, RG-CANAL.1).
/// </summary>
public sealed class WahaWebhookSignatureValidator : IWebhookSignatureValidator
{
    private readonly string? _hmacKey;
    private readonly bool _allowUnsignedDeliveries;

    public WahaWebhookSignatureValidator(IOptions<WahaOptions> options, bool allowUnsignedDeliveries)
    {
        _hmacKey = options.Value.HmacKey;
        _allowUnsignedDeliveries = allowUnsignedDeliveries;
    }

    public bool IsSecretConfigured => !string.IsNullOrWhiteSpace(_hmacKey);

    public bool IsValid(string payload, string? signature)
    {
        if (!IsSecretConfigured)
            return _allowUnsignedDeliveries;

        if (signature is null)
            return false;

        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(_hmacKey!));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(signature),
            Encoding.UTF8.GetBytes(expected));
    }
}
