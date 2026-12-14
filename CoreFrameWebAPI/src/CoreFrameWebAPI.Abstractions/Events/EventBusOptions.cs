namespace CoreFrameWebAPI.Abstractions;

/// <summary>
/// 进程内事件处理器的异常策略。
/// </summary>
public enum EventExceptionPolicy
{
    /// <summary>任一处理器异常立即上抛（默认）。适用于与业务同事务的场景。</summary>
    FailFast = 0,

    /// <summary>记录错误日志后继续执行后续处理器。仅用于旁路通知。</summary>
    ContinueAndLog = 1
}

/// <summary>
/// 进程内事件总线配置，对应配置节 <c>EventBus</c>。
/// 注意：仅影响 <see cref="ILocalEventBus.PublishAsync{TEvent}"/> 泛型直调路径，
/// <see cref="IUnitOfWork"/> 提交链路固定 FailFast。
/// </summary>
public class EventBusOptions
{
    /// <summary>处理器异常策略，默认 <see cref="EventExceptionPolicy.FailFast"/>。</summary>
    public EventExceptionPolicy ExceptionPolicy { get; set; } = EventExceptionPolicy.FailFast;
}