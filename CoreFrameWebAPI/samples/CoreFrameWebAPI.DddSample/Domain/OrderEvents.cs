using CoreFrameWebAPI.Abstractions;

namespace CoreFrameWebAPI.DddSample.Domain;

/// <summary>下单领域事件。由工作单元提交时派发，处理器与业务同事务。</summary>
public sealed record OrderPlacedEvent(string OrderId, string OrderNo, decimal Amount, string Currency) : IEvent;

/// <summary>支付领域事件。同样走工作单元提交链路。</summary>
public sealed record OrderPaidEvent(string OrderId, string OrderNo, decimal Amount, string Currency) : IEvent;

/// <summary>
/// 跨服务事件示例。发布时机必须在事务提交成功之后，
/// 由应用服务直接调用 <c>IIntegrationEventPublisher</c>，不要放进领域事件处理器。
/// </summary>
public sealed record OrderPlacedIntegrationEvent(string OrderId, string OrderNo) : IEvent;

/// <summary>支付完成的跨服务事件，发布时机同上。</summary>
public sealed record OrderPaidIntegrationEvent(string OrderId, string OrderNo) : IEvent;