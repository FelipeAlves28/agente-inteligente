using System.Reflection;
using MeetingAgent.Domain.Identity;
using MeetingAgent.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingAgent.Tests.Controllers;

/// <summary>
/// RNF16/RG19.1: a administração de usuários é exclusiva de Administradores. A política é
/// declarativa (atributos), então o teste protege o contrato contra remoção acidental.
/// </summary>
public sealed class UsersControllerAuthorizationTests
{
    [Fact]
    public void UsersController_ShouldRequireAdministratorRole()
    {
        var authorize = typeof(UsersController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorize);
        Assert.Equal(Roles.Administrator, authorize!.Roles);
    }

    [Fact]
    public void UsersController_ShouldNotExposeAnonymousActions()
    {
        var actions = typeof(UsersController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        Assert.NotEmpty(actions);
        Assert.All(actions, action => Assert.Null(action.GetCustomAttribute<AllowAnonymousAttribute>()));
    }

    [Fact]
    public void UsersController_StateChangingActions_ShouldValidateAntiForgeryToken()
    {
        var postActions = typeof(UsersController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(action => action.GetCustomAttribute<HttpPostAttribute>() is not null)
            .ToList();

        Assert.NotEmpty(postActions);
        Assert.All(postActions, action => Assert.NotNull(action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>()));
    }
}
