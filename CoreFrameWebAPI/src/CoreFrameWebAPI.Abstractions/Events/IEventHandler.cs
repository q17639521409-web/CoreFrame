namespace CoreFrameWebAPI.Abstractions;

/// <summary>
/// 事件处理器。实现类放在业务程序集内即可，由 <c>AutofacModuleRegister</c> 按接口自动注册。
/// </summary>
/// <typeparam name="TEvent">订阅的事件类型。</typeparam>
public interface IEventHandler<in TEvent> where TEvent : IEvent
{
    /// <summary>
    /// 执行顺序，值越小越先执行。相同 Order 的执行顺序不保证，业务不得依赖。
    /// </summary>
    int Order => 0;

    /// <summary>
    /// 处理事件。
    /// </summary>
    Task HandleAsync(TEvent @event, CancellationToken ct = default);
}