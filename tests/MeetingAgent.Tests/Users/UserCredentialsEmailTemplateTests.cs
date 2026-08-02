using MeetingAgent.Application.Users;

namespace MeetingAgent.Tests.Users;

public sealed class UserCredentialsEmailTemplateTests
{
    [Fact]
    public void Build_ShouldContainAllCredentialInformation()
    {
        var body = UserCredentialsEmailTemplate.Build(
            "João da Silva",
            "joao@empresa.com.br",
            "A7#kP9!xQ2",
            "http://localhost:5095");

        Assert.Contains("João da Silva", body);
        Assert.Contains("joao@empresa.com.br", body);
        Assert.Contains("A7#kP9!xQ2", body);
        Assert.Contains("http://localhost:5095", body);
        Assert.Contains("primeiro acesso", body, StringComparison.OrdinalIgnoreCase);
    }
}
