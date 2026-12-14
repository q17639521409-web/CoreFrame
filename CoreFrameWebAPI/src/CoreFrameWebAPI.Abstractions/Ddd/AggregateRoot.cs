using SqlSugar;

namespace CoreFrameWebAPI.Abstractions;

/// <summary>
/// 聚合根基类。领域事件只在 <see cref="IUnitOfWork.CommitTranAsync"/> 链路派发，
/// 业务代码只负责 <c>AddDomainEvent</c> + <c>_uow.Stage(aggregate)</c>。
/// </summary>
/// <typeparam name="TKey">主键类型。</typeparam>
public abstract class AggregateRoot<TKey> : Entity<TKey>, IAggregateRoot
{
    private readonly List<IEvent> _domainEvents = new();

    /// <summary>待派发的领域事件。必须 <c>IsIgnore</c>，否则 SqlSugar 会当成列处理。</summary>
    [SugarColumn(IsIgnore = true)]
    public IReadOnlyList<IEvent> DomainEvents => _domainEvents;

    /// <summary>添加领域事件（仅供聚合根自身方法调用）。</summary>
    protected void AddDomainEvent(IEvent @event)
    {
        if (@event != null)
        {
            _domainEvents.Add(@event);
        }
    }

    /// <summary>清空领域事件，由工作单元在提交成功后调用。</summary>
    public void ClearDomainEvents() => _domainEvents.Clear();
}