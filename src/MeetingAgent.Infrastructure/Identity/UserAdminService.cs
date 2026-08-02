using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Application.Users;
using MeetingAgent.Application.Users.Dtos;
using MeetingAgent.Domain.Common;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Infrastructure.Identity;

/// <summary>
/// Administração de usuários sobre o ASP.NET Identity: listagem, criação com
/// senha gerada e enviada por e-mail (RF20-RF22), ativação/desativação (RF19) e
/// reenvio de credenciais (RNF17).
/// </summary>
public sealed class UserAdminService : IUserAdminService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPasswordGenerator _passwordGenerator;
    private readonly IMessageDispatcher _messageDispatcher;
    private readonly IClock _clock;
    private readonly UserAdminOptions _options;

    public UserAdminService(
        UserManager<ApplicationUser> userManager,
        IPasswordGenerator passwordGenerator,
        IMessageDispatcher messageDispatcher,
        IClock clock,
        IOptions<UserAdminOptions> options)
    {
        _userManager = userManager;
        _passwordGenerator = passwordGenerator;
        _messageDispatcher = messageDispatcher;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<UserListItemDto>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = _userManager.Users.OrderBy(user => user.FullName).ToList();
        var result = new List<UserListItemDto>(users.Count);

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new UserListItemDto(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                roles.FirstOrDefault() ?? "-",
                user.IsActive));
        }

        return result;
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

        return CreateUserResult.Ok(temporaryPassword);
    }

    public async Task SetActiveAsync(string userId, bool isActive, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("Usuário não encontrado.");

        user.IsActive = isActive;
        await _userManager.UpdateAsync(user);

        // Invalida sessões ativas ao desativar (RF19).
        await _userManager.UpdateSecurityStampAsync(user);
    }

    public async Task<CreateUserResult> ResendCredentialsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("Usuário não encontrado.");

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
