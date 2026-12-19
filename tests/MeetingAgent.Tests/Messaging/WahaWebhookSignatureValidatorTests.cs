using System.Security.Cryptography;
using System.Text;
using MeetingAgent.Infrastructure.Messaging.WhatsApp;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Messaging;

public sealed class WahaWebhookSignatureValidatorTests
{
    private const string HmacKey = "segredo-de-teste";
    private const string Payload = """{"event":"message","payload":{"from":"5511999990001@c.us","body":"Sim, confirmo!"}}""";

    // ----- Com HmacKey configurada (RNF08/12.3) -----

    [Fact]
    public void IsValid_WhenSignatureMatches_ShouldReturnTrue()
    {
        var validator = CreateValidator(HmacKey);

        Assert.True(validator.IsValid(Payload, Sign(Payload, HmacKey)));
    }

    [Fact]
    public void IsValid_WhenSignedWithAnotherKey_ShouldReturnFalse()
    {
        var validator = CreateValidator(HmacKey);

        Assert.False(validator.IsValid(Payload, Sign(Payload, "outra-chave")));
    }

    [Fact]
    public void IsValid_WhenSignatureIsMissing_ShouldReturnFalse()
    {
        var validator = CreateValidator(HmacKey);

        Assert.False(validator.IsValid(Payload, null));
    }

    [Fact]
    public void IsValid_WhenPayloadWasTamperedAfterSigning_ShouldReturnFalse()
    {
        var validator = CreateValidator(HmacKey);
        var tampered = Payload.Replace("Sim, confirmo!", "Cancelar tudo");

        Assert.False(validator.IsValid(tampered, Sign(Payload, HmacKey)));
    }

    [Fact]
    public void IsValid_WhenSignatureIsUppercaseHex_ShouldReturnFalse()
    {
        var validator = CreateValidator(HmacKey);

        Assert.False(validator.IsValid(Payload, Sign(Payload, HmacKey).ToUpperInvariant()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc123")]
    public void IsValid_WhenSignatureIsMalformed_ShouldReturnFalse(string signature)
    {
        var validator = CreateValidator(HmacKey);

        Assert.False(validator.IsValid(Payload, signature));
    }

    [Fact]
    public void IsValid_WhenHmacKeyConfiguredInDevelopment_ShouldStillRequireValidSignature()
    {
        var validator = CreateValidator(HmacKey, allowUnsignedDeliveries: true);

        Assert.False(validator.IsValid(Payload, null));
        Assert.False(validator.IsValid(Payload, Sign(Payload, "outra-chave")));
        Assert.True(validator.IsValid(Payload, Sign(Payload, HmacKey)));
    }

    // ----- Sem HmacKey (RG-CANAL.1): só Development aceita entregas sem assinatura -----

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void IsValid_WhenNoHmacKeyConfiguredOutsideDevelopment_ShouldReturnFalse(string? hmacKey)
    {
        var validator = CreateValidator(hmacKey, allowUnsignedDeliveries: false);

        Assert.False(validator.IsValid(Payload, null));
    }

    [Fact]
    public void IsValid_WhenNoHmacKeyConfiguredOutsideDevelopment_ShouldRejectEvenWithAnySignature()
    {
        var validator = CreateValidator(null, allowUnsignedDeliveries: false);

        Assert.False(validator.IsValid(Payload, "assinatura-qualquer"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void IsValid_WhenNoHmacKeyConfiguredInDevelopment_ShouldAcceptUnsignedDeliveries(string? hmacKey)
    {
        var validator = CreateValidator(hmacKey, allowUnsignedDeliveries: true);

        Assert.True(validator.IsValid(Payload, null));
    }

    [Fact]
    public void IsValid_WhenNoHmacKeyConfiguredInDevelopment_ShouldIgnoreAnyProvidedSignature()
    {
        var validator = CreateValidator("  ", allowUnsignedDeliveries: true);

        Assert.True(validator.IsValid(Payload, "assinatura-qualquer"));
    }

    // ----- IsSecretConfigured (usado no log de rejeição) -----

    [Theory]
    [InlineData(HmacKey, true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("  ", false)]
    public void IsSecretConfigured_WhenHmacKeyVaries_ShouldReflectWhetherKeyIsFilled(string? hmacKey, bool expected)
    {
        Assert.Equal(expected, CreateValidator(hmacKey).IsSecretConfigured);
    }

    private static WahaWebhookSignatureValidator CreateValidator(string? hmacKey, bool allowUnsignedDeliveries = false)
        => new(Options.Create(new WahaOptions { HmacKey = hmacKey }), allowUnsignedDeliveries);

    private static string Sign(string payload, string key)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }
}
