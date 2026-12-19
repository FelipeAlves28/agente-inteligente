namespace MeetingAgent.Application.Common.Options;

/// <summary>
/// Parâmetros da administração de usuários (RF21/RNF17).
/// </summary>
public sealed class UserAdminOptions
{
    public const string SectionName = "UserAdmin";

    /// <summary>Tamanho da senha temporária gerada.</summary>
    public int TemporaryPasswordLength { get; set; } = 12;

    /// <summary>Validade, em horas, da senha temporária (RNF17).</summary>
    public int TemporaryPasswordTtlHours { get; set; } = 48;

    /// <summary>Tempo de inatividade, em minutos, até a sessão do cookie expirar (RNF09).</summary>
    public int SessionTimeoutMinutes { get; set; } = 30;

    /// <summary>Endereço público usado no e-mail de credenciais (RF22).</summary>
    public string PublicBaseUrl { get; set; } = "http://localhost:5095";

    /// <summary>
    /// Senha do administrador inicial (admin@meetingagent.local). Vem de segredo/variável de
    /// ambiente (RNF08); sem ela o administrador inicial não é criado.
    /// </summary>
    public string? InitialAdminPassword { get; set; }
}
