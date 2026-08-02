using MeetingAgent.Application.Users.Dtos;

namespace MeetingAgent.Application.Users;

/// <summary>
/// Administração de usuários, restrita a administradores (RF19/RNF16).
/// </summary>
public interface IUserAdminService
{
    Task<IReadOnlyList<UserListItemDto>> GetUsersAsync(string? search = null, CancellationToken cancellationToken = default);

    Task<UserListItemDto?> GetUserAsync(string userId, CancellationToken cancellationToken = default);

    Task<CreateUserResult> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateUserAsync(UpdateUserRequest request, string currentUserId, CancellationToken cancellationToken = default);

    Task<OperationResult> SetActiveAsync(string userId, bool isActive, string currentUserId, CancellationToken cancellationToken = default);

    Task<DeleteUserResult> DeleteUserAsync(string userId, string currentUserId, CancellationToken cancellationToken = default);

    Task<CreateUserResult> ResendCredentialsAsync(string userId, CancellationToken cancellationToken = default);
}
