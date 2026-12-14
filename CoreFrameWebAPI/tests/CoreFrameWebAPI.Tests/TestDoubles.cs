using System.Collections.Concurrent;
using CoreFrameWebAPI.Abstractions;
using SqlSugar;

namespace CoreFrameWebAPI.Tests;

/// <summary>值对象测试样本。</summary>
public sealed class Money : ValueObject
{
    public Money(decimal amount, string currency)
    {
        if (amount < 0)
        {
            throw new ArgumentException("金额不能为负");
        }

        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public string Currency { get; }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Amount;
        yield return Currency;
    }
}

/// <summary>值对象测试样本：与 <see cref="Money"/> 类型不同、原子值相同。</summary>
public sealed class MoneyAlias : ValueObject
{
    public MoneyAlias(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public string Currency { get; }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Amount;
        yield return Currency;
    }
}

/// <summary>处理器执行探针：记录调用顺序与捕获到的异常。</summary>
public sealed class Probe
{
    private readonly ConcurrentQueue<string> _calls = new();
    private readonly ConcurrentQueue<Exception> _exceptions = new();

    public bool FailOnFirst { get; set; }

    public IReadOnlyList<string> Calls => _calls.ToList();

    public IReadOnlyList<Exception> Exceptions => _exceptions.ToList();

    public void Add(string call) => _calls.Enqueue(call);

    public void AddException(Exception ex) => _exceptions.Enqueue(ex);
}

/// <summary>测试事件。</summary>
public sealed record TestOrderCreatedEvent(string OrderId) : IEvent;

/// <summary>Order = 2，后执行。</summary>
public sealed class SecondHandler : IEventHandler<TestOrderCreatedEvent>
{
    private readonly Probe _probe;

    public SecondHandler(Probe probe) => _probe = probe;

    public int Order => 2;

    public Task HandleAsync(TestOrderCreatedEvent @event, CancellationToken ct = default)
    {
        _probe.Add("second");
        return Task.CompletedTask;
    }
}

/// <summary>Order = 1，先执行；可配置抛异常。</summary>
public sealed class FirstHandler : IEventHandler<TestOrderCreatedEvent>
{
    private readonly Probe _probe;

    public FirstHandler(Probe probe) => _probe = probe;

    public int Order => 1;

    public Task HandleAsync(TestOrderCreatedEvent @event, CancellationToken ct = default)
    {
        _probe.Add("first");
        if (_probe.FailOnFirst)
        {
            throw new InvalidOperationException("handler-boom");
        }

        return Task.CompletedTask;
    }
}

/// <summary>派发过程中尝试 Stage 的守卫测试事件。</summary>
public sealed record GuardEvent(string Id) : IEvent;

/// <summary>在派发过程中调 Stage，验证守卫生效。</summary>
public sealed class StageDuringDispatchHandler : IEventHandler<GuardEvent>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly Probe _probe;

    public StageDuringDispatchHandler(IUnitOfWork unitOfWork, Probe probe)
    {
        _unitOfWork = unitOfWork;
        _probe = probe;
    }

    public int Order => 1;

    public Task HandleAsync(GuardEvent @event, CancellationToken ct = default)
    {
        try
        {
            _unitOfWork.Stage(new GuardOrder { Id = "nested" });
            _probe.Add("staged");
        }
        catch (Exception ex)
        {
            _probe.AddException(ex);
        }

        return Task.CompletedTask;
    }
}

/// <summary>测试聚合根。</summary>
[SugarTable("test_order")]
public class TestOrder : AggregateRoot<string>
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "order_id")]
    public override string Id { get; set; }

    [SugarColumn(ColumnName = "order_name")]
    public string OrderName { get; set; }

    public static TestOrder Create(string orderName)
    {
        var order = new TestOrder { Id = Guid.NewGuid().ToString("N"), OrderName = orderName };
        order.AddDomainEvent(new TestOrderCreatedEvent(order.Id));
        return order;
    }
}

/// <summary>守卫测试聚合根。</summary>
[SugarTable("guard_order")]
public class GuardOrder : AggregateRoot<string>
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "guard_id")]
    public override string Id { get; set; }

    public static GuardOrder Create()
    {
        var order = new GuardOrder { Id = Guid.NewGuid().ToString("N") };
        order.AddDomainEvent(new GuardEvent(order.Id));
        return order;
    }
}

/// <summary>审计记录，用于验证处理器与业务同事务。</summary>
[SugarTable("test_audit")]
public class TestAudit
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "audit_id")]
    public string Id { get; set; }

    [SugarColumn(ColumnName = "event_name")]
    public string EventName { get; set; }
}

/// <summary>事务链路测试事件。</summary>
public sealed record TxEvent(string OrderId) : IEvent;

/// <summary>事务链路测试聚合根。</summary>
[SugarTable("tx_order")]
public class TxOrder : AggregateRoot<string>
{
    [SugarColumn(IsPrimaryKey = true, ColumnName = "order_id")]
    public override string Id { get; set; }

    public static TxOrder Create()
    {
        var order = new TxOrder { Id = Guid.NewGuid().ToString("N") };
        order.AddDomainEvent(new TxEvent(order.Id));
        return order;
    }
}

/// <summary>Order = 1：先写一条审计（与业务同事务），验证回滚时一起消失。</summary>
public sealed class TxWriteHandler : IEventHandler<TxEvent>
{
    private readonly IDbContext<TestAudit> _auditDal;
    private readonly Probe _probe;

    public TxWriteHandler(IDbContext<TestAudit> auditDal, Probe probe)
    {
        _auditDal = auditDal;
        _probe = probe;
    }

    public int Order => 1;

    public async Task HandleAsync(TxEvent @event, CancellationToken ct = default)
    {
        _probe.Add("write");
        await _auditDal.Insert(new TestAudit
        {
            Id = Guid.NewGuid().ToString("N"),
            EventName = nameof(TxEvent)
        });
    }
}

/// <summary>Order = 2：可配置抛异常，验证 FailFast + 整体回滚。</summary>
public sealed class TxThrowHandler : IEventHandler<TxEvent>
{
    private readonly Probe _probe;

    public TxThrowHandler(Probe probe) => _probe = probe;

    public int Order => 2;

    public Task HandleAsync(TxEvent @event, CancellationToken ct = default)
    {
        _probe.Add("throw");
        if (_probe.FailOnFirst)
        {
            throw new InvalidOperationException("handler-boom");
        }

        return Task.CompletedTask;
    }
}