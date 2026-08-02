using MeetingAgent.Application.Users.Dtos;

namespace MeetingAgent.Application.Users;

/// <summary>
/// Administração de usuários, restrita a administradores (RF19/RNF16).
/// </summary>
public interface IUserAdminService
{
    Task<IReadOnlyList<UserListItemDto>> GetUsersAsync(CancellationToken cancellationToken = default);

    Task<CreateUserResult> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default);

    Task SetActiveAsync(string userId, bool isActive, CancellationToken cancellationToken = default);

    Task<CreateUserResult> ResendCredentialsAsync(string userId, CancellationToken cancellationToken = default);
}
