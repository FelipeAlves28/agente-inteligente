namespace MeetingAgent.Infrastructure.Messaging.Email;

/// <summary>
/// Configuração do servidor SMTP. Sem host/remetente, o canal recorre ao
/// fallback de log (RNF07).
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public bool UseStartTls { get; set; } = true;

    public string? Username { get; set; }

    public string? Password { get; set; }

    public string? FromAddress { get; set; }

    public string FromName { get; set; } = "MeetingAgent";

    public string DefaultSubject { get; set; } = "Confirmação de reunião de implantação";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);
}
