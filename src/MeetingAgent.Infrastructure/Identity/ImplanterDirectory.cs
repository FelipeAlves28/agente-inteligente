using MeetingAgent.Application.Calendar;
using MeetingAgent.Domain.Identity;
using Microsoft.AspNetCore.Identity;

namespace MeetingAgent.Infrastructure.Identity;

public sealed class ImplanterDirectory : IImplanterDirectory
{
    private readonly UserManager<ApplicationUser> _userManager;

    public ImplanterDirectory(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<ImplanterInfo>> GetImplantersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userManager.GetUsersInRoleAsync(Roles.Implanter);

        return users
            .Select(user => new ImplanterInfo(user.Id, user.FullName, user.Email))
            .ToList();
    }
}
