using System.Net;
using System.Text;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Infrastructure.Messaging.WhatsApp;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Messaging;

public sealed class WahaMessageChannelTests
{
    [Fact]
    public async Task SendAsync_WhenNumberExists_ShouldResolveChatIdAndSendText()
    {
        var handler = new StubHttpMessageHandler(
            Json("""{ "numberExists": true, "chatId": "5511999990001@c.us" }"""),
            Json("""{ "id": { "_serialized": "true_5511999990001@c.us_ABC" } }"""));
        var channel = CreateChannel(handler);

        var result = await channel.SendAsync(
            new OutboundMessage(MessageChannel.WhatsApp, "+55 11 99999-0001", "Olá!"));

        Assert.True(result.IsDelivered);
        Assert.Equal("true_5511999990001@c.us_ABC", result.ProviderMessageId);

        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("check-exists?phone=5511999990001", handler.Requests[0].Uri);
        Assert.EndsWith("/api/sendText", handler.Requests[1].Uri);
        Assert.Equal("secret-key", handler.Requests[1].ApiKey);
        Assert.Contains("5511999990001@c.us", handler.Requests[1].Body);
    }

    [Fact]
    public async Task SendAsync_WhenNumberDoesNotExist_ShouldFailWithoutSending()
    {
        var handler = new StubHttpMessageHandler(
            Json("""{ "numberExists": false }"""));
        var channel = CreateChannel(handler);

        var result = await channel.SendAsync(
            new OutboundMessage(MessageChannel.WhatsApp, "5511999990001", "Olá!"));

        Assert.False(result.IsDelivered);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task SendAsync_WhenResolveChatIdDisabled_ShouldSendDirectlyWithoutCheckExists()
    {
        var handler = new StubHttpMessageHandler(
            Json("""{ "id": "true_5511999990001@c.us_XYZ" }"""));
        var channel = CreateChannel(handler, resolveChatId: false);

        var result = await channel.SendAsync(
            new OutboundMessage(MessageChannel.WhatsApp, "5511999990001", "Olá!"));

        Assert.True(result.IsDelivered);
        var request = Assert.Single(handler.Requests);
        Assert.EndsWith("/api/sendText", request.Uri);
        Assert.Contains("5511999990001@c.us", request.Body);
    }

    [Fact]
    public async Task SendAsync_WhenSendTextFails_ShouldReturnFailed()
    {
        var handler = new StubHttpMessageHandler(
            Json("""{ "numberExists": true, "chatId": "5511999990001@c.us" }"""),
            new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = new StringContent("boom") });
        var channel = CreateChannel(handler);

        var result = await channel.SendAsync(
            new OutboundMessage(MessageChannel.WhatsApp, "5511999990001", "Olá!"));

        Assert.False(result.IsDelivered);
    }

    private static WahaMessageChannel CreateChannel(StubHttpMessageHandler handler, bool resolveChatId = true)
    {
        var options = Options.Create(new WahaOptions
        {
            BaseUrl = "http://waha.local",
            ApiKey = "secret-key",
            Session = "default",
            ResolveChatId = resolveChatId
        });

        var httpClient = new HttpClient(handler);
        return new WahaMessageChannel(httpClient, options, NullLogger<WahaMessageChannel>.Instance);
    }

    private static HttpResponseMessage Json(string body)
        => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses;

        public StubHttpMessageHandler(params HttpResponseMessage[] responses)
            => _responses = new Queue<HttpResponseMessage>(responses);

        public List<CapturedRequest> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            var apiKey = request.Headers.TryGetValues("X-Api-Key", out var values) ? values.FirstOrDefault() : null;

            Requests.Add(new CapturedRequest(request.RequestUri!.ToString(), body, apiKey));

            return _responses.Count > 0 ? _responses.Dequeue() : new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private sealed record CapturedRequest(string Uri, string Body, string? ApiKey);
}
