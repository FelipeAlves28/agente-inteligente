using Microsoft.AspNetCore.Identity;

namespace MeetingAgent.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
