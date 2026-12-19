using System.Security.Claims;
using MeetingAgent.Infrastructure.Identity;
using MeetingAgent.Web.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

namespace MeetingAgent.Tests.Filters;

public sealed class ForcePasswordChangeFilterTests
{
    [Theory]
    [InlineData("Home", "Index")]
    [InlineData("Meetings", "Details")]
    [InlineData("Users", "Index")]
    [InlineData("Account", "Login")]
    public async Task OnActionExecutionAsync_WhenPasswordChangeIsPending_ShouldRedirectToChangePassword(string controller, string action)
    {
        var context = CreateContext(controller, action, mustChangePassword: true);
        var nextCalled = false;

        await new ForcePasswordChangeFilter().OnActionExecutionAsync(context, () =>
        {
            nextCalled = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        });

        var redirect = Assert.IsType<RedirectToActionResult>(context.Result);
        Assert.Equal("ChangePassword", redirect.ActionName);
        Assert.Equal("Account", redirect.ControllerName);
        Assert.False(nextCalled);
    }

    [Theory]
    [InlineData("ChangePassword")]
    [InlineData("Logout")]
    [InlineData("AccessDenied")]
    public async Task OnActionExecutionAsync_WhenPasswordChangeIsPendingOnAllowedAccountAction_ShouldContinue(string action)
    {
        var context = CreateContext("Account", action, mustChangePassword: true);

        var nextCalled = await RunAsync(context);

        Assert.True(nextCalled);
        Assert.Null(context.Result);
    }

    [Fact]
    public async Task OnActionExecutionAsync_WhenPasswordChangeIsNotPending_ShouldContinue()
    {
        var context = CreateContext("Home", "Index", mustChangePassword: false);

        var nextCalled = await RunAsync(context);

        Assert.True(nextCalled);
        Assert.Null(context.Result);
    }

    [Fact]
    public async Task OnActionExecutionAsync_WhenUserIsAnonymous_ShouldContinue()
    {
        var context = CreateContext("Account", "Login", mustChangePassword: true, authenticated: false);

        var nextCalled = await RunAsync(context);

        Assert.True(nextCalled);
        Assert.Null(context.Result);
    }

    private static async Task<bool> RunAsync(ActionExecutingContext context)
    {
        var nextCalled = false;
        await new ForcePasswordChangeFilter().OnActionExecutionAsync(context, () =>
        {
            nextCalled = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        });
        return nextCalled;
    }

    private static ActionExecutingContext CreateContext(string controller, string action, bool mustChangePassword, bool authenticated = true)
    {
        var claims = new List<Claim>();
        if (mustChangePassword)
            claims.Add(new Claim(AdditionalUserClaimsPrincipalFactory.MustChangePasswordClaim, "true"));

        var identity = authenticated ? new ClaimsIdentity(claims, "test") : new ClaimsIdentity(claims);
        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };

        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ControllerActionDescriptor { ControllerName = controller, ActionName = action });

        return new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), new Dictionary<string, object?>(), controller: new object());
    }
}
