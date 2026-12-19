using Microsoft.AspNetCore.Identity;

namespace MeetingAgent.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public bool MustChangePassword { get; set; }

    public DateTime? TemporaryPasswordExpiresAtUtc { get; set; }
}
