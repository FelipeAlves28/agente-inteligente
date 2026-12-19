using MeetingAgent.Application;
using MeetingAgent.Application.Common.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Common.Options;

/// <summary>
/// RNF09: limites e janelas vêm de configuração, com default documentado na seção 10 e validação.
/// </summary>
public sealed class OptionsConfigurationTests
{
    [Fact]
    public void UserAdminOptions_WhenNotConfigured_ShouldDefaultSessionTimeoutTo30Minutes()
    {
        var options = Resolve<UserAdminOptions>();

        Assert.Equal(30, options.SessionTimeoutMinutes);
    }

    [Fact]
    public void UserAdminOptions_WhenConfigured_ShouldBindSessionTimeout()
    {
        var options = Resolve<UserAdminOptions>(("UserAdmin:SessionTimeoutMinutes", "45"));

        Assert.Equal(45, options.SessionTimeoutMinutes);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    public void UserAdminOptions_WhenSessionTimeoutIsNotPositive_ShouldFailValidation(string value)
    {
        var exception = Assert.Throws<OptionsValidationException>(
            () => Resolve<UserAdminOptions>(("UserAdmin:SessionTimeoutMinutes", value)));

        Assert.Contains("SessionTimeoutMinutes", exception.Message);
    }

    [Fact]
    public void AgentOptions_WhenNotConfigured_ShouldDefaultAlternativeSearchStepTo30Minutes()
    {
        var options = Resolve<AgentOptions>();

        Assert.Equal(30, options.AlternativeSearchStepMinutes);
    }

    [Fact]
    public void AgentOptions_WhenConfigured_ShouldBindAlternativeSearchStep()
    {
        var options = Resolve<AgentOptions>(("Agent:AlternativeSearchStepMinutes", "15"));

        Assert.Equal(15, options.AlternativeSearchStepMinutes);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-30")]
    public void AgentOptions_WhenAlternativeSearchStepIsNotPositive_ShouldFailValidation(string value)
    {
        var exception = Assert.Throws<OptionsValidationException>(
            () => Resolve<AgentOptions>(("Agent:AlternativeSearchStepMinutes", value)));

        Assert.Contains("AlternativeSearchStepMinutes", exception.Message);
    }

    private static T Resolve<T>(params (string Key, string Value)[] values) where T : class
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)))
            .Build();

        var services = new ServiceCollection();
        services.AddApplication(configuration);

        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<T>>().Value;
    }
}
