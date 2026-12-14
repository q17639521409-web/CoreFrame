using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CoreFrameWebAPI.Abstractions;

namespace CoreFrameWebAPI.AspNetCore;

/// <summary>
/// 跨服务事件发布的 HTTP 实现：尽力而为 + 失败可见（无 Outbox，进程崩溃会丢事件）。
/// 需要可靠投递时换 CAP 实现 <see cref="IIntegrationEventPublisher"/>，业务代码不动。
/// </summary>
public class HttpIntegrationEventPublisher : IIntegrationEventPublisher
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IntegrationEventOptions _options;

    /// <summary>构造。</summary>
    public HttpIntegrationEventPublisher(IHttpClientFactory httpClientFactory, IntegrationEventOptions options = null)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _options = options ?? new IntegrationEventOptions();
    }

    /// <inheritdoc />
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : IEvent
    {
        if (@event == null)
        {
            throw new ArgumentNullException(nameof(@event));
        }

        var eventType = @event.GetType().Name;
        var route = _options.Routes?.FirstOrDefault(r => r.EventType == eventType);

        if (route == null)
        {
            // 未配置路由 = 该事件不需要跨服务，正常返回
            LogHelper.WriteLog("IntegrationEvents", eventType, "未配置路由，跳过跨服务发布");
            return;
        }

        var envelope = new IntegrationEventEnvelope
        {
            EventId = Guid.NewGuid().ToString("N"),
            EventType = eventType,
            OccurredAt = DateTime.Now,
            Source = AppSetting.App("Startup", "Swagger", "ApiName"),
            Payload = @event
        };

        var client = _httpClientFactory.CreateClient(route.TargetService);
        var payload = JsonHelper.ObjectToJson(envelope);
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");

        var response = await client.PostAsync(route.Path.TrimStart('/'), content, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            var exception = new HttpRequestException(
                $"集成事件 {eventType} 发布到 {route.TargetService} 失败：{(int)response.StatusCode} {body}");

            LogHelper.WriteErrorLog("IntegrationEvents", eventType, exception);
            throw exception;
        }
    }
}