using System.Security.Claims;
using MeetingAgent.Domain.Auditing;
using MeetingAgent.Tests.Common;
using MeetingAgent.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MeetingAgent.Tests.Controllers;

/// <summary>
/// RNF16/12.4: tentativas de acesso negado de usuários autenticados deixam rastro na auditoria.
/// </summary>
public sealed class AccountControllerAccessDeniedTests
{
    [Fact]
    public async Task AccessDenied_WhenAuthenticated_ShouldRecordAuditWithRequestedPath()
    {
        var audit = new FakeAuditService();
        var controller = CreateController(audit, authenticated: true);

        var result = await controller.AccessDenied("/Users/Create");

        Assert.IsType<ViewResult>(result);
        var (action, details) = Assert.Single(audit.Records);
        Assert.Equal(AuditActions.AccessDenied, action);
        Assert.Equal("Recurso: /Users/Create", details);
    }

    [Fact]
    public async Task AccessDenied_WhenReturnUrlHasQueryString_ShouldRecordOnlyThePath()
    {
        var audit = new FakeAuditService();
        var controller = CreateController(audit, authenticated: true);

        await controller.AccessDenied("/Users/Edit?id=abc&token=segredo");

        Assert.Equal("Recurso: /Users/Edit", Assert.Single(audit.Records).Details);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://externo.exemplo/xpto")]
    [InlineData("//externo.exemplo/xpto")]
    public async Task AccessDenied_WhenReturnUrlMissingOrNotLocal_ShouldRecordWithoutResource(string? returnUrl)
    {
        var audit = new FakeAuditService();
        var controller = CreateController(audit, authenticated: true);

        var result = await controller.AccessDenied(returnUrl);

        Assert.IsType<ViewResult>(result);
        var (action, details) = Assert.Single(audit.Records);
        Assert.Equal(AuditActions.AccessDenied, action);
        Assert.Null(details);
    }

    [Fact]
    public async Task AccessDenied_WhenReturnUrlIsVeryLong_ShouldTruncateResource()
    {
        var audit = new FakeAuditService();
        var controller = CreateController(audit, authenticated: true);

        await controller.AccessDenied("/" + new string('a', 5000));

        var details = Assert.Single(audit.Records).Details!;
        Assert.True(details.Length <= 300);
    }

    [Fact]
    public async Task AccessDenied_WhenAnonymous_ShouldRenderViewWithoutRecordingAudit()
    {
        var audit = new FakeAuditService();
        var controller = CreateController(audit, authenticated: false);

        var result = await controller.AccessDenied("/Users/Create");

        Assert.IsType<ViewResult>(result);
        Assert.Empty(audit.Records);
    }

    private static AccountController CreateController(FakeAuditService audit, bool authenticated)
    {
        var identity = authenticated
            ? new ClaimsIdentity([new Claim(ClaimTypes.Name, "impl@meetingagent.local")], "test")
            : new ClaimsIdentity();

        return new AccountController(null!, null!, audit, new FakeClock(DateTime.UtcNow))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }
}
