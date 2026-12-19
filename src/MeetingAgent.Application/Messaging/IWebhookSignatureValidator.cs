namespace MeetingAgent.Application.Messaging;

/// <summary>
/// Autentica as entregas recebidas pelo webhook do canal de entrada (RNF08, RG-CANAL.1).
/// </summary>
public interface IWebhookSignatureValidator
{
    /// <summary>Indica se há segredo configurado para assinar as entregas.</summary>
    bool IsSecretConfigured { get; }

    /// <summary>Valida a assinatura recebida contra o corpo bruto da entrega.</summary>
    bool IsValid(string payload, string? signature);
}
