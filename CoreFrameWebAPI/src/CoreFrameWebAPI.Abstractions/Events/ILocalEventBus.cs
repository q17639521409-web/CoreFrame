namespace CoreFrameWebAPI.Abstractions;

/// <summary>
/// 进程内事件总线。
/// </summary>
public interface ILocalEventBus
{
    /// <summary>
    /// 业务直调入口（通知类事件）。异常处理策略由 <see cref="EventBusOptions.ExceptionPolicy"/> 决定。
    /// 此路径下的处理器写库不在任何事务内，仅允许通知类副作用。
    /// </summary>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : IEvent;

    /// <summary>
    /// 按事件运行时类型派发，供 <see cref="IUnitOfWork"/> 提交链路专用。
    /// 无论配置如何，本重载始终 FailFast：任一处理器异常即上抛，由调用方回滚事务。
    /// </summary>
    Task PublishAsync(IEvent @event, CancellationToken ct = default);
}