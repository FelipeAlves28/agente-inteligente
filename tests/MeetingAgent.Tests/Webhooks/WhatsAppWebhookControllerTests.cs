using System.Security.Cryptography;
using System.Text;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Infrastructure.Messaging.WhatsApp;
using MeetingAgent.Tests.Webhooks.Fakes;
using MeetingAgent.Web.Webhooks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Webhooks;

public sealed class WhatsAppWebhookControllerTests
{
    private const string HmacKey = "segredo-de-teste";

    private const string TextPayload = """
    {
      "event": "message",
      "payload": { "from": "5511999990001@c.us", "fromMe": false, "body": "Sim, confirmo!" }
    }
    """;

    private const string AudioPayload = """
    {
      "event": "message",
      "payload": {
        "from": "5511999990001@c.us",
        "fromMe": false,
        "body": "",
        "hasMedia": true,
        "media": { "url": "http://waha:3000/api/files/a.oga", "mimetype": "audio/ogg; codecs=opus" }
      }
    }
    """;

    // ----- Com HmacKey configurada (RNF08/12.3) -----

    [Fact]
    public async Task Receive_WhenSignatureIsValid_ShouldProcessMessageAndReturnOk()
    {
        var flow = new RecordingConversationFlowService();
        var controller = CreateController(flow, new FakeMediaDownloader(), HmacKey, TextPayload, Sign(TextPayload, HmacKey));

        var result = await controller.Receive(CancellationToken.None);

        Assert.IsType<OkResult>(result);
        var reply = Assert.Single(flow.TextReplies);
        Assert.Equal(("5511999990001", "Sim, confirmo!"), reply);
    }

    [Fact]
    public async Task Receive_WhenSignatureIsInvalid_ShouldRejectWithForbiddenAndNotProcess()
    {
        var flow = new RecordingConversationFlowService();
        var controller = CreateController(flow, new FakeMediaDownloader(), HmacKey, TextPayload, Sign(TextPayload, "outra-chave"));

        var result = await controller.Receive(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeResult>(result).StatusCode);
        Assert.Empty(flow.TextReplies);
    }

    [Fact]
    public async Task Receive_WhenSignatureHeaderIsMissing_ShouldRejectWithForbiddenAndNotProcess()
    {
        var flow = new RecordingConversationFlowService();
        var controller = CreateController(flow, new FakeMediaDownloader(), HmacKey, TextPayload, signature: null);

        var result = await controller.Receive(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeResult>(result).StatusCode);
        Assert.Empty(flow.TextReplies);
    }

    [Fact]
    public async Task Receive_WhenPayloadWasTamperedAfterSigning_ShouldRejectWithForbidden()
    {
        var flow = new RecordingConversationFlowService();
        var tampered = TextPayload.Replace("Sim, confirmo!", "Cancelar tudo");
        var controller = CreateController(flow, new FakeMediaDownloader(), HmacKey, tampered, Sign(TextPayload, HmacKey));

        var result = await controller.Receive(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeResult>(result).StatusCode);
        Assert.Empty(flow.TextReplies);
    }

    [Fact]
    public async Task Receive_WhenSignatureIsValidForAudio_ShouldDownloadAndForwardAudioInMemory()
    {
        // RF51/RNF20: o áudio é baixado e entregue ao fluxo como bytes em memória; o webhook não o grava.
        var flow = new RecordingConversationFlowService();
        var downloader = new FakeMediaDownloader(new InboundAudio(new byte[] { 9, 8, 7 }, "audio/ogg; codecs=opus"));
        var controller = CreateController(flow, downloader, HmacKey, AudioPayload, Sign(AudioPayload, HmacKey));

        var result = await controller.Receive(CancellationToken.None);

        Assert.IsType<OkResult>(result);
        var (from, audio) = Assert.Single(flow.AudioReplies);
        Assert.Equal("5511999990001", from);
        Assert.Equal(new byte[] { 9, 8, 7 }, audio.Content);
        Assert.Empty(flow.TextReplies);
    }

