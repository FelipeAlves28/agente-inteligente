using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Users.Dtos;
using MeetingAgent.Domain.Auditing;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Identity;
using MeetingAgent.Infrastructure.Identity;
using MeetingAgent.Tests.Common;
using MeetingAgent.Tests.Messaging.Fakes;
using MeetingAgent.Tests.Users.Fakes;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Users;

public sealed class UserAdminServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 8, 5, 12, 0, 0, DateTimeKind.Utc);

    private readonly IdentityTestHost _host = new();
    private readonly FakeMessageDispatcher _dispatcher = new();
    private readonly FakeAuditService _audit = new();
    private readonly FakePasswordGenerator _passwordGenerator = new();
    private readonly UserAdminOptions _options = new() { TemporaryPasswordLength = 14, TemporaryPasswordTtlHours = 48 };

    public void Dispose() => _host.Dispose();

    // ----- RF19: visualizar e consultar usuários -----

    [Fact]
    public async Task GetUsersAsync_WhenUsersExist_ShouldListNameEmailRoleAndStatus()
    {
        await _host.AddUserAsync("ana@x.com", Roles.Implanter, fullName: "Ana Souza");
        await _host.AddUserAsync("bia@x.com", Roles.Administrator, fullName: "Bia Lima", isActive: false);

        var users = await WithService(service => service.GetUsersAsync());

        Assert.Equal(2, users.Count);
        var bia = Assert.Single(users, user => user.Email == "bia@x.com");
        Assert.Equal("Bia Lima", bia.FullName);
        Assert.Equal(Roles.Administrator, bia.Role);
        Assert.False(bia.IsActive);
    }

    [Theory]
    [InlineData("souza", "ana@x.com")]
    [InlineData("BIA@X", "bia@x.com")]
    public async Task GetUsersAsync_WhenSearching_ShouldMatchNameOrEmailIgnoringCase(string term, string expectedEmail)
    {
        await _host.AddUserAsync("ana@x.com", Roles.Implanter, fullName: "Ana Souza");
        await _host.AddUserAsync("bia@x.com", Roles.Administrator, fullName: "Bia Lima");

        var users = await WithService(service => service.GetUsersAsync(term));

        Assert.Equal(expectedEmail, Assert.Single(users).Email);
    }

    [Fact]
    public async Task GetUsersAsync_WhenSearchMatchesNobody_ShouldReturnEmpty()
    {
        await _host.AddUserAsync("ana@x.com", Roles.Implanter);

        var users = await WithService(service => service.GetUsersAsync("inexistente"));

        Assert.Empty(users);
    }

    [Fact]
    public async Task GetUserAsync_WhenUserDoesNotExist_ShouldReturnNull()
    {
        var user = await WithService(service => service.GetUserAsync("id-inexistente"));

        Assert.Null(user);
    }

    // ----- RF20 / RF21 / RF22 / RNF15 / RNF17: criação -----

    [Fact]
    public async Task CreateUserAsync_WhenDataIsValid_ShouldPersistUserWithRoleAndStatus()
    {
        var result = await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Carla Dias", "carla@x.com", Roles.Implanter, IsActive: false)));

        Assert.True(result.Success);
        var created = (await WithService(service => service.GetUsersAsync())).Single();
        Assert.Equal("Carla Dias", created.FullName);
        Assert.Equal("carla@x.com", created.Email);
        Assert.Equal(Roles.Implanter, created.Role);
        Assert.False(created.IsActive);
        Assert.Contains(_audit.Records, record => record.Action == AuditActions.UserCreated);
    }

    [Fact]
    public async Task CreateUserAsync_WhenEmailAlreadyRegistered_ShouldFailWithoutCreatingOrSendingEmail()
    {
        await _host.AddUserAsync("carla@x.com", Roles.Implanter);

        var result = await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Outra Carla", "carla@x.com", Roles.Administrator, IsActive: true)));

        Assert.False(result.Success);
        Assert.Null(result.TemporaryPassword);
        Assert.Single(await WithService(service => service.GetUsersAsync()));
        Assert.Empty(_dispatcher.SentMessages);
    }

    [Fact]
    public async Task CreateUserAsync_WhenRoleIsInvalid_ShouldFailWithoutCreating()
    {
        var result = await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Carla", "carla@x.com", "Gerente", IsActive: true)));

        Assert.False(result.Success);
        Assert.Empty(await WithService(service => service.GetUsersAsync()));
    }

    [Fact]
    public async Task CreateUserAsync_WhenCreated_ShouldStoreOnlyPasswordHashAndAcceptGeneratedPassword()
    {
        // RNF15: nada de texto puro no banco; apenas o hash do Identity.
        var result = await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Carla", "carla@x.com", Roles.Implanter, IsActive: true)));

        using var scope = _host.Provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await userManager.FindByEmailAsync("carla@x.com"))!;

        Assert.False(string.IsNullOrEmpty(user.PasswordHash));
        Assert.NotEqual(result.TemporaryPassword, user.PasswordHash);
        Assert.DoesNotContain(result.TemporaryPassword!, user.PasswordHash!);
        Assert.True(await userManager.CheckPasswordAsync(user, result.TemporaryPassword!));
    }

    [Fact]
    public async Task CreateUserAsync_WhenCreated_ShouldRequirePasswordChangeAndExpireTemporaryPassword()
    {
        // RF23 (marca de primeiro acesso) e RNF17 (validade da senha temporária).
        await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Carla", "carla@x.com", Roles.Implanter, IsActive: true)));

        using var scope = _host.Provider.CreateScope();
        var user = (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync("carla@x.com"))!;

        Assert.True(user.MustChangePassword);
        Assert.Equal(Now.AddHours(48), user.TemporaryPasswordExpiresAtUtc);
    }

    [Fact]
    public async Task CreateUserAsync_WhenCreatedTwice_ShouldGenerateDifferentPasswordsWithConfiguredLength()
    {
        var first = await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Carla", "carla@x.com", Roles.Implanter, IsActive: true)));
        var second = await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Davi", "davi@x.com", Roles.Implanter, IsActive: true)));

        Assert.NotEqual(first.TemporaryPassword, second.TemporaryPassword);
        Assert.All(_passwordGenerator.RequestedLengths, length => Assert.Equal(14, length));
    }

    [Fact]
    public async Task CreateUserAsync_WhenCreated_ShouldEmailCredentialsToTheNewUser()
    {
        var result = await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Carla Dias", "carla@x.com", Roles.Implanter, IsActive: true)));

        var message = Assert.Single(_dispatcher.SentMessages);
        Assert.Equal(MessageChannel.Email, message.Channel);
        Assert.Equal("carla@x.com", message.Destination);
        Assert.Contains(result.TemporaryPassword!, message.Content);
        Assert.Contains("Carla Dias", message.Content);
    }

    [Fact]
    public async Task CreateUserAsync_WhenCreated_ShouldNotWritePasswordToAudit()
    {
        var result = await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Carla", "carla@x.com", Roles.Implanter, IsActive: true)));

        Assert.All(_audit.Records, record => Assert.DoesNotContain(result.TemporaryPassword!, record.Details ?? string.Empty));
    }

    // ----- RG-ADM.1: reenvio de credenciais -----

    [Fact]
    public async Task ResendCredentialsAsync_WhenUserExists_ShouldReplacePasswordRestartValidityAndEmail()
    {
        var created = await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Carla", "carla@x.com", Roles.Implanter, IsActive: true)));
        string userId;
        using (var scope = _host.Provider.CreateScope())
            userId = (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync("carla@x.com"))!.Id;
        _dispatcher.SentMessages.Clear();

        var resent = await WithService(service => service.ResendCredentialsAsync(userId));

        Assert.True(resent.Success);
        Assert.NotEqual(created.TemporaryPassword, resent.TemporaryPassword);
        using var verification = _host.Provider.CreateScope();
        var userManager = verification.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await userManager.FindByIdAsync(userId))!;
        Assert.False(await userManager.CheckPasswordAsync(user, created.TemporaryPassword!));
        Assert.True(await userManager.CheckPasswordAsync(user, resent.TemporaryPassword!));
        Assert.True(user.MustChangePassword);
        Assert.Equal(Now.AddHours(48), user.TemporaryPasswordExpiresAtUtc);
        Assert.Contains(resent.TemporaryPassword!, Assert.Single(_dispatcher.SentMessages).Content);
    }

    [Fact]
    public async Task ResendCredentialsAsync_WhenUserDoesNotExist_ShouldFailWithoutEmail()
    {
        var result = await WithService(service => service.ResendCredentialsAsync("id-inexistente"));

        Assert.False(result.Success);
        Assert.Empty(_dispatcher.SentMessages);
    }

    // ----- RF19: alterar dados e perfil -----

    [Fact]
    public async Task UpdateUserAsync_WhenChangingNameAndRole_ShouldPersistChanges()
    {
        var admin = await _host.AddUserAsync("adm@x.com", Roles.Administrator);
        var ana = await _host.AddUserAsync("ana@x.com", Roles.Implanter, fullName: "Ana");

        var result = await WithService(service => service.UpdateUserAsync(
            new UpdateUserRequest(ana.Id, "Ana Maria", Roles.Administrator, IsActive: true), admin.Id));

        Assert.True(result.Success);
        var updated = (await WithService(service => service.GetUserAsync(ana.Id)))!;
        Assert.Equal("Ana Maria", updated.FullName);
        Assert.Equal(Roles.Administrator, updated.Role);
        Assert.Contains(_audit.Records, record => record.Action == AuditActions.UserUpdated);
    }

    [Fact]
    public async Task UpdateUserAsync_WhenRoleIsInvalid_ShouldFailAndKeepUser()
    {
        var ana = await _host.AddUserAsync("ana@x.com", Roles.Implanter, fullName: "Ana");

        var result = await WithService(service => service.UpdateUserAsync(
            new UpdateUserRequest(ana.Id, "Outro Nome", "Gerente", IsActive: true), "outro-id"));

        Assert.False(result.Success);
        Assert.Equal("Ana", (await WithService(service => service.GetUserAsync(ana.Id)))!.FullName);
    }

    [Fact]
    public async Task UpdateUserAsync_WhenUserDoesNotExist_ShouldFail()
    {
        var result = await WithService(service => service.UpdateUserAsync(
            new UpdateUserRequest("id-inexistente", "Nome", Roles.Implanter, IsActive: true), "outro-id"));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task UpdateUserAsync_WhenDemotingOneOfTwoAdministrators_ShouldSucceed()
    {
        var first = await _host.AddUserAsync("adm1@x.com", Roles.Administrator);
        var second = await _host.AddUserAsync("adm2@x.com", Roles.Administrator);

        var result = await WithService(service => service.UpdateUserAsync(
            new UpdateUserRequest(second.Id, "Adm 2", Roles.Implanter, IsActive: true), first.Id));

        Assert.True(result.Success);
        Assert.Equal(Roles.Implanter, (await WithService(service => service.GetUserAsync(second.Id)))!.Role);
    }

    // ----- RF25 / seção 8: auto-proteção -----

    [Fact]
    public async Task UpdateUserAsync_WhenDeactivatingOwnAccess_ShouldFailAndStayActive()
    {
        var self = await _host.AddUserAsync("adm1@x.com", Roles.Administrator);
        await _host.AddUserAsync("adm2@x.com", Roles.Administrator);

        var result = await WithService(service => service.UpdateUserAsync(
            new UpdateUserRequest(self.Id, "Adm", Roles.Administrator, IsActive: false), self.Id));

        Assert.False(result.Success);
        Assert.True((await WithService(service => service.GetUserAsync(self.Id)))!.IsActive);
    }

    [Fact]
    public async Task SetActiveAsync_WhenDeactivatingOwnAccess_ShouldFailAndStayActive()
    {
        var self = await _host.AddUserAsync("adm1@x.com", Roles.Administrator);
        await _host.AddUserAsync("adm2@x.com", Roles.Administrator);

        var result = await WithService(service => service.SetActiveAsync(self.Id, false, self.Id));

        Assert.False(result.Success);
        Assert.True((await WithService(service => service.GetUserAsync(self.Id)))!.IsActive);
        Assert.DoesNotContain(_audit.Records, record => record.Action == AuditActions.UserDeactivated);
    }

    [Fact]
    public async Task UpdateUserAsync_WhenDemotingTheLastActiveAdministrator_ShouldFail()
    {
        var onlyAdmin = await _host.AddUserAsync("adm@x.com", Roles.Administrator);
        var other = await _host.AddUserAsync("ana@x.com", Roles.Implanter);

        var result = await WithService(service => service.UpdateUserAsync(
            new UpdateUserRequest(onlyAdmin.Id, "Adm", Roles.Implanter, IsActive: true), other.Id));

        Assert.False(result.Success);
        Assert.Equal(Roles.Administrator, (await WithService(service => service.GetUserAsync(onlyAdmin.Id)))!.Role);
    }

    [Fact]
    public async Task UpdateUserAsync_WhenDeactivatingTheLastActiveAdministrator_ShouldFail()
    {
        var onlyAdmin = await _host.AddUserAsync("adm@x.com", Roles.Administrator);

        var result = await WithService(service => service.UpdateUserAsync(
            new UpdateUserRequest(onlyAdmin.Id, "Adm", Roles.Administrator, IsActive: false), "outro-id"));

        Assert.False(result.Success);
        Assert.True((await WithService(service => service.GetUserAsync(onlyAdmin.Id)))!.IsActive);
    }

    [Fact]
    public async Task SetActiveAsync_WhenDeactivatingTheLastActiveAdministrator_ShouldFail()
    {
        var onlyAdmin = await _host.AddUserAsync("adm@x.com", Roles.Administrator);

        var result = await WithService(service => service.SetActiveAsync(onlyAdmin.Id, false, "outro-id"));

        Assert.False(result.Success);
        Assert.True((await WithService(service => service.GetUserAsync(onlyAdmin.Id)))!.IsActive);
    }

    [Fact]
    public async Task SetActiveAsync_WhenOtherAdministratorIsInactive_ShouldStillProtectTheLastActiveOne()
    {
        var active = await _host.AddUserAsync("adm1@x.com", Roles.Administrator);
        await _host.AddUserAsync("adm2@x.com", Roles.Administrator, isActive: false);

        var result = await WithService(service => service.SetActiveAsync(active.Id, false, "outro-id"));

        Assert.False(result.Success);
    }

    // ----- RG-ADM.2 / RG-ADM.4 / RNF18: desativar, reativar, sessão -----

    [Fact]
    public async Task SetActiveAsync_WhenDeactivatingAnotherUser_ShouldDeactivateInvalidateSessionAndAudit()
    {
        var admin = await _host.AddUserAsync("adm@x.com", Roles.Administrator);
        var ana = await _host.AddUserAsync("ana@x.com", Roles.Implanter);
        var stampBefore = ana.SecurityStamp;

        var result = await WithService(service => service.SetActiveAsync(ana.Id, false, admin.Id));

        Assert.True(result.Success);
        using var scope = _host.Provider.CreateScope();
        var persisted = (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(ana.Id))!;
        Assert.False(persisted.IsActive);
        Assert.NotEqual(stampBefore, persisted.SecurityStamp); // RNF18: sessões antigas deixam de valer
        Assert.Contains(_audit.Records, record => record.Action == AuditActions.UserDeactivated);
    }

    [Fact]
    public async Task SetActiveAsync_WhenReactivatingUser_ShouldActivateAndAuditSeparatelyFromDeletion()
    {
        var admin = await _host.AddUserAsync("adm@x.com", Roles.Administrator);
        var ana = await _host.AddUserAsync("ana@x.com", Roles.Implanter, isActive: false);

        var result = await WithService(service => service.SetActiveAsync(ana.Id, true, admin.Id));

        Assert.True(result.Success);
        Assert.True((await WithService(service => service.GetUserAsync(ana.Id)))!.IsActive);
        Assert.Equal(AuditActions.UserActivated, Assert.Single(_audit.Records).Action);
    }

    [Fact]
    public async Task SetActiveAsync_WhenUserDoesNotExist_ShouldFail()
    {
        var result = await WithService(service => service.SetActiveAsync("id-inexistente", false, "outro-id"));

        Assert.False(result.Success);
    }

    // ----- RF24 / RF26 / RG19.3 / RG19.4: exclusão -----

    [Fact]
    public async Task DeleteUserAsync_WhenDeletingAnotherUser_ShouldRemoveUserAndAudit()
    {
        var admin = await _host.AddUserAsync("adm@x.com", Roles.Administrator);
        var ana = await _host.AddUserAsync("ana@x.com", Roles.Implanter);

        var result = await WithService(service => service.DeleteUserAsync(ana.Id, admin.Id));

        Assert.True(result.Success);
        Assert.False(result.IsSelfDeletion);
        Assert.Null(await WithService(service => service.GetUserAsync(ana.Id)));
        Assert.Equal(AuditActions.UserDeleted, Assert.Single(_audit.Records).Action);
    }

    [Fact]
    public async Task DeleteUserAsync_WhenAdministratorDeletesAnotherAdministrator_ShouldSucceed()
    {
        var first = await _host.AddUserAsync("adm1@x.com", Roles.Administrator);
        var second = await _host.AddUserAsync("adm2@x.com", Roles.Administrator);

        var result = await WithService(service => service.DeleteUserAsync(second.Id, first.Id));

        Assert.True(result.Success);
        Assert.Null(await WithService(service => service.GetUserAsync(second.Id)));
    }

    [Fact]
    public async Task DeleteUserAsync_WhenAdministratorDeletesOwnAccount_ShouldSucceedAndFlagSelfDeletionForLogout()
    {
        var self = await _host.AddUserAsync("adm1@x.com", Roles.Administrator);
        await _host.AddUserAsync("adm2@x.com", Roles.Administrator);

        var result = await WithService(service => service.DeleteUserAsync(self.Id, self.Id));

        Assert.True(result.Success);
        Assert.True(result.IsSelfDeletion);
        Assert.Null(await WithService(service => service.GetUserAsync(self.Id)));
    }

    [Fact]
    public async Task DeleteUserAsync_WhenTheLastActiveAdministratorDeletesOwnAccount_ShouldFailAndKeepAccount()
    {
        var self = await _host.AddUserAsync("adm@x.com", Roles.Administrator);

        var result = await WithService(service => service.DeleteUserAsync(self.Id, self.Id));

        Assert.False(result.Success);
        Assert.True(result.IsSelfDeletion);
        Assert.NotNull(await WithService(service => service.GetUserAsync(self.Id)));
        Assert.Empty(_audit.Records);
    }

    [Fact]
    public async Task DeleteUserAsync_WhenUserDoesNotExist_ShouldFail()
    {
        var result = await WithService(service => service.DeleteUserAsync("id-inexistente", "outro-id"));

        Assert.False(result.Success);
    }

    // ----- RF23: a claim que aciona a troca obrigatória de senha -----

    [Fact]
    public async Task CreateAsync_WhenUserMustChangePassword_ShouldAddMustChangePasswordClaim()
    {
        await WithService(service => service.CreateUserAsync(
            new CreateUserRequest("Carla", "carla@x.com", Roles.Implanter, IsActive: true)));

        using var scope = _host.Provider.CreateScope();
        var provider = scope.ServiceProvider;
        var user = (await provider.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync("carla@x.com"))!;
        var principal = await provider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>().CreateAsync(user);

        Assert.True(principal.HasClaim(AdditionalUserClaimsPrincipalFactory.MustChangePasswordClaim, "true"));
    }

    [Fact]
    public async Task CreateAsync_WhenUserDoesNotNeedPasswordChange_ShouldNotAddMustChangePasswordClaim()
    {
        var ana = await _host.AddUserAsync("ana@x.com", Roles.Implanter);

        using var scope = _host.Provider.CreateScope();
        var principal = await scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>().CreateAsync(ana);

        Assert.False(principal.HasClaim(claim => claim.Type == AdditionalUserClaimsPrincipalFactory.MustChangePasswordClaim));
    }

    private async Task<T> WithService<T>(Func<UserAdminService, Task<T>> action)
    {
        using var scope = _host.Provider.CreateScope();
        var service = new UserAdminService(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            _passwordGenerator,
            _dispatcher,
            _audit,
            new FakeClock(Now),
            Options.Create(_options));

        return await action(service);
    }
}
