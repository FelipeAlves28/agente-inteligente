using MeetingAgent.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MeetingAgent.Web.Filters;

public sealed class ForcePasswordChangeFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;

        if (user.Identity?.IsAuthenticated == true
            && user.HasClaim(AdditionalUserClaimsPrincipalFactory.MustChangePasswordClaim, "true")
            && !IsAllowed(context))
        {
            context.Result = new RedirectToActionResult("ChangePassword", "Account", null);
            return;
        }

        await next();
    }

    private static bool IsAllowed(ActionExecutingContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor descriptor)
            return false;

        if (descriptor.ControllerName != "Account")
            return false;

        return descriptor.ActionName is "ChangePassword" or "Logout" or "AccessDenied";
    }
}
