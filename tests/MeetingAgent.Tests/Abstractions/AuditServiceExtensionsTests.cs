using MeetingAgent.Application.Abstractions;
using MeetingAgent.Domain.Auditing;
using MeetingAgent.Tests.Common;

namespace MeetingAgent.Tests.Abstractions;

/// <summary>
/// RNF16/12.4: tentativas de acesso negado deixam rastro na auditoria, sem dados sensíveis.
/// </summary>
public sealed class AuditServiceExtensionsTests
{
    [Fact]
    public async Task RecordAccessDeniedAsync_WhenReturnUrlIsLocalPath_ShouldRecordPath()
    {
        var audit = new FakeAuditService();

        await audit.RecordAccessDeniedAsync("/Users/Create");

        var (action, details) = Assert.Single(audit.Records);
        Assert.Equal(AuditActions.AccessDenied, action);
        Assert.Equal("Recurso: /Users/Create", details);
    }

    [Theory]
    [InlineData("/Users/Edit?id=abc&token=segredo", "Recurso: /Users/Edit")]
    [InlineData("/Users/Edit#secao", "Recurso: /Users/Edit")]
    public async Task RecordAccessDeniedAsync_WhenReturnUrlHasQueryOrFragment_ShouldRecordOnlyThePath(
        string returnUrl, string expected)
    {
        var audit = new FakeAuditService();

        await audit.RecordAccessDeniedAsync(returnUrl);

        Assert.Equal(expected, Assert.Single(audit.Records).Details);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Users/Create")]
    [InlineData("https://externo.exemplo/xpto")]
    [InlineData("//externo.exemplo/xpto")]
    [InlineData(@"/\externo.exemplo/xpto")]
    public async Task RecordAccessDeniedAsync_WhenReturnUrlMissingOrNotLocal_ShouldRecordWithoutResource(string? returnUrl)
    {
        var audit = new FakeAuditService();

        await audit.RecordAccessDeniedAsync(returnUrl);

        var (action, details) = Assert.Single(audit.Records);
        Assert.Equal(AuditActions.AccessDenied, action);
        Assert.Null(details);
    }

    [Fact]
    public async Task RecordAccessDeniedAsync_WhenReturnUrlIsVeryLong_ShouldTruncatePathTo200Characters()
    {
        var audit = new FakeAuditService();

        await audit.RecordAccessDeniedAsync("/" + new string('a', 5000));

        Assert.Equal("Recurso: /" + new string('a', 199), Assert.Single(audit.Records).Details);
    }
}
