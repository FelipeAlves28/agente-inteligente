using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Application.Users;
using MeetingAgent.Application.Users.Dtos;
using MeetingAgent.Domain.Auditing;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Infrastructure.Identity;

/// <summary>
/// Administração de usuários sobre o ASP.NET Identity: listagem/busca, criação
/// com senha gerada e enviada por e-mail (RF20-RF22), edição, ativação/desativação,
/// exclusão (RF24) e reenvio de credenciais. Protege o próprio acesso (RF25) e o
/// último administrador ativo do sistema.
/// </summary>
public sealed class UserAdminService : IUserAdminService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPasswordGenerator _passwordGenerator;
    private readonly IMessageDispatcher _messageDispatcher;
    private readonly IAuditService _auditService;
    private readonly IClock _clock;
    private readonly UserAdminOptions _options;

    public UserAdminService(
        UserManager<ApplicationUser> userManager,
        IPasswordGenerator passwordGenerator,
        IMessageDispatcher messageDispatcher,
        IAuditService auditService,
        IClock clock,
        IOptions<UserAdminOptions> options)
    {
        _userManager = userManager;
        _passwordGenerator = passwordGenerator;
        _messageDispatcher = messageDispatcher;
        _auditService = auditService;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<UserListItemDto>> GetUsersAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var users = _userManager.Users.OrderBy(user => user.FullName).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users
                .Where(user =>
                    user.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (user.Email ?? string.Empty).Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var result = new List<UserListItemDto>(users.Count);
        foreach (var user in users)
            result.Add(await ToListItemAsync(user));

        return result;
    }

    public async Task<UserListItemDto?> GetUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return user is null ? null : await ToListItemAsync(user);
    }

    public async Task<CreateUserResult> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (!Roles.All.Contains(request.Role))
            return CreateUserResult.Fail("Perfil inválido.");

        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            return CreateUserResult.Fail("Já existe um usuário com este e-mail.");

        var temporaryPassword = _passwordGenerator.Generate(_options.TemporaryPasswordLength);

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            EmailConfirmed = true,
            IsActive = request.IsActive,
            MustChangePassword = true,
            TemporaryPasswordExpiresAtUtc = _clock.UtcNow.AddHours(_options.TemporaryPasswordTtlHours)
        };

        var created = await _userManager.CreateAsync(user, temporaryPassword);
        if (!created.Succeeded)
            return CreateUserResult.Fail(DescribeErrors(created));

        await _userManager.AddToRoleAsync(user, request.Role);
        await SendCredentialsEmailAsync(user, temporaryPassword, cancellationToken);
        await _auditService.RecordAsync(AuditActions.UserCreated, $"Usuário {user.Email} criado com perfil {request.Role}.", cancellationToken);

        return CreateUserResult.Ok(temporaryPassword);
    }

    public async Task<OperationResult> UpdateUserAsync(UpdateUserRequest request, string currentUserId, CancellationToken cancellationToken = default)
    {
        if (!Roles.All.Contains(request.Role))
            return OperationResult.Fail("Perfil inválido.");

        var user = await _userManager.FindByIdAsync(request.UserId);
        if (user is null)
            return OperationResult.Fail("Usuário não encontrado.");

        var currentRole = (await _userManager.GetRolesAsync(user)).FirstOrDefault();
        var isDemotingFromAdmin = currentRole == Roles.Administrator && request.Role != Roles.Administrator;
        var isDeactivating = user.IsActive && !request.IsActive;

        if (request.UserId == currentUserId && !request.IsActive)
            return OperationResult.Fail("Você não pode desativar o próprio acesso.");

        if ((isDemotingFromAdmin || isDeactivating) && await IsLastActiveAdminAsync(user))
            return OperationResult.Fail("Não é possível remover o último administrador ativo do sistema.");

        user.FullName = request.FullName;
        user.IsActive = request.IsActive;
        await _userManager.UpdateAsync(user);

        if (currentRole != request.Role)
        {
            if (!string.IsNullOrEmpty(currentRole))
                await _userManager.RemoveFromRoleAsync(user, currentRole);

            await _userManager.AddToRoleAsync(user, request.Role);
        }

        if (!user.IsActive)
            await _userManager.UpdateSecurityStampAsync(user);

        await _auditService.RecordAsync(AuditActions.UserUpdated, $"Usuário {user.Email} atualizado (perfil {request.Role}, ativo={user.IsActive}).", cancellationToken);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> SetActiveAsync(string userId, bool isActive, string currentUserId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return OperationResult.Fail("Usuário não encontrado.");

        if (!isActive && userId == currentUserId)
            return OperationResult.Fail("Você não pode desativar o próprio acesso.");

        if (!isActive && await IsLastActiveAdminAsync(user))
            return OperationResult.Fail("Não é possível desativar o último administrador ativo do sistema.");

        user.IsActive = isActive;
        await _userManager.UpdateAsync(user);

        // Invalida sessões ativas ao desativar (RNF18).
        await _userManager.UpdateSecurityStampAsync(user);

        await _auditService.RecordAsync(
            isActive ? AuditActions.UserActivated : AuditActions.UserDeactivated,
            $"Usuário {user.Email} {(isActive ? "ativado" : "desativado")}.",
            cancellationToken);

        return OperationResult.Ok();
    }

    public async Task<DeleteUserResult> DeleteUserAsync(string userId, string currentUserId, CancellationToken cancellationToken = default)
    {
        var isSelfDeletion = userId == currentUserId;

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return DeleteUserResult.Fail("Usuário não encontrado.", isSelfDeletion);

        if (await IsLastActiveAdminAsync(user))
            return DeleteUserResult.Fail("Não é possível excluir o último administrador ativo do sistema.", isSelfDeletion);

        var deleted = await _userManager.DeleteAsync(user);
        if (!deleted.Succeeded)
            return DeleteUserResult.Fail(DescribeErrors(deleted), isSelfDeletion);

        await _auditService.RecordAsync(AuditActions.UserDeleted, $"Usuário {user.Email} excluído.", cancellationToken);
        return DeleteUserResult.Ok(isSelfDeletion);
    }

    public async Task<CreateUserResult> ResendCredentialsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return CreateUserResult.Fail("Usuário não encontrado.");

        var temporaryPassword = _passwordGenerator.Generate(_options.TemporaryPasswordLength);
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await _userManager.ResetPasswordAsync(user, token, temporaryPassword);

        if (!reset.Succeeded)
            return CreateUserResult.Fail(DescribeErrors(reset));

        user.MustChangePassword = true;
        user.TemporaryPasswordExpiresAtUtc = _clock.UtcNow.AddHours(_options.TemporaryPasswordTtlHours);
        await _userManager.UpdateAsync(user);

        await SendCredentialsEmailAsync(user, temporaryPassword, cancellationToken);

        return CreateUserResult.Ok(temporaryPassword);
    }

    private async Task<UserListItemDto> ToListItemAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        return new UserListItemDto(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            roles.FirstOrDefault() ?? "-",
            user.IsActive);
    }

    private async Task<bool> IsLastActiveAdminAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains(Roles.Administrator) || !user.IsActive)
            return false;

        var admins = await _userManager.GetUsersInRoleAsync(Roles.Administrator);
        return admins.Count(admin => admin.IsActive) <= 1;
    }

    private async Task SendCredentialsEmailAsync(ApplicationUser user, string temporaryPassword, CancellationToken cancellationToken)
    {
        var body = UserCredentialsEmailTemplate.Build(
            user.FullName,
            user.Email ?? string.Empty,
            temporaryPassword,
            _options.PublicBaseUrl);

        await _messageDispatcher.SendAsync(
            new OutboundMessage(MessageChannel.Email, user.Email ?? string.Empty, body, UserCredentialsEmailTemplate.Subject),
            cancellationToken);
    }

    private static string DescribeErrors(IdentityResult result)
        => string.Join(" ", result.Errors.Select(error => error.Description));
}
