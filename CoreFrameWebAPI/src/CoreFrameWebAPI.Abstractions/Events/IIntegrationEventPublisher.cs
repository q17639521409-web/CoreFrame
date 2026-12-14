namespace CoreFrameWebAPI.Abstractions;

/// <summary>
/// 跨服务事件发布抽象。业务只依赖本接口：
/// 第一版实现为 HTTP（尽力而为、失败可见），后续需要可靠投递时换成 CAP 实现，业务代码不动。
/// </summary>
public interface IIntegrationEventPublisher
{
    /// <summary>
    /// 发布集成事件到目标服务。未配置路由时记日志后正常返回。
    /// </summary>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : IEvent;
}