using System.Net;
using CoreFrameWebAPI.Abstractions;
using CoreFrameWebAPI.AspNetCore;
using Xunit;

namespace CoreFrameWebAPI.Tests;

public class IntegrationEventPublisherTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;

        public StubHandler(HttpStatusCode statusCode) => _statusCode = statusCode;

        public string LastRequestUri { get; private set; }

        public string LastRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri?.ToString();
            LastRequestBody = request.Content == null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent("{}")
            };
        }
    }

    private sealed class StubFactory : IHttpClientFactory
    {
        private readonly HttpClient _client;

        public StubFactory(HttpMessageHandler handler) => _client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:19120/") };

        public HttpClient CreateClient(string name) => _client;
    }

    private static IntegrationEventOptions OptionsWithRoute(string eventType) => new()
    {
        Routes = new List<IntegrationEventRoute>
        {
            new() { EventType = eventType, TargetService = "MesService", Path = "/api/IntegrationEvents/Receive" }
        }
    };

    [Fact(DisplayName = "A09 未配置路由：记日志后正常返回，不发请求")]
    public async Task A09_NoRoute_ReturnsQuietly()
    {
        var handler = new StubHandler(HttpStatusCode.OK);
        var publisher = new HttpIntegrationEventPublisher(new StubFactory(handler), new IntegrationEventOptions());

        await publisher.PublishAsync(new TestOrderCreatedEvent("1"));

        Assert.Null(handler.LastRequestUri);
    }

    [Fact(DisplayName = "A09 配置路由：按 Envelope 结构 POST 到接收端")]
    public async Task A09_WithRoute_PostsEnvelope()
    {
        var handler = new StubHandler(HttpStatusCode.OK);
        var publisher = new HttpIntegrationEventPublisher(
            new StubFactory(handler),
            OptionsWithRoute(nameof(TestOrderCreatedEvent)));

        await publisher.PublishAsync(new TestOrderCreatedEvent("1"));

        Assert.Equal("http://localhost:19120/api/IntegrationEvents/Receive", handler.LastRequestUri);
        Assert.Contains("\"EventType\":\"TestOrderCreatedEvent\"", handler.LastRequestBody);
        Assert.Contains("\"EventId\"", handler.LastRequestBody);
    }

    [Fact(DisplayName = "A09 接收端非 2xx：抛 HttpRequestException，不静默吞")]
    public async Task A09_NonSuccess_Throws()
    {
        var handler = new StubHandler(HttpStatusCode.InternalServerError);
        var publisher = new HttpIntegrationEventPublisher(
            new StubFactory(handler),
            OptionsWithRoute(nameof(TestOrderCreatedEvent)));

        await Assert.ThrowsAsync<HttpRequestException>(
            () => publisher.PublishAsync(new TestOrderCreatedEvent("1")));
    }
}