using MeetingAgent.Application.Users;

namespace MeetingAgent.Tests.Users;

public sealed class TemporaryPasswordGeneratorTests
{
    private readonly TemporaryPasswordGenerator _generator = new();

    [Fact]
    public void Generate_ShouldRespectRequestedLength()
    {
        var password = _generator.Generate(12);

        Assert.Equal(12, password.Length);
    }

    [Fact]
    public void Generate_ShouldContainLowerUpperDigitAndSpecial()
    {
        var password = _generator.Generate(12);

        Assert.Contains(password, char.IsLower);
        Assert.Contains(password, char.IsUpper);
        Assert.Contains(password, char.IsDigit);
        Assert.Contains(password, character => !char.IsLetterOrDigit(character));
    }

    [Fact]
    public void Generate_ShouldEnforceMinimumLength()
    {
        var password = _generator.Generate(3);

        Assert.True(password.Length >= 8);
    }

    [Fact]
    public void Generate_ShouldProduceDifferentPasswordsAcrossCalls()
    {
        var passwords = Enumerable.Range(0, 20).Select(_ => _generator.Generate(12)).ToList();

        Assert.Equal(passwords.Count, passwords.Distinct().Count());
    }
}
