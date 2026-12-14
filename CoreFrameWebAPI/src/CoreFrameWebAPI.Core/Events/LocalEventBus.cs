using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;
using CoreFrameWebAPI.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace CoreFrameWebAPI.Core;

/// <summary>
/// 进程内事件总线：按事件运行时类型解析处理器，按 <see cref="IEventHandler{TEvent}.Order"/> 升序串行执行。
/// 不做后台队列、不做重试——要的就是同 scope、同事务、可预测。
/// </summary>
public sealed class LocalEventBus : ILocalEventBus
{
    private static readonly ConcurrentDictionary<Type, HandlerMeta> MetaCache = new();

    private readonly IServiceProvider _provider;
    private readonly EventBusOptions _options;

    /// <param name="provider">
    /// 必须是当前请求 scope 的容器。用根容器会导致处理器拿到另一个 SqlSugarClient，事务失效。
    /// </param>
    /// <param name="options">异常策略配置，null 时按默认 FailFast 处理。</param>
    public LocalEventBus(IServiceProvider provider, EventBusOptions options = null)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _options = options ?? new EventBusOptions();
    }

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : IEvent
        => DispatchAsync(@event, _options.ExceptionPolicy == EventExceptionPolicy.FailFast, ct);

    /// <inheritdoc />
    public Task PublishAsync(IEvent @event, CancellationToken ct = default)
        => DispatchAsync(@event, failFast: true, ct);

    private async Task DispatchAsync(IEvent @event, bool failFast, CancellationToken ct)
    {
        if (@event == null)
        {
            throw new ArgumentNullException(nameof(@event));
        }

        var meta = MetaCache.GetOrAdd(@event.GetType(), BuildMeta);

        // 按运行时类型解析：用 IEvent 做编译期类型会因逆变一个处理器都解析不到
        var handlers = _provider.GetServices(meta.HandlerType)
                                .Where(h => h != null)
                                .OrderBy(h => GetOrder(h, meta.OrderProperty))
                                .ToList();

        foreach (var handler in handlers)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await (Task)meta.HandleMethod.Invoke(handler, new object[] { @event, ct });
            }
            catch (Exception ex)
            {
                var realException = ex is TargetInvocationException { InnerException: not null } tie
                    ? tie.InnerException
                    : ex;

                LogHelper.WriteErrorLog("EventBus", @event.GetType().Name, realException);

                if (failFast)
                {
                    // 保留原始堆栈，交给上层（工作单元）回滚事务
                    ExceptionDispatchInfo.Capture(realException).Throw();
                }
            }
        }
    }

    private static HandlerMeta BuildMeta(Type eventType)
    {
        var handlerType = typeof(IEventHandler<>).MakeGenericType(eventType);
        return new HandlerMeta
        {
            HandlerType = handlerType,
            HandleMethod = handlerType.GetMethod(nameof(IEventHandler<IEvent>.HandleAsync)),
            OrderProperty = handlerType.GetProperty(nameof(IEventHandler<IEvent>.Order))
        };
    }

    /// <summary>
    /// 取处理器 Order。处理器未显式声明 Order（使用接口默认实现）时反射可能取不到，按 0 处理。
    /// </summary>
    private static int GetOrder(object handler, PropertyInfo orderProperty)
    {
        if (orderProperty == null)
        {
            return 0;
        }

        try
        {
            return orderProperty.GetValue(handler) is int order ? order : 0;
        }
        catch
        {
            return 0;
        }
    }

    private sealed class HandlerMeta
    {
        public Type HandlerType { get; init; }
        public MethodInfo HandleMethod { get; init; }
        public PropertyInfo OrderProperty { get; init; }
    }
}