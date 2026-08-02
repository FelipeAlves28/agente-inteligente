using Microsoft.AspNetCore.Identity;

namespace MeetingAgent.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Indica se o usuário está ativo e pode acessar o sistema (RF19).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Exige a troca da senha no primeiro acesso (RF23).</summary>
    public bool MustChangePassword { get; set; }

    /// <summary>Validade da senha temporária enviada por e-mail (RNF17).</summary>
    public DateTime? TemporaryPasswordExpiresAtUtc { get; set; }
}
