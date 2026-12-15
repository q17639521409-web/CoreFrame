using CoreFrameWebAPI.Abstractions;
using CoreFrameWebAPI.DddSample.Domain;

namespace CoreFrameWebAPI.DddSample.Application;

/// <summary>
/// 下单 / 支付事件处理器（写库型）。放在业务程序集里即可，Autofac 按 IEventHandler&lt;&gt; 自动注册。
/// 这里注入的 IDbContext 与业务服务拿到的是同一个 SqlSugarClient，所以写入落在同一事务里。
/// </summary>
public class OrderPlacedAuditHandler : IEventHandler<OrderPlacedEvent>
{
    private readonly IDbContext<OrderAuditLog> _auditDal;

    /// <summary>构造。</summary>
    public OrderPlacedAuditHandler(IDbContext<OrderAuditLog> auditDal) => _auditDal = auditDal;

    /// <inheritdoc />
    public int Order => 1;

    /// <inheritdoc />
    public async Task HandleAsync(OrderPlacedEvent @event, CancellationToken ct = default)
    {
        await _auditDal.Insert(new OrderAuditLog
        {
            Id = Guid.NewGuid().ToString("N"),
            OrderId = @event.OrderId,
            Action = "PLACED",
            Detail = $"{@event.OrderNo} {new Money(@event.Amount, @event.Currency)}",
            CrtDatetime = DateTime.Now
        });
    }
}

/// <summary>支付审计处理器：Order = 1，先于失败演示处理器执行。</summary>
public class OrderPaidAuditHandler : IEventHandler<OrderPaidEvent>
{
    private readonly IDbContext<OrderAuditLog> _auditDal;

    /// <summary>构造。</summary>
    public OrderPaidAuditHandler(IDbContext<OrderAuditLog> auditDal) => _auditDal = auditDal;

    /// <inheritdoc />
    public int Order => 1;

    /// <inheritdoc />
    public async Task HandleAsync(OrderPaidEvent @event, CancellationToken ct = default)
    {
        await _auditDal.Insert(new OrderAuditLog
        {
            Id = Guid.NewGuid().ToString("N"),
            OrderId = @event.OrderId,
            Action = "PAID",
            Detail = $"{@event.OrderNo} {new Money(@event.Amount, @event.Currency)}",
            CrtDatetime = DateTime.Now
        });
    }
}

/// <summary>
/// 故意失败的处理器，Order = 2 排在审计之后：
/// 它抛异常时，前面已写入的审计也要一起回滚 —— 这就是「同事务」的可见证据。
/// </summary>
public class OrderPaidFailureDemoHandler : IEventHandler<OrderPaidEvent>
{
    /// <inheritdoc />
    public int Order => 2;

    /// <inheritdoc />
    public Task HandleAsync(OrderPaidEvent @event, CancellationToken ct = default)
    {
        if (DemoSwitches.FailOnPaidHandler)
        {
            throw new InvalidOperationException($"[演示] 支付事件处理器故意失败，订单 {@event.OrderNo} 的整笔操作应当回滚");
        }

        return Task.CompletedTask;
    }
}