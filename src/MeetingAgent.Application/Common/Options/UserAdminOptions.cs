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

    /// <summary>Endereço público usado no e-mail de credenciais (RF22).</summary>
    public string PublicBaseUrl { get; set; } = "http://localhost:5095";
}