    [Fact]
    public async Task Receive_WhenAudioDownloadFails_ShouldForwardEmptyAudioSoFlowReportsTranscriptionFailure()
    {
        var flow = new RecordingConversationFlowService();
        var controller = CreateController(flow, new FakeMediaDownloader(null), HmacKey, AudioPayload, Sign(AudioPayload, HmacKey));

        await controller.Receive(CancellationToken.None);

        Assert.True(Assert.Single(flow.AudioReplies).Audio.IsEmpty);
    }

    // ----- Sem HmacKey (RG-CANAL.1): só Development aceita entregas sem assinatura -----

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Receive_WhenNoHmacKeyConfiguredOutsideDevelopment_ShouldRejectWithForbiddenAndNotProcess(string? hmacKey)
    {
        var flow = new RecordingConversationFlowService();
        var controller = CreateController(flow, new FakeMediaDownloader(), hmacKey, TextPayload, signature: null, Environments.Production);

        var result = await controller.Receive(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeResult>(result).StatusCode);
        Assert.Empty(flow.TextReplies);
    }

    [Fact]
    public async Task Receive_WhenNoHmacKeyConfiguredOutsideDevelopment_ShouldRejectEvenWithAnySignature()
    {
        var flow = new RecordingConversationFlowService();
        var controller = CreateController(flow, new FakeMediaDownloader(), hmacKey: null, TextPayload, "assinatura-qualquer", Environments.Production);

        var result = await controller.Receive(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeResult>(result).StatusCode);
        Assert.Empty(flow.TextReplies);
    }

    [Fact]
    public async Task Receive_WhenNoHmacKeyConfiguredInDevelopment_ShouldAcceptUnsignedDeliveries()
    {
        var flow = new RecordingConversationFlowService();
        var controller = CreateController(flow, new FakeMediaDownloader(), hmacKey: null, TextPayload, signature: null, Environments.Development);

        var result = await controller.Receive(CancellationToken.None);

        Assert.IsType<OkResult>(result);
        Assert.Single(flow.TextReplies);
    }

    [Fact]
    public async Task Receive_WhenNoHmacKeyConfiguredInDevelopment_ShouldIgnoreAnyProvidedSignature()
    {
        var flow = new RecordingConversationFlowService();
        var controller = CreateController(flow, new FakeMediaDownloader(), hmacKey: "  ", TextPayload, "assinatura-qualquer", Environments.Development);

        var result = await controller.Receive(CancellationToken.None);

        Assert.IsType<OkResult>(result);
        Assert.Single(flow.TextReplies);
    }

    [Fact]
    public async Task Receive_WhenHmacKeyConfiguredInDevelopment_ShouldStillRequireValidSignature()
    {
        var flow = new RecordingConversationFlowService();
        var controller = CreateController(flow, new FakeMediaDownloader(), HmacKey, TextPayload, signature: null, Environments.Development);

        var result = await controller.Receive(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeResult>(result).StatusCode);
        Assert.Empty(flow.TextReplies);
    }

    // ----- Resiliência: o WAHA reentrega em não-2xx -----

    [Fact]
    public async Task Receive_WhenFlowThrows_ShouldStillReturnOkToAvoidRedelivery()
    {
        var flow = new RecordingConversationFlowService { ThrowOnProcess = true };
        var controller = CreateController(flow, new FakeMediaDownloader(), hmacKey: null, TextPayload, signature: null, Environments.Development);

        var result = await controller.Receive(CancellationToken.None);

        Assert.IsType<OkResult>(result);
    }

    private static WhatsAppWebhookController CreateController(
        IConversationFlowService flow,
        IWhatsAppMediaDownloader downloader,
        string? hmacKey,
        string body,
        string? signature,
        string environmentName = "Production")
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        if (signature is not null)
            httpContext.Request.Headers["X-Webhook-Hmac"] = signature;

        return new WhatsAppWebhookController(
            flow,
            downloader,
            Options.Create(new WahaOptions { HmacKey = hmacKey }),
            new FakeHostEnvironment(environmentName),
            NullLogger<WhatsAppWebhookController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    private static string Sign(string payload, string key)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }

    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "MeetingAgent.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
