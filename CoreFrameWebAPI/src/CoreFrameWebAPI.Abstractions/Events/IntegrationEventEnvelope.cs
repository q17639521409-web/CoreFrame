namespace CoreFrameWebAPI.Abstractions;

/// <summary>
/// 跨服务 HTTP 传输信封，发送方序列化、接收方反序列化共用。
/// </summary>
public class IntegrationEventEnvelope
{
    /// <summary>事件唯一标识（Guid "N" 格式），接收方以此做幂等去重。</summary>
    public string EventId { get; set; }

    /// <summary>事件 CLR 类名，如 <c>OrderCreatedIntegrationEvent</c>。</summary>
    public string EventType { get; set; }

    /// <summary>发生时间（发送方本地时间）。</summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>发送方服务名，取 <c>Startup:Swagger:ApiName</c>。</summary>
    public string Source { get; set; }

    /// <summary>事件本体。</summary>
    public object Payload { get; set; }
}